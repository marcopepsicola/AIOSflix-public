using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AIOSflix.Core.Data;
using Newtonsoft.Json.Linq;

namespace AIOSflix.Core.Playback
{
    /// <summary>
    /// Watch state on the server through AIOStreams' Jellyfin API ({server}/jellyfin/{uuid}/{encryptedPassword}/...; auth is the path).
    /// Playstate POSTs answer 204. 404 on any call = the Jellyfin API is off: from then on everything goes to the local fallback
    /// (IsServer false, FellBackToLocal raised once). 401 = AioException WrongPassword kept in LastError (reads give an empty list,
    /// writes are dropped). A playback whose item id cannot be found or packed is written to the fallback only.
    /// The log callback never receives credentials (only method, route name and status).
    /// </summary>
    public sealed class AioWatchState : IWatchState
    {
        readonly HttpClient _http;
        readonly Uri _server;
        readonly OpenedProfile _op;
        readonly LocalWatchState _local;
        readonly Dictionary<string, string> _items = new Dictionary<string, string>();
        readonly Dictionary<string, string> _sessions = new Dictionary<string, string>();
        volatile bool _onServer = true;

        public AioWatchState(HttpMessageHandler handler, Uri server, OpenedProfile profile, LocalWatchState fallback)
        {
            _http = new HttpClient(handler, false);
            _server = server; _op = profile; _local = fallback;
        }

        public bool IsServer => _onServer;
        public event Action FellBackToLocal;
        public Action<string> Log { get; set; }
        /// <summary>Last server error (401 WrongPassword, unreachable...), null after a good call.</summary>
        public AioException LastError { get; private set; }

        static string Key(PlayRef r) => r.MetaId + "\n" + r.VideoId;

        string ItemIdOf(PlayRef r)
        {
            if (!string.IsNullOrEmpty(r.ItemId)) return r.ItemId;
            lock (_items)
            {
                if (_items.TryGetValue(Key(r), out var id)) return id;
            }
            return JellyfinIds.Pack(r.Type, r.MetaId, r.VideoId);
        }

        // ---- writes ----

        public Task StartAsync(PlayRef r, int positionMs, int durationMs, CancellationToken ct)
        {
            lock (_sessions) _sessions[Key(r)] = Guid.NewGuid().ToString("N");
            return Write("Playing", "Sessions/Playing", r, positionMs, durationMs, null, ct,
                () => _local.StartAsync(r, positionMs, durationMs, ct));
        }

        public Task ProgressAsync(PlayRef r, int positionMs, int durationMs, bool paused, CancellationToken ct) =>
            Write("Progress", "Sessions/Playing/Progress", r, positionMs, durationMs, paused, ct,
                () => _local.ProgressAsync(r, positionMs, durationMs, paused, ct));

        public async Task StopAsync(PlayRef r, int positionMs, int durationMs, CancellationToken ct)
        {
            await Write("Stopped", "Sessions/Playing/Stopped", r, positionMs, durationMs, null, ct,
                () => _local.StopAsync(r, positionMs, durationMs, ct)).ConfigureAwait(false);
            lock (_sessions) _sessions.Remove(Key(r));
        }

