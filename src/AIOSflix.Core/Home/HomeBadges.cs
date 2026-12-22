using System;
using System.Collections.Generic;
using System.Linq;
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

        /// <summary>Rank pill of the Top 10 row: index 0 is "#1 in ...", for index 0..9, else null.</summary>
        public static HomePill RankPill(int positionInTop10, string type)
        {
            var t = RankText(new MetaPreview(null, type, null, null, null, null, null, null, null, null, null, null, null, null, positionInTop10 + 1));
            return t == null ? null : new HomePill(t, false);
        }

        /// <summary>Days a title counts as new.</summary>
        public const int NewDays = 30;

        /// <summary>"New Season" (series whose latest season began within NewDays), else "Recently Added" (latest video or the meta released within NewDays), else null.</summary>
        public static string DateBadge(MetaDetail d, DateTime now)
        {
            if (d == null) return null;
            var vids = d.Videos ?? new Video[0];
            if (d.Preview != null && string.Equals(d.Preview.Type, "series", StringComparison.OrdinalIgnoreCase))
            {
                var seasons = vids.Where(v => v.Season.HasValue && v.Season.Value > 0).ToList();
                if (seasons.Count > 0)
                {
                    var last = seasons.Max(v => v.Season.Value);
                    var first = seasons.Where(v => v.Season.Value == last).Select(v => Day(v.Released)).Where(x => x.HasValue).Select(x => x.Value).OrderBy(x => x).Cast<DateTime?>().FirstOrDefault();
                    if (Recent(first, now)) return "New Season";
                }
            }
            var dates = vids.Select(v => Day(v.Released)).Where(x => x.HasValue).Select(x => x.Value).ToList();
            DateTime? latest = dates.Count > 0 ? dates.Max() : Day(d.Preview?.ReleaseInfo);
            return Recent(latest, now) ? "Recently Added" : null;
        }

        static bool Recent(DateTime? day, DateTime now)
        {
            if (!day.HasValue) return false;
            var age = (now.Date - day.Value).TotalDays;
            return age >= 0 && age <= NewDays;
        }

        /// <summary>The yyyy-MM-dd start of an ISO date text, else null (a bare year is not a date).</summary>
        static DateTime? Day(string s)
        {
            if (s == null || s.Length < 10) return null;
            DateTime d;
            return DateTime.TryParseExact(s.Substring(0, 10), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d) ? d : (DateTime?)null;
        }
    }
}
