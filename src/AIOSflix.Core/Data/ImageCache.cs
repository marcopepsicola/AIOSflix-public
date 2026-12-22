using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AIOSflix.Core.Data
{
    /// <summary>Download order: High first, then Normal, then Prefetch.</summary>
    public enum ImagePriority { High = 0, Normal = 1, Prefetch = 2 }

    /// <summary>Fetches one url into destPath. Throws on failure.</summary>
    public interface IImageDownloader
    {
        Task DownloadAsync(string url, string destPath, CancellationToken ct);
    }

    public sealed class HttpImageDownloader : IImageDownloader
    {
        readonly HttpClient _http;
        public HttpImageDownloader(HttpClient http = null) { _http = http ?? new HttpClient(); }

        public async Task DownloadAsync(string url, string destPath, CancellationToken ct)
        {
            using (var resp = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
            {
                resp.EnsureSuccessStatusCode();
                using (var src = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using (var dst = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    await src.CopyToAsync(dst, 81920, ct).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Handle for one Request. Cancel drops it if still queued; a download already running still finishes and is cached.</summary>
    public sealed class ImageTicket
    {
        internal ImageFileCache Owner;
        internal object Job;
        internal Action<string> Done;
        internal bool Dead;
        public void Cancel() { Owner?.CancelTicket(this); }
    }

    /// <summary>
    /// On-disk image cache (one file per url, named by SHA-256 of the url + sniffed extension) with an LRU size cap
    /// and a prioritised download queue. Callbacks run on callbackContext (null = inline on the worker), never under the lock.
    /// </summary>
    public sealed class ImageFileCache
    {
        sealed class Item { public string Path; public long Size; public long Recency; }

        sealed class Job
        {
            public string Url; public ImagePriority Priority; public long Seq; public bool InFlight;
            public readonly List<ImageTicket> Tickets = new List<ImageTicket>();
        }

        readonly string _dir;
        readonly IImageDownloader _dl;
        readonly long _maxBytes;
        readonly int _maxConcurrent;
        readonly SynchronizationContext _ctx;
        readonly object _lock = new object();
        readonly Dictionary<string, Item> _index = new Dictionary<string, Item>();
        readonly Dictionary<string, Job> _jobs = new Dictionary<string, Job>();
        bool _indexed;
        long _clock;
        long _seq;
        long _total;
        int _running;

        public ImageFileCache(string dir, IImageDownloader dl, long maxBytes, int maxConcurrent, SynchronizationContext callbackContext)
        {
            _dir = dir; _dl = dl; _maxBytes = maxBytes; _maxConcurrent = Math.Max(1, maxConcurrent); _ctx = callbackContext;
        }

        /// <summary>Lowercase hex SHA-256 of the url.</summary>
        public static string FileStem(string url)
        {
            using (var sha = SHA256.Create())
            {
                var h = sha.ComputeHash(Encoding.UTF8.GetBytes(url ?? ""));
                var sb = new StringBuilder(64);
                foreach (var b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        static bool IsStem(string s)
        {
            if (s.Length != 64) return false;
            foreach (var c in s) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            return true;
        }

        // Call under the lock.
        void EnsureIndex()
        {
            if (_indexed) return;
            _indexed = true;
            try
            {
                if (!Directory.Exists(_dir)) return;
                var found = new List<KeyValuePair<DateTime, KeyValuePair<string, FileInfo>>>();
                foreach (var f in new DirectoryInfo(_dir).GetFiles())
                {
                    try
                    {
                        if (f.Extension == ".tmp") { f.Delete(); continue; }
                        var stem = System.IO.Path.GetFileNameWithoutExtension(f.Name);
                        if (!IsStem(stem)) continue;
                        found.Add(new KeyValuePair<DateTime, KeyValuePair<string, FileInfo>>(f.LastWriteTimeUtc, new KeyValuePair<string, FileInfo>(stem, f)));
                    }
                    catch (Exception) { }
                }
                foreach (var e in found.OrderBy(x => x.Key).ThenBy(x => x.Value.Key, StringComparer.Ordinal))
                {
                    var stem = e.Value.Key; var fi = e.Value.Value;
                    Item old;
                    if (_index.TryGetValue(stem, out old)) _total -= old.Size;
                    _index[stem] = new Item { Path = fi.FullName, Size = fi.Length, Recency = ++_clock };
                    _total += fi.Length;
                }
            }
            catch (Exception) { }
        }

        // Call under the lock. Returns the path on a hit.
        string LookupLocked(string stem)
        {
            EnsureIndex();
            Item it;
            if (!_index.TryGetValue(stem, out it)) return null;
            bool exists;
            try { exists = File.Exists(it.Path); } catch (Exception) { exists = false; }
            if (!exists) { _index.Remove(stem); _total -= it.Size; return null; }
            it.Recency = ++_clock;
            return it.Path;
        }

        static void Touch(string path)
        {
            Task.Run(() => { try { File.SetLastWriteTimeUtc(path, DateTime.UtcNow); } catch (Exception) { } });
        }

        /// <summary>True when the image is cached on disk.</summary>
        public bool TryGet(string url, out string path)
        {
            string p;
            lock (_lock) p = LookupLocked(FileStem(url));
            path = p;
            if (p != null) Touch(p);
            return p != null;
        }

        /// <summary>done(localPath) or done(null) on failure. A hit calls done synchronously. done may be null (prefetch).</summary>
        public ImageTicket Request(string url, ImagePriority priority, Action<string> done)
        {
            var t = new ImageTicket { Owner = this, Done = done };
            string hit;
            var starts = new List<Job>();
            lock (_lock)
            {
                hit = LookupLocked(FileStem(url));
                if (hit == null)
                {
                    Job job;
                    if (!_jobs.TryGetValue(url, out job))
                    {
                        job = new Job { Url = url, Priority = priority, Seq = ++_seq };
                        _jobs[url] = job;
                    }
                    else if (!job.InFlight && priority < job.Priority) job.Priority = priority;
                    job.Tickets.Add(t);
                    t.Job = job;
                    Pump(starts);
                }
            }
            if (hit != null)
            {
                Touch(hit);
                t.Dead = true;
                try { done?.Invoke(hit); } catch (Exception) { }
                return t;
            }
            StartAll(starts);
            return t;
        }

        internal void CancelTicket(ImageTicket t)
        {
            lock (_lock)
            {
                if (t.Dead) return;
                t.Dead = true;
                var job = t.Job as Job;
                if (job == null) return;
                job.Tickets.Remove(t);
                if (!job.InFlight && job.Tickets.Count == 0) _jobs.Remove(job.Url);
            }
        }

        /// <summary>Drops every queued ticket of that priority; running downloads are untouched.</summary>
        public void CancelQueued(ImagePriority priority)
        {
            lock (_lock)
            {
                foreach (var job in _jobs.Values.Where(j => !j.InFlight && j.Priority == priority).ToList())
                {
                    foreach (var t in job.Tickets) t.Dead = true;
                    job.Tickets.Clear();
                    _jobs.Remove(job.Url);
                }
            }
        }

        // Call under the lock. Picks jobs to start; the caller starts them after releasing it.
        void Pump(List<Job> starts)
        {
            while (_running < _maxConcurrent)
            {
                Job best = null;
                foreach (var j in _jobs.Values)
                {
                    if (j.InFlight) continue;
                    if (best == null || j.Priority < best.Priority || (j.Priority == best.Priority && j.Seq < best.Seq)) best = j;
                }
                if (best == null) return;
                best.InFlight = true;
                _running++;
                starts.Add(best);
            }
        }

        void StartAll(List<Job> starts)
        {
            foreach (var j in starts) { var job = j; Task.Run(() => RunJob(job)); }
        }

        async Task RunJob(Job job)
        {
            var stem = FileStem(job.Url);
            string result = null;
            var tmp = System.IO.Path.Combine(_dir, stem + ".tmp");
            try
            {
                Directory.CreateDirectory(_dir);
                await _dl.DownloadAsync(job.Url, tmp, CancellationToken.None).ConfigureAwait(false);
                var ext = Sniff(tmp);
                if (ext == null) { TryDelete(tmp); }
                else
                {
                    var final = System.IO.Path.Combine(_dir, stem + ext);
                    if (File.Exists(final)) File.Delete(final);
                    File.Move(tmp, final);
                    result = final;
                }
            }
            catch (Exception) { TryDelete(tmp); result = null; }

            var starts = new List<Job>();
            List<ImageTicket> live;
            lock (_lock)
            {
                if (result != null)
                {
                    try
                    {
                        var size = new FileInfo(result).Length;
                        Item old;
                        if (_index.TryGetValue(stem, out old)) _total -= old.Size;
                        _index[stem] = new Item { Path = result, Size = size, Recency = ++_clock };
                        _total += size;
                        Evict(stem);
                    }
                    catch (Exception) { result = null; }
                }
                live = job.Tickets.Where(t => !t.Dead).ToList();
                foreach (var t in live) t.Dead = true;
                job.Tickets.Clear();
                _jobs.Remove(job.Url);
                _running--;
                Pump(starts);
            }
            StartAll(starts);
            foreach (var t in live) Deliver(t.Done, result);
        }

        void Deliver(Action<string> done, string path)
        {
            if (done == null) return;
            if (_ctx != null) _ctx.Post(_ => { try { done(path); } catch (Exception) { } }, null);
            else { try { done(path); } catch (Exception) { } }
        }

        // Call under the lock. Drops least-recent files until under the cap; never keep.
        void Evict(string keep)
        {
            while (_total > _maxBytes)
            {
                string victim = null; long best = long.MaxValue;
                foreach (var kv in _index)
                    if (kv.Key != keep && kv.Value.Recency < best) { best = kv.Value.Recency; victim = kv.Key; }
                if (victim == null) return;
                var it = _index[victim];
                _index.Remove(victim); _total -= it.Size;
                TryDelete(it.Path);
            }
        }

        static void TryDelete(string p) { try { if (File.Exists(p)) File.Delete(p); } catch (Exception) { } }

        static string Sniff(string path)
        {
            var b = new byte[12];
            int n;
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                n = fs.Read(b, 0, 12);
            if (n >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ".jpg";
            if (n >= 4 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return ".png";
            if (n >= 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return ".webp";
            if (n >= 4 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F' && b[3] == '8') return ".gif";
            return null;
        }
    }
}
