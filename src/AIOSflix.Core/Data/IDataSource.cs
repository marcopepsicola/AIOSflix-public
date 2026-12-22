using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AIOSflix.Core.Data
{
    public interface IDataSource
    {
        Task<IReadOnlyList<ConfigProfile>> GetProfilesAsync(CancellationToken ct);
        Task<OpenedProfile> OpenAsync(ConfigProfile profile, CancellationToken ct);
        Task<IReadOnlyList<CatalogDef>> GetCatalogsAsync(OpenedProfile p, CancellationToken ct);
        Task<IReadOnlyList<MetaPreview>> GetMetasAsync(OpenedProfile p, CatalogDef c, int skip, CancellationToken ct);
        Task<CatalogPage> GetPageAsync(OpenedProfile p, CatalogDef c, CatalogQuery q, CancellationToken ct);
        Task<MetaDetail> GetMetaAsync(OpenedProfile p, string type, string id, CancellationToken ct);
        Task<IReadOnlyList<StreamItem>> GetStreamsAsync(OpenedProfile p, string type, string videoId, CancellationToken ct);
        Task<IReadOnlyList<SubtitleItem>> GetSubtitlesAsync(OpenedProfile p, string type, string videoId, StreamItem s, CancellationToken ct);
    }
}
