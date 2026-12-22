using System;
using System.Collections.Generic;
using System.Linq;
using AIOSflix.Core.Data;

namespace AIOSflix.Core.Home
{
    /// <summary>Text rules of the Home screen (no NUI reference, testable).</summary>
    public static class HomeText
    {
        const string Dot = " \u2022 ";

        /// <summary>Non-empty parts of first genre, release info, runtime, "IMDb " + rating, joined by a bullet.</summary>
        public static string MetaLine(MetaPreview m)
        {
            var parts = new List<string>();
            if (m.Genres != null && m.Genres.Count > 0) parts.Add(m.Genres[0]);
            parts.Add(m.ReleaseInfo);
            parts.Add(m.Runtime);
            if (!string.IsNullOrWhiteSpace(m.ImdbRating)) parts.Add("IMDb " + m.ImdbRating);
            return string.Join(Dot, parts.Where(p => !string.IsNullOrWhiteSpace(p)));
        }

        /// <summary>
        /// Label of the hideable 4th tab: first catalog whose Type is not movie/series (anime, Live TV, Channels, else the
        /// title-cased type), else "Anime" when a catalog name contains "anime", else null (tab hidden).
        /// </summary>
        public static string FourthTabLabel(IReadOnlyList<CatalogDef> catalogs)
        {
            foreach (var c in catalogs)
            {
                string t = c.Type;
                if (string.IsNullOrWhiteSpace(t) || Is(t, "movie") || Is(t, "series")) continue;
                if (Is(t, "anime")) return "Anime";
                if (Is(t, "tv")) return "Live TV";
                if (Is(t, "channel")) return "Channels";
                return string.Join(" ", t.Split(new[] { ' ', '_', '-' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1).ToLowerInvariant()));
            }
            foreach (var c in catalogs)
                if (c.Name != null && c.Name.IndexOf("anime", StringComparison.OrdinalIgnoreCase) >= 0) return "Anime";
            return null;
        }

        static bool Is(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
    }
}
