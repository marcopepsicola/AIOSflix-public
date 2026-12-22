using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AIOSflix.Core.Data
{
    /// <summary>
    /// Live data with the manifest, catalog pages and metas served through RequestCache; everything else passes through.
    /// Searches are not cached (one-off queries would only fill the disk).
    /// </summary>
    public sealed class CachedDataSource : IDataSource
    {
        // Defaults when a response has no cacheMaxAge. Manifest: the catalog list changes only when the user edits the
        // profile on the server. Catalog: rows should follow new releases within the evening. Meta: posters and
        // episode lists rarely change, and the Continue Watching row asks for many.
        public const int ManifestMaxAge = 6 * 3600;
        public const int CatalogMaxAge = 30 * 60;
        public const int MetaMaxAge = 24 * 3600;

        readonly IAioClient _client;
        readonly LiveDataSource _live;
        readonly RequestCache _cache;

        public CachedDataSource(IAioClient client, RequestCache cache)
        {
            _client = client;
            _live = new LiveDataSource(client);
            _cache = cache;
        }

        public bool IsOffline => _cache.IsOffline;

        public bool CatalogServedFromCache => _cache.CatalogServedFromCache;

        public Task<IReadOnlyList<ConfigProfile>> GetProfilesAsync(CancellationToken ct) => _live.GetProfilesAsync(ct);

        public Task<OpenedProfile> OpenAsync(ConfigProfile profile, CancellationToken ct) => _live.OpenAsync(profile, ct);

        public async Task<IReadOnlyList<CatalogDef>> GetCatalogsAsync(OpenedProfile p, CancellationToken ct)
        {
            var url = AddonUrls.Manifest(Server(), p);
            return (await Get(p, "manifest", url, ManifestMaxAge, AioJson.Manifest, ct).ConfigureAwait(false)).Catalogs;
        }

        public async Task<IReadOnlyList<MetaPreview>> GetMetasAsync(OpenedProfile p, CatalogDef c, int skip, CancellationToken ct) =>
            (await GetPageAsync(p, c, new CatalogQuery(skip), ct).ConfigureAwait(false)).Metas;

        public Task<CatalogPage> GetPageAsync(OpenedProfile p, CatalogDef c, CatalogQuery q, CancellationToken ct)
        {
            q = q ?? new CatalogQuery();
            if (!string.IsNullOrEmpty(q.Search)) return _live.GetPageAsync(p, c, q, ct);
            var url = AddonUrls.Catalog(Server(), p, c, q.Skip, q.Genre, null);
            return Get(p, "catalog", url, CatalogMaxAge, AioJson.CatalogPage, ct);
        }

        public Task<MetaDetail> GetMetaAsync(OpenedProfile p, string type, string id, CancellationToken ct) =>
            Get(p, "meta", AddonUrls.Meta(Server(), p, type, id), MetaMaxAge, AioJson.Meta, ct);

        public Task<IReadOnlyList<StreamItem>> GetStreamsAsync(OpenedProfile p, string type, string videoId, CancellationToken ct) =>
            _live.GetStreamsAsync(p, type, videoId, ct);

        public Task<IReadOnlyList<SubtitleItem>> GetSubtitlesAsync(OpenedProfile p, string type, string videoId, StreamItem s, CancellationToken ct) =>
            _live.GetSubtitlesAsync(p, type, videoId, s, ct);

        Uri Server() => _client.Server ?? throw new AioException(AioErrorKind.Unreachable, "No server is set. Sign in first.");

        // The key path is the url below ".../stremio/<uuid>/<encrypted password>", so no credential reaches a key or a file.
        Task<T> Get<T>(OpenedProfile p, string kind, string url, int maxAge, Func<string, T> parse, CancellationToken ct)
        {
            var path = url.Substring(AddonUrls.Root(Server(), p).Length);
            return _cache.GetAsync(p.Uuid, kind, path, maxAge, c => _client.GetBodyAsync(url, c), parse, ct);
        }
    }
}
