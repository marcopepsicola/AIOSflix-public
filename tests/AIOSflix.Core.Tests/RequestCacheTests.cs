using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AIOSflix.Core.Data;
using Xunit;

namespace AIOSflix.Core.Tests
{
    public class RequestCacheTests
    {
        sealed class FakeClock : IClock
        {
            public DateTimeOffset Now = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
            public DateTimeOffset UtcNow => Now;
        }

        sealed class FakeStorage : ICacheStorage
        {
            public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
            public string Read(string key) => Files.TryGetValue(key, out var v) ? v : null;
            public void Write(string key, string content) { Files[key] = content; }
            public void Delete(string key) { Files.Remove(key); }
        }

        const string Enc = "ENCRYPTED-SECRET-xyz";
        static readonly Uri Server = new Uri("https://aio.example.test/");
        static readonly OpenedProfile P1 = new OpenedProfile("uuid-one", Enc);
        static readonly OpenedProfile P2 = new OpenedProfile("uuid-two", Enc);
        static readonly CatalogDef Cat = new CatalogDef("movie", "top", "Top", null);

        static string Page(string id, int? maxAge = null) =>
            "{\"metas\":[{\"id\":\"" + id + "\",\"type\":\"movie\",\"name\":\"N" + id + "\"}]" + (maxAge == null ? "" : ",\"cacheMaxAge\":" + maxAge) + "}";

        sealed class Rig
        {
            public FakeClock Clock = new FakeClock();
            public FakeStorage Storage = new FakeStorage();
            public FakeHandler Http = new FakeHandler();
            public RequestCache Cache;
            public CachedDataSource Data;
            public string Body = Page("a");
            public bool Down;
            public Rig(FakeStorage storage = null)
            {
                if (storage != null) Storage = storage;
                Http.Respond = req =>
                {
                    if (Down) throw new HttpRequestException("down");
                    var body = req.RequestUri.AbsolutePath.Contains("/meta/") ? "{\"meta\":{\"id\":\"tt1\",\"type\":\"movie\",\"name\":\"M\"}}" : Body;
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
                };
                var client = new AioClient(Http);
                client.RestoreSession(Server, "c=1");
                Cache = new RequestCache(Storage, Clock);
                Data = new CachedDataSource(client, Cache);
            }
            public Task<CatalogPage> Get(OpenedProfile p = null) => Data.GetPageAsync(p ?? P1, Cat, new CatalogQuery(), CancellationToken.None);
        }

        [Fact]
        public async Task Fresh_copy_is_served_without_a_request()
        {
            var r = new Rig();
            await r.Get();
            r.Clock.Now += TimeSpan.FromMinutes(29);
            var page = await r.Get();
            Assert.Equal("a", page.Metas[0].Id);
            Assert.Single(r.Http.Requests);
        }

        [Fact]
        public async Task Response_cacheMaxAge_overrides_the_default()
        {
            var r = new Rig { Body = Page("a", 60) };
            await r.Get();
            r.Clock.Now += TimeSpan.FromSeconds(61);
            r.Body = Page("b");
            Assert.Equal("a", (await r.Get()).Metas[0].Id); // stale: served at once
            await r.Cache.WhenIdleAsync();
            Assert.Equal(2, r.Http.Requests.Count);
        }

        [Fact]
        public async Task Stale_copy_is_served_then_refreshed_once()
        {
            var r = new Rig();
            await r.Get();
            r.Clock.Now += TimeSpan.FromMinutes(31);
            r.Body = Page("b");
            var first = await r.Get();
            var second = await r.Get();
            Assert.Equal("a", first.Metas[0].Id);
            await r.Cache.WhenIdleAsync();
            Assert.Equal(2, r.Http.Requests.Count); // one refresh for both reads
            Assert.Equal("b", (await r.Get()).Metas[0].Id);
            Assert.Equal(2, r.Http.Requests.Count);
            Assert.False(r.Data.IsOffline);
            Assert.NotNull(second);
        }

        [Fact]
        public async Task Failed_refresh_keeps_the_copy_and_sets_offline_until_next_success()
        {
            var r = new Rig();
            await r.Get();
            r.Clock.Now += TimeSpan.FromHours(1);
            r.Down = true;
            Assert.Equal("a", (await r.Get()).Metas[0].Id);
            await r.Cache.WhenIdleAsync();
            await Task.Delay(50);
            Assert.True(r.Data.IsOffline);
            Assert.Equal("a", (await r.Get()).Metas[0].Id);
            await r.Cache.WhenIdleAsync();
            r.Down = false;
            await r.Cache.WhenIdleAsync();
            await r.Get();
            await r.Cache.WhenIdleAsync();
            Assert.False(r.Data.IsOffline);
        }

        [Fact]
        public async Task Disk_copy_serves_a_new_session_and_a_miss_with_no_copy_throws()
        {
            var r = new Rig();
            await r.Get();
            var r2 = new Rig(r.Storage) { Down = true };
            r2.Clock.Now += TimeSpan.FromHours(2);
            Assert.Equal("a", (await r2.Get()).Metas[0].Id);
            await r2.Cache.WhenIdleAsync();
            var r3 = new Rig { Down = true };
            await Assert.ThrowsAsync<AioException>(() => r3.Get());
        }

        [Fact]
        public async Task Corrupt_file_is_a_miss_and_is_deleted()
        {
            var r = new Rig();
            await r.Get();
            var key = r.Storage.Files.Keys.Single();
            r.Storage.Files[key] = "{not json";
            var r2 = new Rig(r.Storage);
            Assert.Equal("a", (await r2.Get()).Metas[0].Id);
            Assert.Single(r2.Http.Requests);
            Assert.StartsWith("{\"body\"", r2.Storage.Files[key]); // rewritten with a good copy
        }

        [Fact]
        public async Task Profiles_do_not_share_copies()
        {
            var r = new Rig();
            await r.Get(P1);
            await r.Get(P2);
            Assert.Equal(2, r.Http.Requests.Count);
            Assert.Equal(2, r.Storage.Files.Count);
        }

        [Fact]
        public async Task No_credential_in_keys_or_contents()
        {
            var r = new Rig();
            await r.Get();
            await r.Data.GetMetaAsync(P1, "movie", "tt1", CancellationToken.None);
            Assert.Equal(2, r.Storage.Files.Count);
            foreach (var kv in r.Storage.Files)
            {
                Assert.DoesNotContain(Enc, kv.Key);
                Assert.DoesNotContain(Enc, kv.Value);
                Assert.DoesNotContain("c=1", kv.Value);
                Assert.Matches("^[0-9a-f]{64}$", kv.Key);
            }
        }
    }
}
