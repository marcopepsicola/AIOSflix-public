using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using AIOSflix.Core.Data;
using Xunit;

namespace AIOSflix.Core.Tests
{
    public class MediaTests
    {
        static readonly Uri Server = new Uri("https://aio.example.test/");
        static readonly OpenedProfile Op = new OpenedProfile("u/1", "enc/pw+1");

        static string Fx(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", name + ".json"));
        static HttpResponseMessage Resp(HttpStatusCode s, string body) =>
            new HttpResponseMessage(s) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

        static (AioClient, FakeHandler) Make(HttpStatusCode s, string fixture)
        {
            var h = new FakeHandler { Respond = r => Resp(s, Fx(fixture)) };
            var c = new AioClient(h);
            c.RestoreSession(Server, "aiostreams.config-session=abc");
            return (c, h);
        }

        [Fact]
        public async Task Meta_keeps_incomplete_videos_season0_and_sorts_nulls_last()
        {
            var (c, h) = Make(HttpStatusCode.OK, "meta_series");
            var m = await c.GetMetaAsync(Op, "series", "tt-syn-1", default);
            Assert.Equal("Synthetic Show", m.Preview.Name);
            Assert.Equal(new[] { "tt-syn-1:0:1", "tt-syn-1:1:1", "tt-syn-1:1:2", "tt-syn-1:2:1", "tt-syn-1:x" }, m.Videos.Select(v => v.Id).ToArray());
            Assert.Equal(0, m.Videos[0].Season);
            Assert.Null(m.Videos[1].Title);
            Assert.Null(m.Videos[4].Season);
            Assert.Equal("Second.", m.Videos[2].Overview);
            Assert.Equal("https://aio.example.test/stremio/u%2F1/enc%2Fpw%2B1/meta/series/tt-syn-1.json", h.Requests[0].RequestUri.OriginalString);
        }

        [Fact]
        public async Task Meta_404_is_NotFound()
        {
            var (c, _) = Make(HttpStatusCode.NotFound, "not_found");
            var ex = await Assert.ThrowsAsync<AioException>(() => c.GetMetaAsync(Op, "movie", "nope", default));
            Assert.Equal(AioErrorKind.NotFound, ex.Kind);
        }

        [Fact]
        public async Task Streams_parse_every_kind_and_ignore_unknown_fields()
        {
            var (c, _) = Make(HttpStatusCode.OK, "streams_mixed");
            var s = await c.GetStreamsAsync(Op, "movie", "tt1", default);
            Assert.Equal(6, s.Count);
            Assert.Equal("https://cdn.example.test/v.mkv", s[0].Url);
            Assert.True(s[0].NotWebReady);
            Assert.Equal("bg1", s[0].BingeGroup);
            Assert.Equal("abc123", s[0].VideoHash);
            Assert.Equal(1234567890L, s[0].VideoSize);
            Assert.Equal("My File.mkv", s[0].Filename);
            Assert.Equal("UA-X", s[0].RequestHeaders["User-Agent"]);
            Assert.Equal("c=1", s[0].RequestHeaders["Cookie"]);
            Assert.Equal(2, s[0].RequestHeaders.Count);
            Assert.Null(s[1].Url);
            Assert.Equal("0123456789abcdef0123456789abcdef01234567", s[1].InfoHash);
            Assert.Equal(3, s[1].FileIdx);
            Assert.Equal("abcDEF12345", s[2].YtId);
            Assert.Equal("https://web.example.test/open", s[3].ExternalUrl);
            Assert.Equal("error", s[4].DataType);
            Assert.Equal("Provider down", s[4].ErrorTitle);
            Assert.Equal("statistic", s[5].DataType);
            Assert.Equal("https://stats.example.test/", s[5].ExternalUrl);
            Assert.Empty(s[1].RequestHeaders);
        }

        [Fact]
        public async Task Subtitles_keep_error_entry_identifiable()
        {
            var (c, _) = Make(HttpStatusCode.OK, "subtitles_error");
            var l = await c.GetSubtitlesAsync(Op, "movie", "tt1", null, default);
            Assert.Equal(2, l.Count);
            Assert.False(l[0].IsError);
            Assert.Equal("eng", l[0].Lang);
            Assert.True(l[1].IsError);
            Assert.Null(l[1].Url);
        }

        [Fact]
        public void Urls_escape_ids_and_add_subtitle_extras_only_when_present()
        {
            var root = "https://aio.example.test/stremio/u%2F1/enc%2Fpw%2B1";
            Assert.Equal(root + "/meta/series/tt%3A1%2Fx.json", AddonUrls.Meta(Server, Op, "series", "tt:1/x"));
            Assert.Equal(root + "/stream/movie/tt%3A1%2Fx.json", AddonUrls.Stream(Server, Op, "movie", "tt:1/x"));
            Assert.Equal(root + "/subtitles/movie/tt1.json", AddonUrls.Subtitles(Server, Op, "movie", "tt1", null));
            var s = new StreamItem(null, null, null, null, null, null, null, false, null, null, 99L, "h&1", "a b.mkv", null, null);
            Assert.Equal(root + "/subtitles/movie/tt1/videoHash=h%261&videoSize=99&filename=a%20b.mkv.json", AddonUrls.Subtitles(Server, Op, "movie", "tt1", s));
            var none = new StreamItem(null, null, null, null, null, null, null, false, null, null, null, null, null, null, null);
            Assert.Equal(root + "/subtitles/movie/tt1.json", AddonUrls.Subtitles(Server, Op, "movie", "tt1", none));
        }

        [Fact]
        public async Task EncryptedPassword_is_read_from_user_route_with_basic_auth()
        {
            var (c, h) = Make(HttpStatusCode.OK, "user");
            Assert.Equal("enc/pw+1", await c.GetEncryptedPasswordAsync(Server, "u-1", "pw", default));
            var r = h.Requests[0];
            Assert.Equal("/api/v1/user", r.RequestUri.AbsolutePath);
            Assert.Equal(HttpMethod.Get, r.Method);
            Assert.Equal("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("u-1:pw")), r.Headers.Authorization.ToString());
        }

        [Fact]
        public async Task EncryptedPassword_missing_is_null()
        {
            var (c, _) = Make(HttpStatusCode.OK, "user_noenc");
            Assert.Null(await c.GetEncryptedPasswordAsync(Server, "u-1", "pw", default));
        }

        static DemoDataSource Demo() => new DemoDataSource(Path.Combine(AppContext.BaseDirectory, "demo"));

        [Fact]
        public async Task Demo_series_meta_has_videos_and_streams_and_subtitle_exist()
        {
            var d = Demo();
            var cat = (await d.GetCatalogsAsync(null, default)).First(x => x.Type == "series");
            var first = (await d.GetMetasAsync(null, cat, 0, default)).First();
            var m = await d.GetMetaAsync(null, "series", first.Id, default);
            Assert.Equal(6, m.Videos.Count);
            Assert.Equal(new int?[] { 1, 1, 1, 2, 2, 2 }, m.Videos.Select(v => v.Season).ToArray());
            var s = await d.GetStreamsAsync(null, "series", m.Videos[0].Id, default);
            Assert.Equal(3, s.Count);
            Assert.All(s, x => Assert.StartsWith("https://", x.Url));
            var subs = await d.GetSubtitlesAsync(null, "series", m.Videos[0].Id, s[0], default);
            Assert.True(File.Exists(subs.Single().Url));
        }

        [Fact]
        public async Task Demo_unknown_meta_is_NotFound()
        {
            var ex = await Assert.ThrowsAsync<AioException>(() => Demo().GetMetaAsync(null, "movie", "nope", default));
            Assert.Equal(AioErrorKind.NotFound, ex.Kind);
        }
    }
}
