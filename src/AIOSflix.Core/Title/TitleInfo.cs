using System.Collections.Generic;
using System.Linq;
using AIOSflix.Core.Data;

namespace AIOSflix.Core.Title
{
    public sealed record Season(int Number, string Label, IReadOnlyList<Video> Episodes);

    /// <summary>Everything a title page shows, derived from a MetaDetail.</summary>
    public sealed record TitleInfo(MetaDetail Meta, string MetaLine, IReadOnlyList<string> Cast, IReadOnlyList<Season> Seasons);

    public static class TitleBuilder
    {
        public static TitleInfo Build(MetaDetail meta, string type)
        {
            var p = meta.Preview;
            var parts = new List<string>();
            var ri = p.ReleaseInfo;
            if (ri != null && ri.Length >= 4 && ri.Take(4).All(char.IsDigit)) parts.Add(ri.Substring(0, 4));
            var g = p.Genres?.FirstOrDefault(x => !string.IsNullOrEmpty(x));
            if (g != null) parts.Add(g);
            var videos = meta.Videos ?? new List<Video>();
            if (type == "series") { if (videos.Count > 0) parts.Add(videos.Count == 1 ? "1 Episode" : videos.Count + " Episodes"); }
            else if (!string.IsNullOrEmpty(p.Runtime)) parts.Add(p.Runtime);

            var seasons = new List<Season>();
            if (type == "series")
            {
                foreach (var grp in videos.Where(v => v.Season > 0).GroupBy(v => v.Season.Value).OrderBy(x => x.Key))
                    seasons.Add(new Season(grp.Key, "Season " + grp.Key, grp.ToList()));
                var sp = videos.Where(v => v.Season == null || v.Season == 0).ToList();
                if (sp.Count > 0) seasons.Add(new Season(0, "Specials", sp));
            }
            return new TitleInfo(meta, string.Join(" · ", parts), (p.Cast ?? new List<string>()).Take(4).ToList(), seasons);
        }
    }
}
