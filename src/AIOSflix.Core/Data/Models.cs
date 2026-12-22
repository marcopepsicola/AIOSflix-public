using System;
using System.Collections.Generic;

// netstandard2.0 has no IsExternalInit; records with init need it.
namespace System.Runtime.CompilerServices { internal static class IsExternalInit { } }

namespace AIOSflix.Core.Data
{
    public enum AioErrorKind { WrongPassword, Unreachable, RateLimited, NotFound, Duplicate, Server, BadResponse }

    /// <summary>Failure with a plain-English message safe to show the user (never contains a password).</summary>
    public sealed class AioException : Exception
    {
        public AioErrorKind Kind { get; }
        public string UserMessage { get; }
        public AioException(AioErrorKind kind, string userMessage, Exception inner = null) : base(userMessage, inner)
        {
            Kind = kind;
            UserMessage = userMessage;
        }
    }

    public sealed record ErrorInfo(string Code, string Message);

    public sealed record Envelope<T>(bool Success, string Detail, T Data, ErrorInfo Error);

    public sealed record SessionInfo(string Uuid, bool Remembered, DateTimeOffset? ExpiresAt);

    public sealed record ConfigProfile(string Id, string Uuid, string Label, string Alias, bool NeedsRelink,
        long? LastOpenedAt, long? CreatedAt, long? UpdatedAt);

    public sealed record ProfilesPage(IReadOnlyList<ConfigProfile> Profiles, int Limit);

    /// <summary>Opened profile: only the uuid and the ENCRYPTED password (usable in addon URLs). The plaintext is never kept.</summary>
    public sealed record OpenedProfile(string Uuid, string EncryptedPassword);

    public sealed record CatalogExtra(string Name, bool IsRequired, IReadOnlyList<string> Options);

    /// <summary>OnlyOnDiscover: the manifest's "onlyOnDiscover" flag; such a catalog stays off the Home page.</summary>
    public sealed record CatalogDef(string Type, string Id, string Name, IReadOnlyList<CatalogExtra> Extra, bool OnlyOnDiscover = false);

    /// <summary>Catalog extras: Skip (offset), Genre, Search.</summary>
    public sealed record CatalogQuery(int Skip = 0, string Genre = null, string Search = null);

    /// <summary>One catalog response; HasMore = a full page (100) came back. Cache ints come from cacheMaxAge/staleRevalidate/staleError, null when absent.</summary>
    public sealed record CatalogPage(IReadOnlyList<MetaPreview> Metas, bool HasMore, int? CacheMaxAge, int? StaleRevalidate, int? StaleError)
    {
        public const int PageSize = 100;
    }

    public sealed record Manifest(string Id, string Name, string Description, string Version, IReadOnlyList<CatalogDef> Catalogs);

    /// <summary>Badges/Quote/Rank are optional demo-data fields (HomeBadges); a real addon leaves them empty.</summary>
    public sealed record MetaPreview(string Id, string Type, string Name, string Poster, string PosterShape,
        string Background, string Logo, IReadOnlyList<string> Genres, string ImdbRating, string ReleaseInfo,
        string Runtime, string Description, IReadOnlyList<string> Badges = null, string Quote = null, int Rank = 0,
        IReadOnlyList<string> Cast = null);

    public sealed record Video(string Id, int? Season, int? Episode, string Title, string Released, string Thumbnail, string Overview, int? RuntimeMin = null);

    public sealed record MetaDetail(MetaPreview Preview, IReadOnlyList<Video> Videos);

    /// <summary>One stream row. Url/InfoHash/YtId/ExternalUrl say how to play it; DataType "error"/"statistic" marks AIOStreams info rows.</summary>
    public sealed record StreamItem(string Name, string Description, string Url, string InfoHash, int? FileIdx, string YtId,
        string ExternalUrl, bool NotWebReady, string BingeGroup, IReadOnlyDictionary<string, string> RequestHeaders,
        long? VideoSize, string VideoHash, string Filename, string DataType, string ErrorTitle);

    public sealed record SubtitleItem(string Id, string Url, string Lang)
    {
        /// <summary>AIOStreams reports a subtitle failure as an entry whose id starts with "error.".</summary>
        public bool IsError => Id != null && Id.StartsWith("error.", System.StringComparison.Ordinal);
    }
}
