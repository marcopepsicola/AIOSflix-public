using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AIOSflix.Core.Data
{
    public interface IAioClient
    {
        Uri Server { get; }
        /// <summary>GET an addon url; the body of a successful answer (errors map to AioException like the other calls).</summary>
        Task<string> GetBodyAsync(string url, CancellationToken ct);
        Task<SessionInfo> SignInAsync(Uri server, string user, string password, CancellationToken ct);
        Task<ProfilesPage> GetProfilesAsync(CancellationToken ct);
        Task<OpenedProfile> OpenProfileAsync(string id, CancellationToken ct);
        Task<ConfigProfile> AddProfileAsync(string uuid, string password, string label, string alias, CancellationToken ct);
        Task<Manifest> GetManifestAsync(OpenedProfile p, CancellationToken ct);
        Task<IReadOnlyList<MetaPreview>> GetCatalogAsync(OpenedProfile p, CatalogDef c, int skip, CancellationToken ct);
        Task<CatalogPage> GetCatalogPageAsync(OpenedProfile p, CatalogDef c, CatalogQuery q, CancellationToken ct);
        Task<MetaDetail> GetMetaAsync(OpenedProfile p, string type, string id, CancellationToken ct);
        Task<IReadOnlyList<StreamItem>> GetStreamsAsync(OpenedProfile p, string type, string videoId, CancellationToken ct);
        Task<IReadOnlyList<SubtitleItem>> GetSubtitlesAsync(OpenedProfile p, string type, string videoId, StreamItem s, CancellationToken ct);
        /// <summary>GET /api/v1/user with Basic uuid:password; the encrypted password, or null when the server does not give one.</summary>
        Task<string> GetEncryptedPasswordAsync(Uri server, string uuid, string password, CancellationToken ct);
    }
}
