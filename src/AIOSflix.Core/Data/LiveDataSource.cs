using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AIOSflix.Core.Data
{
    public sealed class LiveDataSource : IDataSource
    {
        readonly IAioClient _client;
        public LiveDataSource(IAioClient client) { _client = client; }

        public async Task<IReadOnlyList<ConfigProfile>> GetProfilesAsync(CancellationToken ct) =>
            (await _client.GetProfilesAsync(ct).ConfigureAwait(false)).Profiles;

        public Task<OpenedProfile> OpenAsync(ConfigProfile profile, CancellationToken ct) =>
            _client.OpenProfileAsync(profile.Id, ct);

        public async Task<IReadOnlyList<CatalogDef>> GetCatalogsAsync(OpenedProfile p, CancellationToken ct) =>
            (await _client.GetManifestAsync(p, ct).ConfigureAwait(false)).Catalogs;

        public Task<IReadOnlyList<MetaPreview>> GetMetasAsync(OpenedProfile p, CatalogDef c, int skip, CancellationToken ct) =>
            _client.GetCatalogAsync(p, c, skip, ct);

        public Task<CatalogPage> GetPageAsync(OpenedProfile p, CatalogDef c, CatalogQuery q, CancellationToken ct) =>
            _client.GetCatalogPageAsync(p, c, q, ct);

        public Task<MetaDetail> GetMetaAsync(OpenedProfile p, string type, string id, CancellationToken ct) =>
            _client.GetMetaAsync(p, type, id, ct);

        public Task<IReadOnlyList<StreamItem>> GetStreamsAsync(OpenedProfile p, string type, string videoId, CancellationToken ct) =>
            _client.GetStreamsAsync(p, type, videoId, ct);

        public Task<IReadOnlyList<SubtitleItem>> GetSubtitlesAsync(OpenedProfile p, string type, string videoId, StreamItem s, CancellationToken ct) =>
            _client.GetSubtitlesAsync(p, type, videoId, s, ct);
    }
}
