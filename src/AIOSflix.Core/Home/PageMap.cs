using System;
using System.Collections.Generic;
using System.Linq;
using AIOSflix.Core.Data;

namespace AIOSflix.Core.Home
{
    public enum PageKind { Home, Shows, Movies }

    public enum RowRole { Row, Top10, ContinueWatching, NextUp }

    /// <summary>One row of a page: its title, its role, and its catalog (null for the watch-state rows).</summary>
    public sealed record RowPlan(string Title, RowRole Role, CatalogDef Catalog);

    /// <summary>Per-profile overrides; Top10CatalogId null = auto.</summary>
    public sealed record CatalogOverrides(string Top10CatalogId = null);

    /// <summary>The rows of one page and the catalog its billboard draws from (null when the page has no rows).</summary>
    public sealed record PagePlan(PageKind Page, CatalogDef BillboardSource, IReadOnlyList<RowPlan> Rows)
    {
        /// <summary>True when the Top 10 row came from CatalogOverrides.Top10CatalogId (no fallback when it is empty).</summary>
        public bool Top10FromOverride { get; init; }

        /// <summary>Drops the catalog rows for which isEmpty is true; an empty auto Top 10 hands its role to the next matching row; the Top 10 row is placed third again and the billboard moves on if its catalog was dropped.</summary>
        public PagePlan WithoutEmpty(Func<CatalogDef, bool> isEmpty)
        {
            var lostTop = Rows.Any(r => r.Role == RowRole.Top10 && r.Catalog != null && isEmpty(r.Catalog));
            var rows = Rows.Where(r => r.Catalog == null || !isEmpty(r.Catalog)).ToList();
            var top = rows.FirstOrDefault(r => r.Role == RowRole.Top10);
            if (top == null && lostTop && !Top10FromOverride)
            {
                var next = rows.FirstOrDefault(r => r.Role == RowRole.Row && PageMap.IsTop10Name(r.Catalog?.Name));
                if (next != null) { top = next with { Role = RowRole.Top10 }; rows[rows.IndexOf(next)] = top; }
            }
            if (top != null)
            {
                rows.Remove(top);
                rows.Insert(Math.Min(PageMap.Top10Slot, rows.Count), top);
            }
            var bb = BillboardSource;
            if (bb != null && isEmpty(bb)) bb = rows.FirstOrDefault(r => r.Catalog != null)?.Catalog;
            return new PagePlan(Page, bb, rows) { Top10FromOverride = Top10FromOverride };
        }
    }

    /// <summary>Which catalogs make which page, and in what order (pure; no NUI, testable).</summary>
    public static class PageMap
    {
        /// <summary>Index of the Top 10 row among a page's rows (third).</summary>
        public const int Top10Slot = 2;

        static readonly string[] Top10Words = { "top 10", "trending", "popular" };

        internal static bool IsTop10Name(string name) =>
            name != null && Top10Words.Any(w => name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);

        static bool Eligible(CatalogDef c, PageKind page)
        {
            if (c == null) return false;
            var movie = string.Equals(c.Type, "movie", StringComparison.OrdinalIgnoreCase);
            var series = string.Equals(c.Type, "series", StringComparison.OrdinalIgnoreCase);
            if (page == PageKind.Shows ? !series : page == PageKind.Movies ? !movie : !(movie || series)) return false;
            if (c.Extra != null && c.Extra.Any(e => e.IsRequired)) return false;
            if (page == PageKind.Home && c.OnlyOnDiscover) return false;
            return true;
        }

        public static PagePlan Build(PageKind page, IReadOnlyList<CatalogDef> catalogs, bool hasResume, bool hasNextUp, CatalogOverrides overrides)
        {
            var cats = (catalogs ?? new CatalogDef[0]).Where(c => Eligible(c, page)).ToList();
            var rows = new List<RowPlan>();
            if (page == PageKind.Home)
            {
                if (hasResume) rows.Add(new RowPlan("Continue Watching", RowRole.ContinueWatching, null));
                if (hasNextUp) rows.Add(new RowPlan("Next Up", RowRole.NextUp, null));
            }
            var watch = rows.Count;
            CatalogDef top = null;
            var id = overrides?.Top10CatalogId;
            if (id != null) top = cats.FirstOrDefault(c => c.Id == id);
            var fromOverride = top != null;
            if (top == null)
                top = cats.FirstOrDefault(c => IsTop10Name(c.Name));
            foreach (var c in cats) rows.Add(new RowPlan(c.Name, ReferenceEquals(c, top) ? RowRole.Top10 : RowRole.Row, c));
            if (top != null)
            {
                var t = rows.First(r => r.Role == RowRole.Top10);
                rows.Remove(t);
                rows.Insert(Math.Min(Top10Slot, rows.Count), t);
            }
            var bb = page == PageKind.Home ? rows.Skip(watch).FirstOrDefault()?.Catalog : cats.FirstOrDefault();
            return new PagePlan(page, bb, rows) { Top10FromOverride = fromOverride };
        }
    }
}
