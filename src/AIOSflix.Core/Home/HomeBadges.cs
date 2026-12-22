using System;
using System.Collections.Generic;
using AIOSflix.Core.Data;

namespace AIOSflix.Core.Home
{
    /// <summary>One pill on the focused card: its text, and whether it is the press quote (own icon).</summary>
    public sealed record HomePill(string Text, bool IsQuote);

    /// <summary>Badge and press-quote rules of the Home card (S-HOME-ROW Badges; no NUI reference, testable).</summary>
    public static class HomeBadges
    {
        /// <summary>S-HOME-ROW: a card shows up to two pills.</summary>
        public const int MaxPills = 2;

        /// <summary>"#N in TV Shows" (series) / "#N in Movies" (movie) for Rank 1..10, else null.</summary>
        public static string RankText(MetaPreview m)
        {
            if (m.Rank < 1 || m.Rank > 10) return null;
            if (string.Equals(m.Type, "series", StringComparison.OrdinalIgnoreCase)) return "#" + m.Rank + " in TV Shows";
            if (string.Equals(m.Type, "movie", StringComparison.OrdinalIgnoreCase)) return "#" + m.Rank + " in Movies";
            return null;
        }

        /// <summary>Order: the item's own badges, the rank pill, the press quote; empty texts dropped, at most MaxPills.</summary>
        public static IReadOnlyList<HomePill> Pills(MetaPreview m)
        {
            var l = new List<HomePill>();
            if (m.Badges != null)
                foreach (var b in m.Badges)
                    if (!string.IsNullOrWhiteSpace(b)) l.Add(new HomePill(b.Trim(), false));
            var r = RankText(m);
            if (r != null) l.Add(new HomePill(r, false));
            if (!string.IsNullOrWhiteSpace(m.Quote)) l.Add(new HomePill(m.Quote.Trim(), true));
            if (l.Count > MaxPills) l.RemoveRange(MaxPills, l.Count - MaxPills);
            return l;
        }

        /// <summary>A "Top 10" catalog (name starts with "Top 10" / "Top10") gets the numeral row layout.</summary>
        public static bool IsTop10(CatalogDef c)
        {
            if (c == null || c.Name == null) return false;
            var n = c.Name.TrimStart();
            return n.StartsWith("Top 10", StringComparison.OrdinalIgnoreCase) || n.StartsWith("Top10", StringComparison.OrdinalIgnoreCase);
        }
    }
}
