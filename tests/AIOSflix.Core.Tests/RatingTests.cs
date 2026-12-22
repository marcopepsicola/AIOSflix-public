using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using AIOSflix.Core.Data;
using AIOSflix.Core.Playback;
using AIOSflix.Core.Title;
using Newtonsoft.Json.Linq;
using Xunit;

namespace AIOSflix.Core.Tests
{
    public class RatingTests
    {
        static readonly Uri Server = new Uri("https://aio.example.test/");
        static readonly OpenedProfile Op = new OpenedProfile("uuid-1", "enc/pw+1");
        static string Dir() => Path.Combine(Path.GetTempPath(), "aiosflix-rt-" + Guid.NewGuid().ToString("N"));

        [Fact]
        public void Round_trip_isolation_and_clear()
        {
            var d = Dir();
            new RatingStore(d).Set("a", "tt1", TitleRating.Love);
            new RatingStore(d).Set("b", "tt1", TitleRating.NotForMe);
            var s = new RatingStore(d);
            Assert.Equal(TitleRating.Love, s.Get("a", "tt1"));
            Assert.Equal(TitleRating.NotForMe, s.Get("b", "tt1"));
            Assert.Equal(TitleRating.None, s.Get("a", "tt2"));
            s.Set("a", "tt1", TitleRating.None);
            Assert.Equal(TitleRating.None, new RatingStore(d).Get("a", "tt1"));
            Assert.Equal(TitleRating.NotForMe, new RatingStore(d).Get("b", "tt1"));
        }

        [Theory]
        [InlineData(TitleRating.NotForMe, "false", "2")]
        [InlineData(TitleRating.Like, "true", "6")]
        [InlineData(TitleRating.Love, "true", "10")]
        [InlineData(TitleRating.None, "null", "null")]
        public async Task Mirror_url_and_body(TitleRating r, string likes, string rating)
        {
            var h = new FakeHandler { Respond = _ => new HttpResponseMessage(HttpStatusCode.NoContent) };
            var ok = await new RatingMirror(h, Server, Op).SendAsync("movie", "tt0000456", r);
            Assert.True(ok);
            var req = h.Requests.Single();
            Assert.Equal(HttpMethod.Post, req.Method);
            var id = JellyfinIds.Pack("movie", "tt0000456", "tt0000456");
            Assert.EndsWith("/jellyfin/uuid-1/enc%2Fpw%2B1/UserItems/" + Uri.EscapeDataString(id) + "/UserData", req.RequestUri.AbsoluteUri);
            var b = JObject.Parse(h.Bodies.Single());
            Assert.Equal(2, b.Count);
            Assert.Equal(likes, b["Likes"].Type == JTokenType.Null ? "null" : b["Likes"].ToString().ToLowerInvariant());
            Assert.Equal(rating, b["Rating"].Type == JTokenType.Null ? "null" : b["Rating"].ToString());
            Assert.Null(b["IsFavorite"]);
        }

        [Fact]
        public async Task Mirror_failure_keeps_local_and_never_throws()
        {
            foreach (var h in new[] {
                new FakeHandler { Respond = _ => new HttpResponseMessage(HttpStatusCode.NotFound) },
                new FakeHandler { Respond = _ => throw new HttpRequestException("boom") } })
            {
                var d = Dir();
                var tr = new TitleRatings(new RatingStore(d), new RatingMirror(h, Server, Op), "uuid-1");
                Assert.False(await tr.SetAsync("movie", "tt0000456", TitleRating.Like));
                Assert.Equal(TitleRating.Like, new RatingStore(d).Get("uuid-1", "tt0000456"));
            }
        }

        static MetaPreview M(string id, string type = "movie", params string[] genres) =>
            new MetaPreview(id, type, id, null, null, null, null, genres, null, null, null, null);
        static CatalogDef C(string type, string id, params string[] genreOpts) =>
            new CatalogDef(type, id, id, genreOpts == null ? new CatalogExtra[0] : new[] { new CatalogExtra("genre", false, genreOpts) });

        [Fact]
        public void Choose_cases()
        {
            var t = M("x", "movie", "Drama", "Comedy");
            var cats = new[] { C("series", "s", "Drama"), C("movie", "nogenre", null), C("movie", "m2", "comedy"), C("movie", "m1", "DRAMA") };
            var (c, g) = SimilarQuery.Choose(t, cats);
            Assert.Equal("m1", c.Id); Assert.Equal("DRAMA", g);
            (c, g) = SimilarQuery.Choose(t, new[] { cats[0], cats[2] });
            Assert.Equal("m2", c.Id); Assert.Equal("comedy", g);
            (c, g) = SimilarQuery.Choose(t, new[] { cats[0] });
            Assert.Null(c); Assert.Null(g);
            (c, _) = SimilarQuery.Choose(t, new[] { new CatalogDef("movie", "p", "p", new CatalogExtra[0]) });
            Assert.Null(c);
        }

        [Fact]
        public void Filter_and_Result()
        {
            var t = M("x");
            var items = new[] { M("x"), M("a"), M("a"), M("b") };
            Assert.Equal(new[] { "a", "b" }, SimilarQuery.Filter(t, items).Select(m => m.Id));
            Assert.Equal(40, SimilarQuery.Filter(t, Enumerable.Range(0, 100).Select(i => M("i" + i))).Count);
            var src = new[] { M("s1") };
            Assert.Equal("s1", SimilarQuery.Result(t, null, src).Single().Id);
            Assert.Equal("s1", SimilarQuery.Result(t, new[] { M("x") }, src).Single().Id);
            Assert.Equal("a", SimilarQuery.Result(t, new[] { M("a") }, src).Single().Id);
        }
    }
}
