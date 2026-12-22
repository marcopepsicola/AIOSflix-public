using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AIOSflix.Core.Data;
using AIOSflix.Core.Playback;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AIOSflix.Core.Title
{
    public enum TitleRating { None, NotForMe, Like, Love }

    /// <summary>Local ratings: one JSON file per profile uuid in a directory (metaId -> rating). None removes the entry.</summary>
    public sealed class RatingStore
    {
        readonly string _dir;

        public RatingStore(string dataDir) { _dir = dataDir; }

        string PathFor(string profileUuid) =>
            Path.Combine(_dir, "ratings-" + string.Concat(profileUuid.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)) + ".json");

        Dictionary<string, TitleRating> Load(string profileUuid)
        {
            var p = PathFor(profileUuid);
            if (!File.Exists(p)) return new Dictionary<string, TitleRating>();
            try { return JsonConvert.DeserializeObject<Dictionary<string, TitleRating>>(File.ReadAllText(p)) ?? new Dictionary<string, TitleRating>(); }
            catch (JsonException) { return new Dictionary<string, TitleRating>(); }
        }

        public TitleRating Get(string profileUuid, string metaId) =>
            Load(profileUuid).TryGetValue(metaId, out var r) ? r : TitleRating.None;

        public void Set(string profileUuid, string metaId, TitleRating rating)
        {
            var d = Load(profileUuid);
            if (rating == TitleRating.None) d.Remove(metaId); else d[metaId] = rating;
            Directory.CreateDirectory(_dir);
            var p = PathFor(profileUuid);
            var tmp = p + ".tmp";
            File.WriteAllText(tmp, JsonConvert.SerializeObject(d, Formatting.Indented));
            if (File.Exists(p)) File.Delete(p);
            File.Move(tmp, p);
        }
    }

    /// <summary>Best-effort mirror of a rating to AIOStreams' Jellyfin UserData (Likes/Rating only, never IsFavorite). Never throws.</summary>
    public sealed class RatingMirror
    {
        readonly HttpClient _http;
        readonly Uri _server;
        readonly OpenedProfile _op;

        public RatingMirror(HttpMessageHandler handler, Uri server, OpenedProfile profile)
        {
            _http = new HttpClient(handler, false);
            _server = server; _op = profile;
        }

        public async Task<bool> SendAsync(string type, string metaId, TitleRating rating, CancellationToken ct = default)
        {
            try
            {
                string id = JellyfinIds.Pack(type, metaId, metaId);
                if (id == null) return false;
                var body = new JObject();
                switch (rating)
                {
                    case TitleRating.NotForMe: body["Likes"] = false; body["Rating"] = 2; break;
                    case TitleRating.Like: body["Likes"] = true; body["Rating"] = 6; break;
                    case TitleRating.Love: body["Likes"] = true; body["Rating"] = 10; break;
                    default: body["Likes"] = JValue.CreateNull(); body["Rating"] = JValue.CreateNull(); break;
                }
                var req = new HttpRequestMessage(HttpMethod.Post, AddonUrls.Jellyfin(_server, _op) + "/UserItems/" + Uri.EscapeDataString(id) + "/UserData")
                { Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json") };
                var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
                return (int)resp.StatusCode >= 200 && (int)resp.StatusCode < 300;
            }
            catch (Exception) { return false; }
        }
    }

    /// <summary>Set saves locally first, then mirrors best effort.</summary>
    public sealed class TitleRatings
    {
        readonly RatingStore _store;
        readonly RatingMirror _mirror;
        readonly string _profileUuid;

        public TitleRatings(RatingStore store, RatingMirror mirror, string profileUuid)
        {
            _store = store; _mirror = mirror; _profileUuid = profileUuid;
        }

        public TitleRating Get(string metaId) => _store.Get(_profileUuid, metaId);

        /// <summary>Returns whether the server mirror accepted it; the local value is kept either way.</summary>
        public async Task<bool> SetAsync(string type, string metaId, TitleRating rating, CancellationToken ct = default)
        {
            _store.Set(_profileUuid, metaId, rating);
            return _mirror != null && await _mirror.SendAsync(type, metaId, rating, ct).ConfigureAwait(false);
        }
    }
}
