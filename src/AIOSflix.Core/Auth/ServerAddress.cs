using System;

namespace AIOSflix.Core.Auth
{
    /// <summary>
    /// Turns what the user typed into the AIOStreams server root. People paste the address of a part of the server
    /// (the Jellyfin address "https://host/jellyfin", the manifest "https://host/stremio/uuid/pw/manifest.json",
    /// the configure page): the app needs only the root, because it adds /api/v1 and /jellyfin itself.
    /// </summary>
    public static class ServerAddress
    {
        // First path segment that belongs to a server part, not to the root; everything from it on is dropped.
        static readonly string[] Parts = { "jellyfin", "stremio", "configure", "api", "manifest.json" };

        /// <summary>The server root as an http or https Uri, or null when the text is not an address.</summary>
        public static Uri Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            string url = text.Trim();
            if (url.IndexOf("://", StringComparison.Ordinal) < 0) url = "https://" + url;
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u) || (u.Scheme != "http" && u.Scheme != "https")) return null;
            var segs = u.AbsolutePath.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            var keep = new System.Collections.Generic.List<string>();
            foreach (var s in segs)
            {
                if (Array.IndexOf(Parts, s.ToLowerInvariant()) >= 0) break;
                keep.Add(s);
            }
            var b = new UriBuilder(u) { Path = keep.Count == 0 ? "/" : "/" + string.Join("/", keep) + "/", Query = "", Fragment = "" };
            return b.Uri;
        }
    }
}
