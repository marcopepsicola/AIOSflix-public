using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AIOSflix.Core.Data;
using Xunit;

namespace AIOSflix.Core.Tests
{
    public class ImageCacheTests : IDisposable
    {
        static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);
        readonly string _dir = Path.Combine(AppContext.BaseDirectory, "imgcache-" + Guid.NewGuid().ToString("N"));

        public void Dispose() { try { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); } catch (Exception) { } }

        static byte[] Jpg(int size) { var b = new byte[size]; b[0] = 0xFF; b[1] = 0xD8; b[2] = 0xFF; return b; }

        sealed class FakeDl : IImageDownloader
        {
            readonly object _l = new object();
            readonly Dictionary<string, TaskCompletionSource<bool>> _gates = new Dictionary<string, TaskCompletionSource<bool>>();
            readonly Dictionary<string, TaskCompletionSource<bool>> _started = new Dictionary<string, TaskCompletionSource<bool>>();
            public readonly List<string> StartOrder = new List<string>();
            public int Calls, Current, Peak;
            public byte[] Bytes = Jpg(100);
            public bool Throw;

            TaskCompletionSource<bool> Tcs(Dictionary<string, TaskCompletionSource<bool>> d, string u)
            {
                lock (_l)
                {
                    TaskCompletionSource<bool> t;
                    if (!d.TryGetValue(u, out t)) d[u] = t = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    return t;
                }
            }
            public void Gate(string u) { Tcs(_gates, u); }
            public void Release(string u) { Tcs(_gates, u).TrySetResult(true); }
            public Task Started(string u) => Tcs(_started, u).Task;
            public List<string> Order() { lock (_l) return StartOrder.ToList(); }

            public async Task DownloadAsync(string url, string destPath, CancellationToken ct)
            {
                lock (_l) { Calls++; Current++; if (Current > Peak) Peak = Current; StartOrder.Add(url); }
                Tcs(_started, url).TrySetResult(true);
                try
                {
                    Task g = null;
                    lock (_l) { TaskCompletionSource<bool> t; if (_gates.TryGetValue(url, out t)) g = t.Task; }
                    if (g != null) await g.ConfigureAwait(false);
                    if (Throw) throw new IOException("boom");
                    File.WriteAllBytes(destPath, Bytes);
                }
                finally { lock (_l) Current--; }
            }
        }

        static Action<string> Sink(out Task<string> task)
        {
            var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            task = tcs.Task;
            return p => tcs.TrySetResult(p);
        }

        static string Await(Task<string> t)
        {
            Assert.True(t.Wait(Wait), "timeout");
            return t.Result;
        }

        static void AwaitTask(Task t) { Assert.True(t.Wait(Wait), "timeout"); }

        string Fetch(ImageFileCache c, string url, ImagePriority p = ImagePriority.Normal)
        {
            Task<string> t; var d = Sink(out t);
            c.Request(url, p, d);
            return Await(t);
        }

        [Fact]
        public void Hit_NoSecondDownload_AndSurvivesNewInstance()
        {
            var dl = new FakeDl();
            var c = new ImageFileCache(_dir, dl, 10000, 2, null);
            var p1 = Fetch(c, "http://x/a");
            Assert.NotNull(p1);
            Assert.EndsWith(".jpg", p1);
            Assert.Equal(ImageFileCache.FileStem("http://x/a"), Path.GetFileNameWithoutExtension(p1));
            string hit;
            Assert.True(c.TryGet("http://x/a", out hit));
            Assert.Equal(p1, Fetch(c, "http://x/a"));
            Assert.Equal(1, dl.Calls);

            var c2 = new ImageFileCache(_dir, dl, 10000, 2, null);
            Assert.True(c2.TryGet("http://x/a", out hit));
            Assert.Equal(p1, hit);
            Assert.Equal(1, dl.Calls);
        }

        [Fact]
        public void Eviction_RemovesLeastRecent_KeepsHit()
        {
            var dl = new FakeDl();
            var c = new ImageFileCache(_dir, dl, 250, 1, null);
            var a = Fetch(c, "http://x/a");
            var b = Fetch(c, "http://x/b");
            string tmp;
            Assert.True(c.TryGet("http://x/a", out tmp));
            var cc = Fetch(c, "http://x/c");
            Assert.True(File.Exists(a));
            Assert.False(File.Exists(b));
            Assert.True(File.Exists(cc));
            var total = Directory.GetFiles(_dir).Sum(f => new FileInfo(f).Length);
            Assert.True(total <= 250);
            Assert.False(c.TryGet("http://x/b", out tmp));
        }

        [Fact]
        public void Priority_HighThenNormalThenPrefetch_FifoWithin()
        {
            var dl = new FakeDl();
            dl.Gate("X");
            var c = new ImageFileCache(_dir, dl, 100000, 1, null);
            c.Request("X", ImagePriority.Normal, null);
            AwaitTask(dl.Started("X"));
            Task<string> ta, tb, tc;
            c.Request("A", ImagePriority.Prefetch, Sink(out ta));
            c.Request("B", ImagePriority.Normal, Sink(out tb));
            c.Request("C", ImagePriority.High, Sink(out tc));
            dl.Release("X");
            Await(ta); Await(tb); Await(tc);
            Assert.Equal(new[] { "X", "C", "B", "A" }, dl.Order().ToArray());
        }

        [Fact]
        public void Priority_UpgradeQueuedEntry()
        {
            var dl = new FakeDl();
            dl.Gate("X");
            var c = new ImageFileCache(_dir, dl, 100000, 1, null);
            c.Request("X", ImagePriority.Normal, null);
            AwaitTask(dl.Started("X"));
            Task<string> ta, tb, ta2;
            c.Request("A", ImagePriority.Prefetch, Sink(out ta));
            c.Request("B", ImagePriority.Normal, Sink(out tb));
            c.Request("A", ImagePriority.High, Sink(out ta2));
            dl.Release("X");
            Await(ta); Await(tb); Await(ta2);
            Assert.Equal(new[] { "X", "A", "B" }, dl.Order().ToArray());
        }

        [Fact]
        public void ConcurrencyCap_Respected()
        {
            var dl = new FakeDl();
            foreach (var u in new[] { "1", "2", "3", "4" }) dl.Gate(u);
            var c = new ImageFileCache(_dir, dl, 100000, 2, null);
            var tasks = new List<Task<string>>();
            foreach (var u in new[] { "1", "2", "3", "4" }) { Task<string> t; c.Request(u, ImagePriority.Normal, Sink(out t)); tasks.Add(t); }
            AwaitTask(dl.Started("1")); AwaitTask(dl.Started("2"));
            Assert.Equal(2, dl.Order().Count);
            dl.Release("1");
            AwaitTask(dl.Started("3"));
            Assert.Equal(3, dl.Order().Count);
            foreach (var u in new[] { "2", "3", "4" }) dl.Release(u);
            foreach (var t in tasks) Await(t);
            Assert.Equal(2, dl.Peak);
        }

        [Fact]
        public void Dedupe_OneDownload_AllCallbacks()
        {
            var dl = new FakeDl();
            dl.Gate("A");
            var c = new ImageFileCache(_dir, dl, 100000, 2, null);
            Task<string> t1, t2;
            c.Request("A", ImagePriority.Normal, Sink(out t1));
            AwaitTask(dl.Started("A"));
            c.Request("A", ImagePriority.High, Sink(out t2));
            dl.Release("A");
            var p1 = Await(t1); var p2 = Await(t2);
            Assert.NotNull(p1);
            Assert.Equal(p1, p2);
            Assert.Equal(1, dl.Calls);
        }

        [Fact]
        public void Cancel_QueuedTicketAndPrefetchBucket()
        {
            var dl = new FakeDl();
            dl.Gate("X");
            var c = new ImageFileCache(_dir, dl, 100000, 1, null);
            c.Request("X", ImagePriority.Normal, null);
            AwaitTask(dl.Started("X"));
            bool aRan = false, p1Ran = false, p2Ran = false;
            var ta = c.Request("A", ImagePriority.Normal, _ => aRan = true);
            ta.Cancel();
            c.Request("P1", ImagePriority.Prefetch, _ => p1Ran = true);
            c.Request("P2", ImagePriority.Prefetch, _ => p2Ran = true);
            Task<string> tn;
            c.Request("N", ImagePriority.Normal, Sink(out tn));
            c.CancelQueued(ImagePriority.Prefetch);
            dl.Release("X");
            Await(tn);
            Assert.Equal(new[] { "X", "N" }, dl.Order().ToArray());
            Assert.False(aRan); Assert.False(p1Ran); Assert.False(p2Ran);
        }

        [Fact]
        public void Cancel_InFlightStillCached()
        {
            var dl = new FakeDl();
            dl.Gate("A");
            var c = new ImageFileCache(_dir, dl, 100000, 1, null);
            bool ran = false;
            var t = c.Request("A", ImagePriority.Normal, _ => ran = true);
            AwaitTask(dl.Started("A"));
            t.Cancel();
            dl.Release("A");
            Task<string> t2;
            c.Request("A", ImagePriority.Normal, Sink(out t2));
            Assert.NotNull(Await(t2));
            Assert.Equal(1, dl.Calls);
            Assert.False(ran);
        }

        [Fact]
        public void Failure_Throw_ThenRetryWorks()
        {
            var dl = new FakeDl { Throw = true };
            var c = new ImageFileCache(_dir, dl, 100000, 1, null);
            Assert.Null(Fetch(c, "A"));
            Assert.Empty(Directory.GetFiles(_dir));
            dl.Throw = false;
            Assert.NotNull(Fetch(c, "A"));
            Assert.Equal(2, dl.Calls);
        }

        [Fact]
        public void Failure_NonImageBytes_ThenRetryWorks()
        {
            var dl = new FakeDl { Bytes = new byte[] { 1, 2, 3, 4, 5 } };
            var c = new ImageFileCache(_dir, dl, 100000, 1, null);
            Assert.Null(Fetch(c, "A"));
            Assert.Empty(Directory.GetFiles(_dir));
            string p;
            Assert.False(c.TryGet("A", out p));
            dl.Bytes = Jpg(50);
            Assert.NotNull(Fetch(c, "A"));
            Assert.Equal(2, dl.Calls);
        }
    }
}
