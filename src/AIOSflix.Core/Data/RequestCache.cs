using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace AIOSflix.Core.Data
{
    public interface IClock { DateTimeOffset UtcNow { get; } }

    public sealed class SystemClock : IClock { public DateTimeOffset UtcNow => DateTimeOffset.UtcNow; }

    /// <summary>Key to text store. Read returns null when absent or unreadable; Write and Delete never throw for I/O trouble.</summary>
    public interface ICacheStorage
    {
        string Read(string key);
        void Write(string key, string content);
        void Delete(string key);
    }

    /// <summary>One file per key under a root dir (key is a hex hash, so the name never holds a credential).</summary>
    public sealed class FileCacheStorage : ICacheStorage
    {
        readonly string _root;
        public FileCacheStorage(string root) { _root = root; }

        string PathOf(string key) => System.IO.Path.Combine(_root, key + ".json");

        public string Read(string key)
        {
            try { var p = PathOf(key); return File.Exists(p) ? File.ReadAllText(p, Encoding.UTF8) : null; }
            catch (Exception) { return null; }
        }

        public void Write(string key, string content)
        {
            try
            {
                Directory.CreateDirectory(_root);
                var p = PathOf(key); var tmp = p + ".tmp";
                File.WriteAllText(tmp, content, new UTF8Encoding(false));
                if (File.Exists(p)) File.Delete(p);
                File.Move(tmp, p);
            }
            catch (Exception) { }
        }

        public void Delete(string key)
        {
            try { var p = PathOf(key); if (File.Exists(p)) File.Delete(p); } catch (Exception) { }
        }
    }

    /// <summary>
    /// Memory + disk cache of raw response bodies (manifest, catalog pages, metas), below the JSON parser.
    /// Key = SHA-256 of profile uuid + kind + request path without server credentials; the file holds body, fetchedAt, maxAge only.
    /// Fresh: served with no request. Stale: served at once and refreshed in the background (one request in flight per key).
    /// A refresh that fails leaves the saved copy in use and sets IsOffline (cleared by the next success). A corrupt file is a miss and is deleted.
    /// </summary>
    public sealed class RequestCache
    {
        sealed class Entry { public string Body; public long FetchedAt; public int MaxAge; }

        readonly ICacheStorage _storage;
        readonly IClock _clock;
        readonly object _lock = new object();
        readonly Dictionary<string, Entry> _mem = new Dictionary<string, Entry>();
        readonly Dictionary<string, Task<Entry>> _inFlight = new Dictionary<string, Task<Entry>>();
        volatile bool _offline;
        volatile bool _catalogHit;

        public RequestCache(ICacheStorage storage, IClock clock) { _storage = storage; _clock = clock; }

        /// <summary>The last refresh failed and saved data is what is on screen.</summary>
        public bool IsOffline => _offline;

        /// <summary>A catalog response was served from the saved copy (fresh or stale) since the start: a cold start with a warm cache (startup.log "hit").</summary>
        public bool CatalogServedFromCache => _catalogHit;

        public static string Key(string profileUuid, string kind, string path)
        {
            using (var sha = SHA256.Create())
            {
                var h = sha.ComputeHash(Encoding.UTF8.GetBytes(profileUuid + "\n" + kind + "\n" + path));
                return BitConverter.ToString(h).Replace("-", "").ToLowerInvariant();
            }
        }

        /// <param name="path">Request path below the credentials ("/catalog/movie/top.json"), never the server or the encrypted password.</param>
        /// <param name="defaultMaxAge">Seconds, used when the response has no cacheMaxAge.</param>
        public async Task<T> GetAsync<T>(string profileUuid, string kind, string path, int defaultMaxAge,
            Func<CancellationToken, Task<string>> fetch, Func<string, T> parse, CancellationToken ct)
        {
            var key = Key(profileUuid, kind, path);
            var e = Load(key, parse, out T cached);
            if (e != null)
            {
                if (kind == "catalog") _catalogHit = true;
                if (_clock.UtcNow.ToUnixTimeSeconds() < e.FetchedAt + e.MaxAge) return cached;
                var t = Refresh(key, defaultMaxAge, fetch, parse);
                var _ = t.ContinueWith(x => { if (x.IsFaulted) _offline = true; }, TaskScheduler.Default);
                return cached;
            }
            ct.ThrowIfCancellationRequested();
            var got = await Refresh(key, defaultMaxAge, fetch, parse).ConfigureAwait(false);
            return parse(got.Body);
        }

        /// <summary>Completes when no refresh is in flight (tests, shutdown).</summary>
        public async Task WhenIdleAsync()
        {
            Task[] all;
            lock (_lock) { all = new List<Task<Entry>>(_inFlight.Values).ToArray(); }
            foreach (var t in all) { try { await t.ConfigureAwait(false); } catch (Exception) { } }
        }

        // Memory first, then disk. A file that is not our JSON, or whose body no longer parses, is deleted and counts as a miss.
        Entry Load<T>(string key, Func<string, T> parse, out T value)
        {
            value = default(T);
            Entry e;
            lock (_lock) { _mem.TryGetValue(key, out e); }
            if (e == null)
            {
                var text = _storage.Read(key);
                if (text == null) return null;
                try
                {
                    var o = JObject.Parse(text);
                    e = new Entry { Body = (string)o["body"], FetchedAt = (long)o["fetchedAt"], MaxAge = (int)o["maxAge"] };
                    if (e.Body == null) throw new FormatException();
                }
                catch (Exception) { Drop(key); return null; }
            }
            try { value = parse(e.Body); }
            catch (Exception) { Drop(key); return null; }
            lock (_lock) { _mem[key] = e; }
            return e;
        }

        void Drop(string key)
        {
            lock (_lock) { _mem.Remove(key); }
            _storage.Delete(key);
        }

        Task<Entry> Refresh<T>(string key, int defaultMaxAge, Func<CancellationToken, Task<string>> fetch, Func<string, T> parse)
        {
            lock (_lock)
            {
                if (_inFlight.TryGetValue(key, out var running)) return running;
                var t = RunRefresh(key, defaultMaxAge, fetch, parse);
                _inFlight[key] = t;
                return t;
            }
        }

        async Task<Entry> RunRefresh<T>(string key, int defaultMaxAge, Func<CancellationToken, Task<string>> fetch, Func<string, T> parse)
        {
            await Task.Yield(); // _inFlight is set before the request starts
            try
            {
                var body = await fetch(CancellationToken.None).ConfigureAwait(false);
                parse(body); // an error body with HTTP 200 must not replace a good copy
                var e = new Entry { Body = body, FetchedAt = _clock.UtcNow.ToUnixTimeSeconds(), MaxAge = MaxAgeOf(body, defaultMaxAge) };
                lock (_lock) { _mem[key] = e; }
                _storage.Write(key, new JObject { ["body"] = e.Body, ["fetchedAt"] = e.FetchedAt, ["maxAge"] = e.MaxAge }.ToString(Newtonsoft.Json.Formatting.None));
                _offline = false;
                return e;
            }
            finally { lock (_lock) { _inFlight.Remove(key); } }
        }

        // The server's cacheMaxAge wins; only a positive number counts (0 would make every read a refresh).
        static int MaxAgeOf(string body, int dflt)
        {
            try
            {
                var v = JObject.Parse(body)["cacheMaxAge"];
                if (v != null && v.Type == JTokenType.Integer) { var n = (long)v; if (n > 0 && n <= int.MaxValue) return (int)n; }
            }
            catch (Exception) { }
            return dflt;
        }
    }
}
