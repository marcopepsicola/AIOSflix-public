using System;
using System.Collections.Generic;
using System.IO;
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
    sealed class FakeHandler : HttpMessageHandler
    {
        public readonly List<HttpRequestMessage> Requests = new List<HttpRequestMessage>();
        public readonly List<string> Bodies = new List<string>();
        public Func<HttpRequestMessage, HttpResponseMessage> Respond;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            Requests.Add(r);
            Bodies.Add(r.Content == null ? null : await r.Content.ReadAsStringAsync());
            return Respond(r);
        }
    }

    public class AioTests
    {
        const string Pw = "S3cret-Plain!";
        static readonly Uri Server = new Uri("https://aio.example.test/");

        static string Fx(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", name + ".json"));
        static HttpResponseMessage Json(HttpStatusCode s, string body) =>
            new HttpResponseMessage(s) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        static HttpResponseMessage Fixture(string name, HttpStatusCode s = HttpStatusCode.OK) => Json(s, Fx(name));
        static (AioClient, FakeHandler) Make(Func<HttpRequestMessage, HttpResponseMessage> f)
        { var h = new FakeHandler { Respond = f }; return (new AioClient(h), h); }

        static async Task<(AioClient, FakeHandler)> SignedIn()
        {
            var (c, h) = Make(r =>
            {
                if (r.RequestUri.AbsolutePath.EndsWith("/user/session"))
                {
                    var resp = Fixture("session_number");
                    resp.Headers.Add("Set-Cookie", "aiostreams.config-session=abc123; Path=/api; HttpOnly");
                    return resp;
                }
                if (r.RequestUri.AbsolutePath == "/api/v1/profiles" && r.Method == HttpMethod.Get) return Fixture("profiles");
                if (r.RequestUri.AbsolutePath == "/api/v1/profiles") return Fixture("added");
                if (r.RequestUri.AbsolutePath.EndsWith("/open")) return Fixture("open");
                if (r.RequestUri.AbsolutePath.EndsWith("manifest.json")) return Fixture("manifest");
                return Fixture("catalog");
            });
            await c.SignInAsync(Server, "user", Pw, default);
            return (c, h);
        }

        [Fact]
        public async Task SignIn_SendsBasicAndBody_CapturesCookie_ResendsOnApiOnly()
        {
            var (c, h) = await SignedIn();
            var req = h.Requests[0];
            Assert.Equal("Basic", req.Headers.Authorization.Scheme);
            Assert.Equal("user:" + Pw, Encoding.UTF8.GetString(Convert.FromBase64String(req.Headers.Authorization.Parameter)));
            Assert.Equal("{\"remember\":true}", h.Bodies[0]);
            Assert.Equal("aiostreams.config-session=abc123", c.SessionCookie);

            await c.GetProfilesAsync(default);
            Assert.Equal("aiostreams.config-session=abc123", h.Requests[1].Headers.GetValues("Cookie").Single());

            var op = await c.OpenProfileAsync("p1", default);
            await c.GetManifestAsync(op, default);
            Assert.False(h.Requests.Last().Headers.Contains("Cookie"));
        }

        [Fact]
        public async Task SignIn_KeepsEveryCookieNameValuePair()
        {
            var (c, _) = Make(r =>
            {
                var resp = Fixture("session_number");
                resp.Headers.Add("Set-Cookie", "aiostreams.config-session=abc123; Path=/api; HttpOnly; Secure");
                resp.Headers.Add("Set-Cookie", "aiostreams.has-config-session=1; Path=/");
                return resp;
            });
            await c.SignInAsync(Server, "u", "p", default);
            Assert.Equal("aiostreams.config-session=abc123; aiostreams.has-config-session=1", c.SessionCookie);
        }

        [Fact]
        public async Task RedirectToLoginPage_IsASessionProblem_NotNotJson()
        {
            var (c, _) = Make(r =>
            {
                var resp = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<html>login</html>", Encoding.UTF8, "text/html") };
                resp.RequestMessage = new HttpRequestMessage(HttpMethod.Get, "https://aio.example.test/login?next=%2Fapi%2Fv1%2Fprofiles");
                return resp;
            });
            c.RestoreSession(Server, "aiostreams.config-session=expired");
            var ex = await Assert.ThrowsAsync<AioException>(() => c.GetProfilesAsync(default));
            Assert.Equal(AioErrorKind.WrongPassword, ex.Kind);
            Assert.Contains("Sign in again", ex.UserMessage);
        }

        [Fact]
        public async Task SignIn_ExpiresAt_NumberAndIsoBoth()
        {
            var (c, _) = Make(r => Fixture("session_number"));
            var s = await c.SignInAsync(Server, "u", "p", default);
            Assert.Equal("u-123", s.Uuid);
            Assert.True(s.Remembered);
            Assert.Equal(2030, s.ExpiresAt.Value.Year);
            var (c2, _) = Make(r => Fixture("session_iso"));
            Assert.Equal(2030, (await c2.SignInAsync(Server, "u", "p", default)).ExpiresAt.Value.Year);
        }

        [Fact]
        public async Task Profiles_ParsedTolerantly()
        {
            var (c, _) = await SignedIn();
            var page = await c.GetProfilesAsync(default);
            Assert.Equal(50, page.Limit);
            Assert.Equal(2, page.Profiles.Count); // entry without id/uuid skipped
            Assert.Equal("Alpha", page.Profiles[0].Label);
            Assert.Null(page.Profiles[0].Alias);
            Assert.True(page.Profiles[1].NeedsRelink);
            Assert.Null(page.Profiles[1].LastOpenedAt);
        }

        [Fact]
        public async Task Open_KeepsOnlyUuidAndEncrypted_NoPlaintext()
        {
            var (c, _) = await SignedIn();
            var op = await c.OpenProfileAsync("p1", default);
            Assert.Equal("u-1", op.Uuid);
            Assert.Equal("enc/pw+1", op.EncryptedPassword);
            Assert.DoesNotContain("PLAINTEXT-FROM-SERVER", op.ToString());
            Assert.Equal(new[] { "EncryptedPassword", "Uuid" }, typeof(OpenedProfile).GetProperties().Select(p => p.Name).Where(n => n != "EqualityContract").OrderBy(n => n).ToArray());
        }

        [Fact]
        public async Task AddProfile_SendsBody_ParsesProfile_Duplicate409()
        {
            var (c, h) = await SignedIn();
            var p = await c.AddProfileAsync("u-9", Pw, "New", "nw", default);
            Assert.Equal("p9", p.Id);
            Assert.Contains("\"alias\":\"nw\"", h.Bodies.Last());
            h.Respond = r => Fixture("error_conflict", HttpStatusCode.Conflict);
            var ex = await Assert.ThrowsAsync<AioException>(() => c.AddProfileAsync("u-9", Pw, "New", null, default));
            Assert.Equal(AioErrorKind.Duplicate, ex.Kind);
            Assert.DoesNotContain(Pw, ex.UserMessage);
            Assert.DoesNotContain(Pw, ex.ToString());
        }

        [Fact]
        public async Task Manifest_And_AddonUrls_Escaped()
        {
            var (c, h) = await SignedIn();
            var op = await c.OpenProfileAsync("p1", default);
            var m = await c.GetManifestAsync(op, default);
            Assert.Equal("https://aio.example.test/stremio/u-1/enc%2Fpw%2B1/manifest.json", h.Requests.Last().RequestUri.OriginalString);
            Assert.Equal(2, m.Catalogs.Count); // entry without type/id skipped
            Assert.Equal("top/rated", m.Catalogs[0].Id);
            Assert.True(m.Catalogs[0].Extra[1].IsRequired);
            Assert.Equal(new[] { "Drama", "Comedy" }, m.Catalogs[0].Extra[1].Options);
            await c.GetCatalogAsync(op, m.Catalogs[0], 0, default);
            Assert.Equal("https://aio.example.test/stremio/u-1/enc%2Fpw%2B1/catalog/movie/top%2Frated.json", h.Requests.Last().RequestUri.OriginalString);
            await c.GetCatalogAsync(op, m.Catalogs[0], 20, default);
            Assert.Equal("https://aio.example.test/stremio/u-1/enc%2Fpw%2B1/catalog/movie/top%2Frated/skip=20.json", h.Requests.Last().RequestUri.OriginalString);
        }

        [Fact]
        public async Task Catalog_SkipsMetasWithoutIdTypeName_IgnoresUnknown_RatingNumberOrString()
        {
            var (c, _) = await SignedIn();
            var op = await c.OpenProfileAsync("p1", default);
            var metas = await c.GetCatalogAsync(op, new CatalogDef("movie", "x", "X", new CatalogExtra[0]), 0, default);
            Assert.Equal(new[] { "m1", "m3" }, metas.Select(m => m.Id).ToArray());
            Assert.Equal("7.5", metas[0].ImdbRating);
            Assert.Equal("8.1", metas[1].ImdbRating);
            Assert.Equal("2 Seasons", metas[1].Runtime);
            Assert.Equal(new[] { "Drama", "Comedy" }, metas[0].Genres);
        }

        // Decision: HTTP 200 with {err} instead of {metas} is an error (Server), not an empty catalog,
        // so the UI can tell "failed" from "nothing here". An explicit {"metas":[]} is a genuinely empty catalog.
        [Fact]
        public async Task Catalog_ErrAtHttp200_IsServerError_EmptyMetasIsEmpty()
        {
            var (c, h) = await SignedIn();
            var op = await c.OpenProfileAsync("p1", default);
            var def = new CatalogDef("movie", "x", "X", new CatalogExtra[0]);
            h.Respond = r => Fixture("catalog_err");
            var ex = await Assert.ThrowsAsync<AioException>(() => c.GetCatalogAsync(op, def, 0, default));
            Assert.Equal(AioErrorKind.Server, ex.Kind);
            h.Respond = r => Json(HttpStatusCode.OK, "{\"metas\":[]}");
            Assert.Empty(await c.GetCatalogAsync(op, def, 0, default));
        }

        [Theory]
        [InlineData(401, "error_invalid", AioErrorKind.WrongPassword)]
        [InlineData(404, "error_invalid", AioErrorKind.WrongPassword)]
        [InlineData(429, "error_invalid", AioErrorKind.RateLimited)]
        [InlineData(404, "error_conflict", AioErrorKind.NotFound)]
        [InlineData(500, "error_conflict", AioErrorKind.Server)]
        public async Task SignIn_HttpErrors_Mapped(int status, string fixture, AioErrorKind kind)
        {
            var (c, _) = Make(r => Fixture(fixture, (HttpStatusCode)status));
            var ex = await Assert.ThrowsAsync<AioException>(() => c.SignInAsync(Server, "u", Pw, default));
            Assert.Equal(kind, ex.Kind);
            Assert.False(string.IsNullOrWhiteSpace(ex.UserMessage));
            Assert.DoesNotContain(Pw, ex.ToString());
        }

        [Fact]
        public async Task Network_Failure_And_Timeout_AreUnreachable_BadJson_IsBadResponse()
        {
            var (c, _) = Make(r => throw new HttpRequestException("boom " + Pw));
            var ex = await Assert.ThrowsAsync<AioException>(() => c.SignInAsync(Server, "u", Pw, default));
            Assert.Equal(AioErrorKind.Unreachable, ex.Kind);
            Assert.DoesNotContain(Pw, ex.UserMessage);
            var (c2, _) = Make(r => throw new TaskCanceledException());
            Assert.Equal(AioErrorKind.Unreachable, (await Assert.ThrowsAsync<AioException>(() => c2.SignInAsync(Server, "u", "p", default))).Kind);
            var (c3, _) = Make(r => Json(HttpStatusCode.OK, "<html>"));
            Assert.Equal(AioErrorKind.BadResponse, (await Assert.ThrowsAsync<AioException>(() => c3.SignInAsync(Server, "u", "p", default))).Kind);
        }

        [Fact]
        public async Task LiveDataSource_Flows_ThroughClient()
        {
            var (c, _) = await SignedIn();
            var ds = new LiveDataSource(c);
            var profiles = await ds.GetProfilesAsync(default);
            var op = await ds.OpenAsync(profiles[0], default);
            var cats = await ds.GetCatalogsAsync(op, default);
            var metas = await ds.GetMetasAsync(op, cats[0], 0, default);
            Assert.Equal(2, metas.Count);
        }

        [Fact]
        public async Task DemoDataSource_ReadsBundledJson()
        {
            var ds = new DemoDataSource(Path.Combine(AppContext.BaseDirectory, "demo"));
            var profiles = await ds.GetProfilesAsync(default);
            Assert.Equal(7, profiles.Count);
            var op = await ds.OpenAsync(profiles[0], default);
            var cats = await ds.GetCatalogsAsync(op, default);
            Assert.Equal(9, cats.Count); // 7 + the two Top 10 rows (10 items each)
            foreach (var cat in cats)
            {
                var metas = await ds.GetMetasAsync(op, cat, 0, default);
                Assert.InRange(metas.Count, 10, 18);
                Assert.All(metas, m =>
                {
                    Assert.StartsWith("res/demo/img/", m.Poster);
                    Assert.NotEmpty(m.Genres);
                    Assert.NotNull(m.ImdbRating);
                    Assert.NotNull(m.ReleaseInfo);
                    Assert.NotNull(m.Runtime);
                    Assert.NotNull(m.Description);
                });
            }
        }

        [Fact]
        public void FileSecureStore_RoundTrip_Remove_NoPlaintext()
        {
            var dir = Path.Combine(Path.GetTempPath(), "aiosflix-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                var s = new FileSecureStore(dir);
                Assert.Null(s.Get(StoreKeys.Cookie));
                s.Set(StoreKeys.Cookie, "aiostreams.config-session=abc");
                s.Set(StoreKeys.Server, "https://aio.example.test/");
                s.Set(StoreKeys.Uuid, "u-1");
                s.Set(StoreKeys.EncryptedPassword, "enc");
                Assert.Equal("u-1", new FileSecureStore(dir).Get(StoreKeys.Uuid));
                s.Remove(StoreKeys.Cookie);
                Assert.Null(s.Get(StoreKeys.Cookie));
                Assert.DoesNotContain(Pw, File.ReadAllText(Path.Combine(dir, "store.json")));
            }
            finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
        }

        [Fact]
        public async Task Password_NeverInRecordsOrExceptions_AfterFullFlow()
        {
            var (c, _) = await SignedIn();
            var all = new List<object>
            {
                await c.GetProfilesAsync(default), await c.OpenProfileAsync("p1", default),
                await c.AddProfileAsync("u-9", Pw, "New", null, default), c.SessionCookie,
            };
            foreach (var o in all) Assert.DoesNotContain(Pw, o.ToString());
        }
    }
}
