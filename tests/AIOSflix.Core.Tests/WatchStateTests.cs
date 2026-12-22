using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AIOSflix.Core.Data;
using AIOSflix.Core.Playback;
using Newtonsoft.Json.Linq;
using Xunit;

namespace AIOSflix.Core.Tests
{
    public class WatchStateTests
    {
        static readonly Uri Server = new Uri("https://aio.example.test/");
        static readonly OpenedProfile Op = new OpenedProfile("uuid-1", "enc/pw+1");
        const string J = "https://aio.example.test/jellyfin/uuid-1/enc%2Fpw%2B1";
        static readonly PlayRef Ep = new PlayRef("series", "tt0000123", "tt0000123:1:2", null);
        static readonly PlayRef Mov = new PlayRef("movie", "tt0000456", "tt0000456", null);

        static string Fx(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", name + ".json"));
        static HttpResponseMessage R(HttpStatusCode s, string body = "") =>
            new HttpResponseMessage(s) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

        static (AioWatchState, FakeHandler, LocalWatchState, string) Make(Func<HttpRequestMessage, HttpResponseMessage> f)
        {
            var dir = Path.Combine(Path.GetTempPath(), "aiosflix-ws-" + Guid.NewGuid().ToString("N"));
            var local = new LocalWatchState(new WatchStore(dir), Op.Uuid);
            var h = new FakeHandler { Respond = f };
            return (new AioWatchState(h, Server, Op, local), h, local, dir);
        }

        [Fact]
        public async Task Writes_use_paths_bodies_and_ticks()
        {
            var (w, h, _, _) = Make(r => R(HttpStatusCode.NoContent));
            await w.StartAsync(Ep, 5000, 60000, default);
            await w.ProgressAsync(Ep, 15000, 60000, true, default);
            await w.StopAsync(Ep, 20000, 60000, default);
            Assert.Equal(new[] { J + "/Sessions/Playing", J + "/Sessions/Playing/Progress", J + "/Sessions/Playing/Stopped" },
                h.Requests.Select(r => r.RequestUri.AbsoluteUri).ToArray());
            Assert.All(h.Requests, r => Assert.Equal(HttpMethod.Post, r.Method));
            var b = JObject.Parse(h.Bodies[1]);
            Assert.Equal("a1410200000000007b00010002000000", (string)b["ItemId"]);
            Assert.Equal((string)b["ItemId"], (string)b["MediaSourceId"]);
            Assert.Equal(150000000L, (long)b["PositionTicks"]);
            Assert.Equal(600000000L, (long)b["RunTimeTicks"]);
            Assert.True((bool)b["IsPaused"]);
            Assert.Null(JObject.Parse(h.Bodies[0])["IsPaused"]);
            Assert.True(w.IsServer);
        }

        [Fact]
        public async Task PlaySessionId_is_stable_in_a_playback_and_new_in_the_next()
        {
            var (w, h, _, _) = Make(r => R(HttpStatusCode.NoContent));
            await w.StartAsync(Ep, 0, 60000, default);
            await w.ProgressAsync(Ep, 1000, 60000, false, default);
            await w.StopAsync(Ep, 2000, 60000, default);
            await w.StartAsync(Ep, 0, 60000, default);
            var ids = h.Bodies.Select(x => (string)JObject.Parse(x)["PlaySessionId"]).ToArray();
            Assert.Equal(32, ids[0].Length);
            Assert.Equal(ids[0], ids[1]);
            Assert.Equal(ids[0], ids[2]);
            Assert.NotEqual(ids[0], ids[3]);
        }

        [Fact]
        public void Pack_matches_the_documented_vector_and_rejects_the_rest()
        {
            Assert.Equal("a1410200000000007b00010002000000", JellyfinIds.Pack("series", "tt0000123", "tt0000123:1:2"));
            Assert.Equal("a141010000000001c8ffffffff000000", JellyfinIds.Pack("movie", "tt0000456", "tt0000456"));
            Assert.Equal("a14101000000bc614effffffff000000", JellyfinIds.Pack("movie", "tt12345678", "tt12345678"));
            Assert.Null(JellyfinIds.Pack("movie", "tt123", "tt123"));
            Assert.Null(JellyfinIds.Pack("series", "tt0000123", "tt0000123:x:2"));
            Assert.Null(JellyfinIds.Pack("series", "kitsu:1", "kitsu:1:1:2"));
        }

        [Fact]
        public async Task Item_from_resume_list_is_cached_for_later_writes()
        {
            var (w, h, _, _) = Make(r => r.Method == HttpMethod.Get ? R(HttpStatusCode.OK, Fx("jf_resume")) : R(HttpStatusCode.NoContent));
            var l = await w.ResumeAsync(Op, 12, default);
            Assert.Equal(J + "/UserItems/Resume?Limit=12&MediaTypes=Video", h.Requests[0].RequestUri.AbsoluteUri);
            Assert.Equal(2, l.Count); // the item without an IMDb id is skipped
            Assert.Equal(new ResumeItem("movie", "tt0000456", "tt0000456", "Synthetic Movie", null, 1800000, 7200000), l[0]);
            Assert.Equal(new ResumeItem("series", "tt0000123", "tt0000123:1:2", "Synthetic Show", null, 900000, 2700000), l[1]);
            await w.ProgressAsync(new PlayRef("movie", "tt0000456", "tt0000456", null), 1, 2, false, default);
            Assert.Equal("a14100000000000001c8000000010000", (string)JObject.Parse(h.Bodies[1])["ItemId"]);
        }

        [Fact]
        public async Task NextUp_parses_and_uses_series_imdb()
        {
            var (w, h, _, _) = Make(r => R(HttpStatusCode.OK, Fx("jf_nextup")));
            var l = await w.NextUpAsync(Op, 5, default);
            Assert.Equal(J + "/Shows/NextUp?Limit=5", h.Requests[0].RequestUri.AbsoluteUri);
            Assert.Equal(new ResumeItem("series", "tt0000789", "tt0000789:2:4", "Other Show", null, 0, 3000000), l.Single());
        }

        [Fact]
        public async Task Unpackable_id_goes_to_the_local_state()
        {
            var (w, h, local, _) = Make(r => R(HttpStatusCode.NoContent));
            local.Describe("kitsu:1", "Anime", null);
            var anime = new PlayRef("series", "kitsu:1", "kitsu:1:1:2", null);
            await w.StartAsync(anime, 5000, 100000, default);
            await w.ProgressAsync(anime, 6000, 100000, false, default);
            Assert.Empty(h.Requests);
            Assert.True(w.IsServer);
            Assert.Equal(6000, local.Find("kitsu:1", "kitsu:1:1:2").PositionMs);
        }

        [Fact]
        public async Task Not_found_falls_back_permanently_and_raises_once()
        {
            var (w, h, local, _) = Make(r => R(HttpStatusCode.NotFound, "{\"Message\":\"Jellyfin API is disabled\"}"));
            int raised = 0;
            w.FellBackToLocal += () => raised++;
            local.Describe("tt0000123", "Synthetic Show", null);
            await w.StartAsync(Ep, 5000, 60000, default);
            Assert.False(w.IsServer);
            Assert.Equal(1, raised);
            Assert.Equal(5000, local.Find("tt0000123", "tt0000123:1:2").PositionMs); // the failed write was replayed locally
            await w.ProgressAsync(Ep, 9000, 60000, false, default);
            await w.ResumeAsync(Op, 5, default);
            Assert.Single(h.Requests); // nothing more goes to the server
            Assert.Equal(1, raised);
            Assert.Equal(9000, local.Find("tt0000123", "tt0000123:1:2").PositionMs);
        }

        [Fact]
        public async Task Unauthorized_reads_empty_writes_swallowed_and_nothing_secret_is_logged()
        {
            var (w, h, _, _) = Make(r => R(HttpStatusCode.Unauthorized, "{\"Message\":\"Unauthorized\"}"));
            var log = new StringBuilder();
            w.Log = s => log.AppendLine(s);
            Assert.Empty(await w.ResumeAsync(Op, 5, default));
            Assert.Equal(AioErrorKind.WrongPassword, w.LastError.Kind);
            await w.StartAsync(Ep, 0, 60000, default);
            await w.ProgressAsync(Ep, 0, 60000, false, default);
            Assert.True(w.IsServer);
            Assert.DoesNotContain("enc", log.ToString());
            Assert.DoesNotContain("uuid-1", log.ToString());
        }

        [Fact]
        public async Task Local_state_saves_lists_and_drops_finished_items()
        {
            var dir = Path.Combine(Path.GetTempPath(), "aiosflix-ws-" + Guid.NewGuid().ToString("N"));
            var local = new LocalWatchState(new WatchStore(dir), "u");
            local.Describe("tt0000456", "Synthetic Movie", "img");
            await local.StartAsync(Mov, 300000, 7200000, default);
            var l = await local.ResumeAsync(Op, 10, default);
            Assert.Equal(new ResumeItem("movie", "tt0000456", "tt0000456", "Synthetic Movie", "img", 300000, 7200000), l.Single());
            Assert.Empty(await local.NextUpAsync(Op, 10, default));
            Assert.False(local.IsServer);
            await local.StopAsync(Mov, 7100000, 7200000, default);
            Assert.Empty(await local.ResumeAsync(Op, 10, default));
            Directory.Delete(dir, true);
        }
    }
}