        async Task Write(string what, string route, PlayRef r, int positionMs, int durationMs, bool? paused, CancellationToken ct, Func<Task> local)
        {
            string id = _onServer ? ItemIdOf(r) : null;
            if (id == null) { await local().ConfigureAwait(false); return; }
            string session;
            lock (_sessions)
            {
                if (!_sessions.TryGetValue(Key(r), out session)) _sessions[Key(r)] = session = Guid.NewGuid().ToString("N");
            }
            var body = new JObject
            {
                ["ItemId"] = id,
                ["PlaySessionId"] = session,
                ["MediaSourceId"] = id,
                ["PositionTicks"] = JellyfinIds.ToTicks(positionMs),
                ["RunTimeTicks"] = JellyfinIds.ToTicks(durationMs),
            };
            if (paused != null) body["IsPaused"] = paused.Value;
            try
            {
                var req = new HttpRequestMessage(HttpMethod.Post, AddonUrls.Jellyfin(_server, _op) + "/" + route)
                { Content = new StringContent(body.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json") };
                var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
                int s = (int)resp.StatusCode;
                if (s == 404) { FallBack(); await local().ConfigureAwait(false); return; }
                if (s == 401) { Fail(new AioException(AioErrorKind.WrongPassword, "Wrong profile name or password."), what); return; }
                if (s >= 400) { Fail(new AioException(AioErrorKind.Server, "The server had a problem."), what); return; }
                LastError = null;
                lock (_items) _items[Key(r)] = id;
            }
            catch (HttpRequestException e) { Fail(new AioException(AioErrorKind.Unreachable, "Could not reach the server.", e), what); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { Fail(new AioException(AioErrorKind.Unreachable, "The server took too long to answer."), what); }
        }

        // ---- reads ----

        public Task<IReadOnlyList<ResumeItem>> ResumeAsync(OpenedProfile p, int limit, CancellationToken ct) =>
            Read("Resume", "UserItems/Resume?Limit=" + limit + "&MediaTypes=Video", p, limit, ct, () => _local.ResumeAsync(p, limit, ct));

        public Task<IReadOnlyList<ResumeItem>> NextUpAsync(OpenedProfile p, int limit, CancellationToken ct) =>
            Read("NextUp", "Shows/NextUp?Limit=" + limit, p, limit, ct, () => _local.NextUpAsync(p, limit, ct));

        async Task<IReadOnlyList<ResumeItem>> Read(string what, string route, OpenedProfile p, int limit, CancellationToken ct, Func<Task<IReadOnlyList<ResumeItem>>> local)
        {
            if (!_onServer) return await local().ConfigureAwait(false);
            try
            {
                string root = AddonUrls.Jellyfin(_server, p);
                var resp = await _http.SendAsync(new HttpRequestMessage(HttpMethod.Get, root + "/" + route), ct).ConfigureAwait(false);
                int s = (int)resp.StatusCode;
                if (s == 404) { FallBack(); return await local().ConfigureAwait(false); }
                if (s == 401) { Fail(new AioException(AioErrorKind.WrongPassword, "Wrong profile name or password."), what); return new ResumeItem[0]; }
                if (s >= 400) { Fail(new AioException(AioErrorKind.Server, "The server had a problem."), what); return new ResumeItem[0]; }
                string text = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                var list = Parse(text);
                LastError = null;
                return list;
            }
            catch (HttpRequestException e) { Fail(new AioException(AioErrorKind.Unreachable, "Could not reach the server.", e), what); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { Fail(new AioException(AioErrorKind.Unreachable, "The server took too long to answer."), what); }
            catch (Newtonsoft.Json.JsonException e) { Fail(new AioException(AioErrorKind.BadResponse, "The server sent something unexpected.", e), what); }
            return new ResumeItem[0];
        }

        IReadOnlyList<ResumeItem> Parse(string text)
        {
            var t = JToken.Parse(text);
            var items = t is JArray ? t : t["Items"];
            var list = new List<ResumeItem>();
            if (items == null) return list;
            foreach (var it in items)
            {
                var m = JellyfinIds.FromItem(it);
                if (m == null) continue;
                list.Add(m.Value.Item);
                lock (_items) _items[m.Value.Item.MetaId + "\n" + m.Value.Item.VideoId] = m.Value.ItemId;
            }
            return list;
        }

        void FallBack()
        {
            if (!_onServer) return;
            _onServer = false;
            Log?.Invoke("jellyfin: 404, progress stays on this TV");
            FellBackToLocal?.Invoke();
        }

        void Fail(AioException e, string what)
        {
            LastError = e;
            Log?.Invoke("jellyfin " + what + ": " + e.Kind);
        }
    }
}
