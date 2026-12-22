using System;
using System.Collections.Generic;
using System.Linq;
using AIOSflix.Core.Data;

namespace AIOSflix.Core.Title
{
    /// <summary>"More like this": picks a genre catalog for a title and cleans the result.</summary>
    public static class SimilarQuery
    {
        public const int MaxItems = 40;

        /// <summary>First catalog (manifest order) of the title's type with a "genre" extra listing Genres[0], else Genres[1]; (null, null) if none.</summary>
        public static (CatalogDef Catalog, string Genre) Choose(MetaPreview title, IReadOnlyList<CatalogDef> catalogs)
        {
            if (title?.Genres == null || catalogs == null) return (null, null);
            foreach (var g in title.Genres.Take(2))
            {
                if (string.IsNullOrEmpty(g)) continue;
                foreach (var c in catalogs)
                {
                    if (c.Type != title.Type || c.Extra == null) continue;
                    foreach (var e in c.Extra)
                    {
                        if (e.Name != "genre" || e.Options == null) continue;
                        var o = e.Options.FirstOrDefault(x => string.Equals(x, g, StringComparison.OrdinalIgnoreCase));
                        if (o != null) return (c, o);
                    }
                }
            }
            return (null, null);
        }

        public static IReadOnlyList<MetaPreview> Filter(MetaPreview title, IEnumerable<MetaPreview> items)
        {
            var seen = new HashSet<string>();
            var l = new List<MetaPreview>();
            if (items == null) return l;
            foreach (var m in items)
            {
                if (m == null || m.Id == title.Id || !seen.Add(m.Id)) continue;
                l.Add(m);
                if (l.Count == MaxItems) break;
            }
            return l;
        }

        /// <summary>The genre catalog's items when any survive filtering, else the source catalog's.</summary>
        public static IReadOnlyList<MetaPreview> Result(MetaPreview title, IEnumerable<MetaPreview> primary, IEnumerable<MetaPreview> source)
        {
            if (primary != null)
            {
                var f = Filter(title, primary);
                if (f.Count > 0) return f;
            }
            return Filter(title, source);
        }
    }
}
