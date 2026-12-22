using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AIOSflix.Core.Data;

namespace AIOSflix.Core.Playback
{
    public sealed record StreamChoice(StreamItem Stream, string Label, bool NeedsProxy, bool Demoted);

    public sealed record PickResult(StreamChoice AutoPick, string NoPlayableReason, IReadOnlyList<StreamChoice> OtherVersions);

    /// <summary>Chooses what to play from a stream list. Server order is kept (stable); only DTS (demoted) and
    /// streams needing proxy headers (last) are moved back.</summary>
    public static class StreamPicker
    {
        static readonly Regex Res = new Regex(@"(2160p|4k|1080p|720p|480p)", RegexOptions.IgnoreCase);
        static readonly Regex Size = new Regex(@"(\d+(?:\.\d+)?)\s?(GB|MB)", RegexOptions.IgnoreCase);
        static readonly Regex Dts = new Regex(@"\bDTS\b", RegexOptions.IgnoreCase);
        static readonly Regex Service = new Regex(@"\b(Real-?Debrid|RD|TorBox|TB|AllDebrid|AD|Premiumize|PM|Debrid-?Link|DL|Offcloud|Easynews|Seedr|PikPak)\b", RegexOptions.IgnoreCase);

        public static PickResult Pick(IReadOnlyList<StreamItem> streams)
        {
            var list = streams ?? new StreamItem[0];
            var playable = list.Where(IsPlayable).Select((s, i) => (s, i)).ToList();
            if (playable.Count == 0)
            {
                var err = list.FirstOrDefault(s => s.DataType == "error" && !string.IsNullOrEmpty(s.ErrorTitle));
                return new PickResult(null, err == null ? "No playable stream" : "No playable stream: " + err.ErrorTitle, new StreamChoice[0]);
            }
            var ordered = playable
                .Select(x => (x.s, x.i, proxy: NeedsProxy(x.s), dts: HasDts(x.s)))
                .OrderBy(x => x.proxy ? 2 : x.dts ? 1 : 0).ThenBy(x => x.i)
                .Select(x => new StreamChoice(x.s, Label(x.s), x.proxy, !x.proxy && x.dts))
                .ToList();
            return new PickResult(ordered[0], null, ordered.Skip(1).ToList());
        }

        static bool IsPlayable(StreamItem s) =>
            s.DataType != "error" && s.DataType != "statistic" && !string.IsNullOrEmpty(s.Url);

        static bool NeedsProxy(StreamItem s) =>
            s.RequestHeaders != null && s.RequestHeaders.Keys.Any(k =>
                !k.Equals("User-Agent", StringComparison.OrdinalIgnoreCase) && !k.Equals("Cookie", StringComparison.OrdinalIgnoreCase));

        static bool HasDts(StreamItem s) =>
            new[] { s.Filename, s.Name, s.Description }.Any(t => t != null && Dts.IsMatch(t));

        static string Label(StreamItem s)
        {
            var text = (s.Name ?? "") + "\n" + (s.Description ?? "") + "\n" + (s.Filename ?? "");
            var parts = new List<string>();
            var r = Res.Match(text);
            if (r.Success) parts.Add(r.Value.Equals("4k", StringComparison.OrdinalIgnoreCase) ? "4K" : r.Value.ToLowerInvariant());
            if (s.VideoSize is long v && v > 0)
                parts.Add(v >= 1000000000L ? (v / 1e9).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " GB"
                                           : (v / 1e6).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " MB");
            else
            {
                var m = Size.Match(text);
                if (m.Success) parts.Add(m.Groups[1].Value + " " + m.Groups[2].Value.ToUpperInvariant());
            }
            var sv = Service.Match(s.Name ?? "");
            if (sv.Success) parts.Add(sv.Value);
            if (parts.Count > 0) return string.Join(" · ", parts);
            return string.Join("\n", new[] { s.Name, s.Description }.Where(t => t != null));
        }
    }
}
