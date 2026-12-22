using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AIOSflix.Core.Data
{
    /// <summary>Tolerant parsing: unknown fields ignored; only id/type/name required on metas.</summary>
    internal static class AioJson
    {
        static AioException Bad(string what, Exception inner = null) =>
            new AioException(AioErrorKind.BadResponse, "The server sent an answer the app could not understand (" + what + ").", inner);

        public static JToken Parse(string text)
        {
            try
            {
                using (var sr = new StringReader(text ?? ""))
                using (var r = new JsonTextReader(sr) { DateParseHandling = DateParseHandling.None })
                    return JToken.Load(r);
            }
            catch (JsonException e) { throw Bad("not JSON", e); }
        }

        public static string Str(JToken t)
        {
            var v = t as JValue;
            if (v == null || v.Type == JTokenType.Null) return null;
            return v.ToString(CultureInfo.InvariantCulture);
        }

        static bool Bool(JToken t) => (t as JValue)?.Type == JTokenType.Boolean && (bool)t;

        static long? Long(JToken t)
        {
            var v = t as JValue;
            if (v == null) return null;
            if (v.Type == JTokenType.Integer || v.Type == JTokenType.Float) return Convert.ToInt64(v.Value, CultureInfo.InvariantCulture);
            return null;
        }

        static IReadOnlyList<string> Strings(JToken t)
        {
            var l = new List<string>();
            if (t is JArray a) foreach (var x in a) { var s = Str(x); if (s != null) l.Add(s); }
            return l;
        }

        public static Envelope<JToken> ParseEnvelope(string text)
        {
            var o = Parse(text) as JObject ?? throw Bad("not an object");
            var err = o["error"] as JObject;
            return new Envelope<JToken>(Bool(o["success"]), Str(o["detail"]), o["data"],
                err == null ? null : new ErrorInfo(Str(err["code"]), Str(err["message"])));
        }

        public static SessionInfo Session(JToken d)
        {
            var uuid = Str(d?["uuid"]) ?? throw Bad("no uuid");
            return new SessionInfo(uuid, Bool(d["remembered"]), Expiry(d["expiresAt"]));
        }

        // expiresAt type is unverified: number (ms or s since epoch) or ISO string.
        static DateTimeOffset? Expiry(JToken t)
        {
            var v = t as JValue;
            if (v == null || v.Type == JTokenType.Null) return null;
            if (v.Type == JTokenType.Integer || v.Type == JTokenType.Float)
            {
                var n = Convert.ToInt64(v.Value, CultureInfo.InvariantCulture);
                return n > 100000000000L ? DateTimeOffset.FromUnixTimeMilliseconds(n) : DateTimeOffset.FromUnixTimeSeconds(n);
            }
            return DateTimeOffset.TryParse(Str(v), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dt) ? dt : (DateTimeOffset?)null;
        }

        public static ConfigProfile Profile(JToken p)
        {
            var id = Str(p["id"]);
            var uuid = Str(p["uuid"]);
            if (id == null || uuid == null) return null;
            return new ConfigProfile(id, uuid, Str(p["label"]) ?? id, Str(p["alias"]), Bool(p["needsRelink"]),
                Long(p["lastOpenedAt"]), Long(p["createdAt"]), Long(p["updatedAt"]));
        }

        public static ProfilesPage Profiles(JToken d)
        {
            var list = new List<ConfigProfile>();
            if (d?["profiles"] is JArray a)
                foreach (var x in a) { var p = Profile(x); if (p != null) list.Add(p); }
            return new ProfilesPage(list, (int)(Long(d?["limit"]) ?? 0));
        }

        public static ProfilesPage ProfilesFromFile(string text)
        {
            var t = Parse(text);
            return Profiles(t is JArray ? new JObject { ["profiles"] = t } : t);
        }

        public static ConfigProfile ProfileData(JToken d) =>
            Profile(d?["profile"] ?? d) ?? throw Bad("no profile");

        public static OpenedProfile Opened(JToken d) =>
            new OpenedProfile(Str(d?["uuid"]) ?? throw Bad("no uuid"), Str(d["encryptedPassword"]) ?? throw Bad("no encryptedPassword"));

        static CatalogDef Catalog(JToken c)
        {
            var type = Str(c["type"]);
            var id = Str(c["id"]);
            if (type == null || id == null) return null;
            var extras = new List<CatalogExtra>();
            if (c["extra"] is JArray ea)
                foreach (var e in ea)
                {
                    var n = Str(e["name"]);
                    if (n != null) extras.Add(new CatalogExtra(n, Bool(e["isRequired"]), Strings(e["options"])));
                }
            // legacy manifests: extraSupported (names) / extraRequired (names), when "extra" lacks the name
            var required = Strings(c["extraRequired"]) ?? new List<string>();
            foreach (var n in Strings(c["extraSupported"]) ?? new List<string>())
                if (!extras.Any(x => x.Name == n)) extras.Add(new CatalogExtra(n, required.Contains(n), null));
            foreach (var n in required)
                if (!extras.Any(x => x.Name == n)) extras.Add(new CatalogExtra(n, true, null));
            return new CatalogDef(type, id, Str(c["name"]) ?? id, extras, Bool(c["onlyOnDiscover"]));
        }

        public static IReadOnlyList<CatalogDef> Catalogs(JToken t)
        {
            var l = new List<CatalogDef>();
            if (t is JArray a) foreach (var x in a) { var c = Catalog(x); if (c != null) l.Add(c); }
            return l;
        }

        public static Manifest Manifest(string text)
        {
            var o = Parse(text) as JObject ?? throw Bad("not an object");
            return new Manifest(Str(o["id"]), Str(o["name"]), Str(o["description"]), Str(o["version"]), Catalogs(o["catalogs"]));
        }

        public static IReadOnlyList<CatalogDef> CatalogsFromFile(string text) => Catalogs(Parse(text));

        /// <summary>data.encryptedPassword of GET /api/v1/user, or null when absent or empty.</summary>
        public static string EncryptedPassword(JToken d)
        {
            var s = Str(d?["encryptedPassword"]);
            return string.IsNullOrEmpty(s) ? null : s;
        }

        static int? Int(JToken t)
        {
            var v = Long(t);
            return v == null || v < int.MinValue || v > int.MaxValue ? (int?)null : (int)v;
        }

        static MetaPreview Preview(JToken m, string defType = null)
        {
            var id = Str(m["id"]); var type = Str(m["type"]) ?? defType; var name = Str(m["name"]);
            if (id == null || type == null || name == null) return null;
            return new MetaPreview(id, type, name, Str(m["poster"]), Str(m["posterShape"]), Str(m["background"]),
                Str(m["logo"]), Strings(m["genres"]), Str(m["imdbRating"]), Str(m["releaseInfo"]),
                Str(m["runtime"]), Str(m["description"]), Cast: Cast(m));
        }

        /// <summary>`cast` string array, else `links` entries with category "actor" (their names).</summary>
        static IReadOnlyList<string> Cast(JToken m)
        {
            var c = Strings(m["cast"]);
            if (c.Count > 0) return c;
            var l = new List<string>();
            if (m["links"] is JArray a)
                foreach (var x in a)
                    if (Str(x["category"]) == "actor") { var n = Str(x["name"]); if (n != null) l.Add(n); }
            return l;
        }

        /// <summary>Minutes from a number or text such as "45 min" (first integer); null when none.</summary>
        static int? RuntimeMin(JToken t)
        {
            var n = Int(t);
            if (n != null) return n;
            var s = Str(t); if (s == null) return null;
            var mt = System.Text.RegularExpressions.Regex.Match(s, @"\d+");
            return mt.Success && int.TryParse(mt.Value, out var r) ? r : (int?)null;
        }

        /// <summary>Tolerant {meta}: videos without season/episode/title are kept; sorted by season then episode, nulls last (stable).</summary>
        public static MetaDetail Meta(string text)
        {
            var o = Parse(text) as JObject ?? throw Bad("not an object");
            var m = o["meta"] as JObject ?? throw Bad("no meta");
            var preview = Preview(m) ?? throw Bad("meta has no id or name");
            var videos = new List<Video>();
            if (m["videos"] is JArray a)
                foreach (var v in a)
                {
                    var id = Str(v["id"]);
                    if (id == null) continue;
                    videos.Add(new Video(id, Int(v["season"]), Int(v["episode"]), Str(v["title"]) ?? Str(v["name"]),
                        Str(v["released"]), Str(v["thumbnail"]), Str(v["overview"]) ?? Str(v["description"]), RuntimeMin(v["runtime"])));
                }
            var sorted = videos.Select((v, i) => (v, i))
                .OrderBy(x => x.v.Season == null).ThenBy(x => x.v.Season ?? 0)
                .ThenBy(x => x.v.Episode == null).ThenBy(x => x.v.Episode ?? 0)
                .ThenBy(x => x.i).Select(x => x.v).ToList();
            return new MetaDetail(preview, sorted);
        }

        /// <summary>{streams}; unknown fields are ignored, server order is kept.</summary>
        public static IReadOnlyList<StreamItem> Streams(string text)
        {
            var o = Parse(text) as JObject ?? throw Bad("not an object");
            var a = o["streams"] as JArray ?? throw Bad("no streams");
            var l = new List<StreamItem>();
            foreach (var s in a)
            {
                if (!(s is JObject)) continue;
                var bh = s["behaviorHints"];
                var headers = new Dictionary<string, string>();
                if (bh?["proxyHeaders"]?["request"] is JObject rh)
                    foreach (var kv in rh) { var val = Str(kv.Value); if (val != null) headers[kv.Key] = val; }
                var sd = s["streamData"];
                l.Add(new StreamItem(Str(s["name"]), Str(s["description"]) ?? Str(s["title"]), Str(s["url"]), Str(s["infoHash"]),
                    Int(s["fileIdx"]), Str(s["ytId"]), Str(s["externalUrl"]), Bool(bh?["notWebReady"]), Str(bh?["bingeGroup"]),
                    headers, Long(bh?["videoSize"]), Str(bh?["videoHash"]), Str(bh?["filename"]),
                    Str(sd?["type"]), Str(sd?["error"]?["title"])));
            }
            return l;
        }

        /// <summary>{subtitles}; entries without a url are kept only when they are error entries (id "error.*").</summary>
        public static IReadOnlyList<SubtitleItem> Subtitles(string text)
        {
            var o = Parse(text) as JObject ?? throw Bad("not an object");
            var a = o["subtitles"] as JArray ?? throw Bad("no subtitles");
            var l = new List<SubtitleItem>();
            foreach (var s in a)
            {
                var item = new SubtitleItem(Str(s["id"]), Str(s["url"]), Str(s["lang"]));
                if (item.Url != null || item.IsError) l.Add(item);
            }
            return l;
        }

        /// <summary>HTTP 200 with {err}/{error} instead of metas is an error (AioException Server), not an empty catalog.</summary>
        public static CatalogPage CatalogPage(string text)
        {
            var metas = Metas(text);
            var o = (JObject)Parse(text);
            return new CatalogPage(metas, metas.Count >= Data.CatalogPage.PageSize,
                Int(o["cacheMaxAge"]), Int(o["staleRevalidate"]), Int(o["staleError"]));
        }

        public static IReadOnlyList<MetaPreview> Metas(string text)
        {
            var o = Parse(text) as JObject ?? throw Bad("not an object");
            if (!(o["metas"] is JArray a))
            {
                if (o["err"] != null || o["error"] != null)
                    throw new AioException(AioErrorKind.Server, "The server could not load this catalog.");
                throw Bad("no metas");
            }
            var l = new List<MetaPreview>();
            foreach (var m in a)
            {
                var id = Str(m["id"]); var type = Str(m["type"]); var name = Str(m["name"]);
                if (id == null || type == null || name == null) continue;
                l.Add(new MetaPreview(id, type, name, Str(m["poster"]), Str(m["posterShape"]), Str(m["background"]),
                    Str(m["logo"]), Strings(m["genres"]), Str(m["imdbRating"]), Str(m["releaseInfo"]),
                    Str(m["runtime"]), Str(m["description"])));
            }
            return l;
        }
    }
}
