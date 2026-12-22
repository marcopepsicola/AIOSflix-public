using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace AIOSflix.Core.Data
{
    /// <summary>
    /// AIOStreams client. The session cookie (aiostreams.config-session) is kept as "name=value" and re-sent only
    /// on /api calls (cookie path is /api); a hand-held string works with any HttpMessageHandler. Nothing is logged.
    /// </summary>
    public sealed class AioClient : IAioClient
    {
        public const string CookieName = "aiostreams.config-session";
        readonly HttpClient _http;
        Uri _server;

        public AioClient(HttpMessageHandler handler) { _http = new HttpClient(handler, false) { Timeout = TimeSpan.FromSeconds(30) }; }

        public Uri Server => _server;
        public string SessionCookie { get; private set; }

        /// <summary>Restore a stored session (server + cookie) without signing in.</summary>
        public void RestoreSession(Uri server, string cookie) { _server = server; SessionCookie = cookie; }

        public async Task<SessionInfo> SignInAsync(Uri server, string user, string password, CancellationToken ct)
        {
            _server = server;
            var req = new HttpRequestMessage(HttpMethod.Post, AddonUrls.Base(server) + "/api/v1/user/session");
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic",
                Convert.ToBase64String(Encoding.UTF8.GetBytes(user + ":" + password)));
            req.Content = Json("{\"remember\":true}");
            var (resp, body) = await SendAsync(req, ct).ConfigureAwait(false);
            var data = Data(resp, body);
            // Every cookie the server sets goes back on later calls (name=value only): the session cookie is the one
            // that matters, and a server behind a proxy may add others it expects to see again.
            if (resp.Headers.TryGetValues("Set-Cookie", out var cookies))
            {
                var pairs = new List<string>();
                foreach (var c in cookies)
                {
                    var nv = c.Split(';')[0].Trim();
                    if (nv.IndexOf('=') > 0 && !nv.EndsWith("=", StringComparison.Ordinal)) pairs.Add(nv);
                }
                if (pairs.Count > 0) SessionCookie = string.Join("; ", pairs);
            }
            return AioJson.Session(data);
        }

        public async Task<ProfilesPage> GetProfilesAsync(CancellationToken ct) =>
            AioJson.Profiles(await ApiAsync(HttpMethod.Get, "/api/v1/profiles", null, ct).ConfigureAwait(false));

        public async Task<OpenedProfile> OpenProfileAsync(string id, CancellationToken ct) =>
            AioJson.Opened(await ApiAsync(HttpMethod.Post, "/api/v1/profiles/" + Uri.EscapeDataString(id) + "/open", null, ct).ConfigureAwait(false));

        public async Task<ConfigProfile> AddProfileAsync(string uuid, string password, string label, string alias, CancellationToken ct)
        {
            var o = new JObject { ["uuid"] = uuid, ["password"] = password, ["label"] = label };
            if (!string.IsNullOrEmpty(alias)) o["alias"] = alias;
            return AioJson.ProfileData(await ApiAsync(HttpMethod.Post, "/api/v1/profiles", o.ToString(Newtonsoft.Json.Formatting.None), ct).ConfigureAwait(false));
        }

        public async Task<string> GetBodyAsync(string url, CancellationToken ct)
        {
            var (resp, body) = await SendAsync(new HttpRequestMessage(HttpMethod.Get, url), ct).ConfigureAwait(false);
            Check(resp, body);
            return body;
        }

        public async Task<Manifest> GetManifestAsync(OpenedProfile p, CancellationToken ct)
        {
            var (resp, body) = await SendAsync(new HttpRequestMessage(HttpMethod.Get, AddonUrls.Manifest(Need(), p)), ct).ConfigureAwait(false);
            Check(resp, body);
            return AioJson.Manifest(body);
        }

        public async Task<IReadOnlyList<MetaPreview>> GetCatalogAsync(OpenedProfile p, CatalogDef c, int skip, CancellationToken ct) =>
            (await GetCatalogPageAsync(p, c, new CatalogQuery(skip), ct).ConfigureAwait(false)).Metas;

        public async Task<CatalogPage> GetCatalogPageAsync(OpenedProfile p, CatalogDef c, CatalogQuery q, CancellationToken ct)
        {
            q ??= new CatalogQuery();
            var (resp, body) = await SendAsync(new HttpRequestMessage(HttpMethod.Get, AddonUrls.Catalog(Need(), p, c, q.Skip, q.Genre, q.Search)), ct).ConfigureAwait(false);
            Check(resp, body);
            return AioJson.CatalogPage(body);
        }

        public async Task<MetaDetail> GetMetaAsync(OpenedProfile p, string type, string id, CancellationToken ct)
        {
            var (resp, body) = await SendAsync(new HttpRequestMessage(HttpMethod.Get, AddonUrls.Meta(Need(), p, type, id)), ct).ConfigureAwait(false);
            Check(resp, body);
            return AioJson.Meta(body);
        }

        public async Task<IReadOnlyList<StreamItem>> GetStreamsAsync(OpenedProfile p, string type, string videoId, CancellationToken ct)
        {
            var (resp, body) = await SendAsync(new HttpRequestMessage(HttpMethod.Get, AddonUrls.Stream(Need(), p, type, videoId)), ct).ConfigureAwait(false);
            Check(resp, body);
            return AioJson.Streams(body);
        }

        public async Task<IReadOnlyList<SubtitleItem>> GetSubtitlesAsync(OpenedProfile p, string type, string videoId, StreamItem s, CancellationToken ct)
        {
            var (resp, body) = await SendAsync(new HttpRequestMessage(HttpMethod.Get, AddonUrls.Subtitles(Need(), p, type, videoId, s)), ct).ConfigureAwait(false);
            Check(resp, body);
            return AioJson.Subtitles(body);
        }

        public async Task<string> GetEncryptedPasswordAsync(Uri server, string uuid, string password, CancellationToken ct)
        {
            var req = new HttpRequestMessage(HttpMethod.Get, AddonUrls.Base(server) + "/api/v1/user");
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic",
                Convert.ToBase64String(Encoding.UTF8.GetBytes(uuid + ":" + password)));
            var (resp, body) = await SendAsync(req, ct).ConfigureAwait(false);
            return AioJson.EncryptedPassword(Data(resp, body));
        }

        Uri Need() => _server ?? throw new AioException(AioErrorKind.Unreachable, "No server is set. Sign in first.");

        static StringContent Json(string s) => new StringContent(s, Encoding.UTF8, "application/json");

        async Task<JToken> ApiAsync(HttpMethod m, string path, string json, CancellationToken ct)
        {
            var req = new HttpRequestMessage(m, AddonUrls.Base(Need()) + path);
            if (SessionCookie != null) req.Headers.TryAddWithoutValidation("Cookie", SessionCookie);
            if (json != null) req.Content = Json(json);
            var (resp, body) = await SendAsync(req, ct).ConfigureAwait(false);
            return Data(resp, body);
        }

        async Task<(HttpResponseMessage, string)> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            try
            {
                var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
                var body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                return (resp, body);
            }
            catch (HttpRequestException e) { throw new AioException(AioErrorKind.Unreachable, "Could not reach the server. Check the address and your network.", e); }
            catch (OperationCanceledException e) when (!ct.IsCancellationRequested)
            { throw new AioException(AioErrorKind.Unreachable, "The server took too long to answer.", e); }
        }

        // Maps HTTP errors to AioException; for envelope calls the code in the body refines the kind.
        static void Check(HttpResponseMessage resp, string body)
        {
            // Without a valid session cookie the server redirects API calls to its login page (HTTP follows it and
            // gets HTML): say that, instead of a confusing "not JSON".
            var final = resp.RequestMessage?.RequestUri;
            if (final != null && final.AbsolutePath.StartsWith("/login", StringComparison.OrdinalIgnoreCase))
                throw new AioException(AioErrorKind.WrongPassword, "The server did not accept the sign-in session. Sign in again.");
            if (resp.IsSuccessStatusCode) return;
            string code = null;
            try { code = AioJson.ParseEnvelope(body).Error?.Code; } catch (AioException) { }
            var s = (int)resp.StatusCode;
            if (s == 429) throw new AioException(AioErrorKind.RateLimited, "Too many attempts. Wait a little and try again.");
            if (s == 401 || code == "USER_INVALID_DETAILS")
                throw new AioException(AioErrorKind.WrongPassword, "Wrong profile name or password.");
            if (s == 404) throw new AioException(AioErrorKind.NotFound, "That item was not found on the server.");
            if (s == 409) throw new AioException(AioErrorKind.Duplicate, "A profile with that name already exists.");
            if (s >= 500) throw new AioException(AioErrorKind.Server, "The server had a problem. Try again later.");
            throw new AioException(AioErrorKind.BadResponse, "The server refused the request (HTTP " + s + ").");
        }

        static JToken Data(HttpResponseMessage resp, string body)
        {
            Check(resp, body);
            var env = AioJson.ParseEnvelope(body);
            if (!env.Success || env.Data == null)
                throw new AioException(AioErrorKind.Server, "The server reported a problem.");
            return env.Data;
        }
    }
}
