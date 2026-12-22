using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AIOSflix.Core.Data
{
    /// <summary>Offline data from a folder: profiles.json, catalogs.json, metas/&lt;catalogId&gt;.json.</summary>
    public sealed class DemoDataSource : IDataSource
    {
        readonly string _folder;
        public DemoDataSource(string folder) { _folder = folder; }

        string Read(params string[] parts)
        {
            var path = _folder;
            foreach (var p in parts) path = Path.Combine(path, p);
            if (!File.Exists(path)) throw new AioException(AioErrorKind.NotFound, "Demo data is missing: " + Path.GetFileName(path));
            return File.ReadAllText(path);
        }

        public Task<IReadOnlyList<ConfigProfile>> GetProfilesAsync(CancellationToken ct) =>
            Task.FromResult(AioJson.ProfilesFromFile(Read("profiles.json")).Profiles);

        public Task<OpenedProfile> OpenAsync(ConfigProfile profile, CancellationToken ct) =>
            Task.FromResult(new OpenedProfile(profile.Uuid, "demo"));

        public Task<IReadOnlyList<CatalogDef>> GetCatalogsAsync(OpenedProfile p, CancellationToken ct) =>
            Task.FromResult(AioJson.CatalogsFromFile(Read("catalogs.json")));

        public async Task<IReadOnlyList<MetaPreview>> GetMetasAsync(OpenedProfile p, CatalogDef c, int skip, CancellationToken ct) =>
            (await GetPageAsync(p, c, new CatalogQuery(skip), ct).ConfigureAwait(false)).Metas;

        public Task<CatalogPage> GetPageAsync(OpenedProfile p, CatalogDef c, CatalogQuery q, CancellationToken ct)
        {
            var json = Read("metas", Uri.EscapeDataString(c.Id) + ".json");
            IEnumerable<MetaPreview> all = WithExtras(AioJson.Metas(json), json);
            var skip = q?.Skip ?? 0;
            if (skip > 0) all = all.Skip(skip);
            var page = all.Take(CatalogPage.PageSize).ToList();
            return Task.FromResult(new CatalogPage(page, page.Count >= CatalogPage.PageSize, null, null, null));
        }

        /// <summary>Finds the meta by id in metas/*.json; series carry videos there.</summary>
        public Task<MetaDetail> GetMetaAsync(OpenedProfile p, string type, string id, CancellationToken ct)
        {
            var dir = Path.Combine(_folder, "metas");
            if (Directory.Exists(dir))
                foreach (var f in Directory.GetFiles(dir, "*.json"))
                {
                    var o = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(f));
                    if (o["metas"] is Newtonsoft.Json.Linq.JArray a)
                        foreach (var m in a)
                            if (AioJson.Str(m["id"]) == id)
                            {
                                var det = AioJson.Meta(new Newtonsoft.Json.Linq.JObject { ["meta"] = m }.ToString());
                                return Task.FromResult(det with { Preview = Extras(det.Preview, m) });
                            }
                }
            throw new AioException(AioErrorKind.NotFound, "That item was not found in the demo data.");
        }

        /// <summary>Demo-only fields (badges, quote, rank) of one meta JSON object.</summary>
        static MetaPreview Extras(MetaPreview p, Newtonsoft.Json.Linq.JToken m)
        {
            var badges = m["badges"] as Newtonsoft.Json.Linq.JArray;
            return p with
            {
                Badges = badges?.Select(b => AioJson.Str(b)).Where(b => !string.IsNullOrWhiteSpace(b)).ToList(),
                Quote = AioJson.Str(m["quote"]),
                Rank = (int?)m["rank"] ?? 0,
            };
        }

        static IReadOnlyList<MetaPreview> WithExtras(IReadOnlyList<MetaPreview> metas, string json)
        {
            var arr = Newtonsoft.Json.Linq.JObject.Parse(json)["metas"] as Newtonsoft.Json.Linq.JArray;
            if (arr == null) return metas;
            var byId = new Dictionary<string, Newtonsoft.Json.Linq.JToken>();
            foreach (var m in arr) { var id = AioJson.Str(m["id"]); if (id != null) byId[id] = m; }
            return metas.Select(p => byId.TryGetValue(p.Id, out var m) ? Extras(p, m) : p).ToList();
        }

        /// <summary>Every video gets the same demo streams (streams.json).</summary>
        public Task<IReadOnlyList<StreamItem>> GetStreamsAsync(OpenedProfile p, string type, string videoId, CancellationToken ct) =>
            Task.FromResult(AioJson.Streams(Read("streams.json")));

        /// <summary>One bundled subtitle; its url is a local file path.</summary>
        public Task<IReadOnlyList<SubtitleItem>> GetSubtitlesAsync(OpenedProfile p, string type, string videoId, StreamItem s, CancellationToken ct)
        {
            var path = Path.Combine(_folder, "subs", "demo.srt");
            IReadOnlyList<SubtitleItem> l = File.Exists(path)
                ? new List<SubtitleItem> { new SubtitleItem("demo.srt", path, "eng") }
                : new List<SubtitleItem>();
            return Task.FromResult(l);
        }
    }
}
