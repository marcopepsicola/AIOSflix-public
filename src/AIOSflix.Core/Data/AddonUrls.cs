using System;

namespace AIOSflix.Core.Data
{
    /// <summary>Stremio addon URLs. Every path segment is escaped with Uri.EscapeDataString.</summary>
    public static class AddonUrls
    {
        public static string Base(Uri server) => server.ToString().TrimEnd('/');

        internal static string Root(Uri server, OpenedProfile p) =>
            Base(server) + "/stremio/" + Uri.EscapeDataString(p.Uuid) + "/" + Uri.EscapeDataString(p.EncryptedPassword);

        /// <summary>AIOStreams' Jellyfin API root; the credentials ride in the path (R1.2-009).</summary>
        public static string Jellyfin(Uri server, OpenedProfile p) =>
            Base(server) + "/jellyfin/" + Uri.EscapeDataString(p.Uuid) + "/" + Uri.EscapeDataString(p.EncryptedPassword);

        public static string Manifest(Uri server, OpenedProfile p) => Root(server, p) + "/manifest.json";

        public static string Catalog(Uri server, OpenedProfile p, CatalogDef c, int skip = 0) =>
            Catalog(server, p, c, skip, null, null);

        /// <summary>Extras go in one "/skip=N&amp;genre=G&amp;search=S" segment (fixed order, values escaped), omitted when none.</summary>
        public static string Catalog(Uri server, OpenedProfile p, CatalogDef c, int skip, string genre, string search)
        {
            var path = Root(server, p) + "/catalog/" + Uri.EscapeDataString(c.Type) + "/" + Uri.EscapeDataString(c.Id);
            var ex = new System.Collections.Generic.List<string>();
            if (skip > 0) ex.Add("skip=" + skip);
            if (!string.IsNullOrEmpty(genre)) ex.Add("genre=" + Uri.EscapeDataString(genre));
            if (!string.IsNullOrEmpty(search)) ex.Add("search=" + Uri.EscapeDataString(search));
            if (ex.Count > 0) path += "/" + string.Join("&", ex);
            return path + ".json";
        }

        public static string Meta(Uri server, OpenedProfile p, string type, string id) =>
            Root(server, p) + "/meta/" + Uri.EscapeDataString(type) + "/" + Uri.EscapeDataString(id) + ".json";

        public static string Stream(Uri server, OpenedProfile p, string type, string id) =>
            Root(server, p) + "/stream/" + Uri.EscapeDataString(type) + "/" + Uri.EscapeDataString(id) + ".json";

        /// <summary>Extras (videoHash, videoSize, filename) of the chosen stream go in a "/k=v&amp;k=v" segment, omitted when none.</summary>
        public static string Subtitles(Uri server, OpenedProfile p, string type, string id, StreamItem s)
        {
            var path = Root(server, p) + "/subtitles/" + Uri.EscapeDataString(type) + "/" + Uri.EscapeDataString(id);
            var ex = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrEmpty(s?.VideoHash)) ex.Add("videoHash=" + Uri.EscapeDataString(s.VideoHash));
            if (s?.VideoSize != null) ex.Add("videoSize=" + s.VideoSize.Value);
            if (!string.IsNullOrEmpty(s?.Filename)) ex.Add("filename=" + Uri.EscapeDataString(s.Filename));
            if (ex.Count > 0) path += "/" + string.Join("&", ex);
            return path + ".json";
        }
    }
}
