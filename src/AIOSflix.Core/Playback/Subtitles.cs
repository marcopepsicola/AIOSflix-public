using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace AIOSflix.Core.Playback
{
    /// <summary>One subtitle cue: shown while Start &lt;= position &lt; End.</summary>
    public sealed class SubtitleCue
    {
        public long StartMs { get; }
        public long EndMs { get; }
        public string Text { get; }
        public SubtitleCue(long startMs, long endMs, string text) { StartMs = startMs; EndMs = endMs; Text = text; }
    }

    /// <summary>SRT / WebVTT reader. Tolerant: malformed blocks are skipped, bad input never throws.</summary>
    public static class SubtitleParser
    {
        static readonly Regex TimeLine = new Regex(
            @"^\s*(?:(\d+):)?(\d{1,2}):(\d{1,2})[,.](\d{1,3})\s*-->\s*(?:(\d+):)?(\d{1,2}):(\d{1,2})[,.](\d{1,3})",
            RegexOptions.Compiled);
        static readonly Regex Tags = new Regex(@"<[^>]*>|\{\\[^}]*\}", RegexOptions.Compiled);

        /// <summary>Parses SRT or WebVTT text (auto-detected) into cues sorted by start (stable).</summary>
        public static IReadOnlyList<SubtitleCue> Parse(string text)
        {
            var cues = new List<SubtitleCue>();
            if (string.IsNullOrEmpty(text)) return cues;
            text = text.TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n');
            foreach (var block in Regex.Split(text, @"\n[ \t]*\n+"))
            {
                try
                {
                    var lines = block.Split('\n');
                    int t = -1;
                    for (int i = 0; i < lines.Length && i < 2; i++)
                        if (lines[i].Contains("-->")) { t = i; break; }
                    if (t < 0) continue; // header, NOTE, STYLE, REGION or junk
                    if (lines[0].StartsWith("NOTE", StringComparison.Ordinal) || lines[0].StartsWith("STYLE", StringComparison.Ordinal)
                        || lines[0].StartsWith("REGION", StringComparison.Ordinal)) continue;
                    var m = TimeLine.Match(lines[t]);
                    if (!m.Success) continue;
                    long start = Ms(m, 1), end = Ms(m, 5);
                    var body = new List<string>();
                    for (int i = t + 1; i < lines.Length; i++)
                    {
                        string l = Clean(lines[i]);
                        if (l.Length > 0) body.Add(l);
                    }
                    if (body.Count == 0) continue;
                    cues.Add(new SubtitleCue(start, end, string.Join("\n", body)));
                }
                catch (Exception) { }
            }
            return cues.OrderBy(c => c.StartMs).ToList(); // OrderBy is stable
        }

        static long Ms(Match m, int g)
        {
            long h = m.Groups[g].Success ? long.Parse(m.Groups[g].Value) : 0;
            long mi = long.Parse(m.Groups[g + 1].Value), s = long.Parse(m.Groups[g + 2].Value);
            long ms = long.Parse(m.Groups[g + 3].Value.PadRight(3, '0'));
            return ((h * 60 + mi) * 60 + s) * 1000 + ms;
        }

        static string Clean(string line)
        {
            line = Tags.Replace(line, "");
            line = line.Replace("&nbsp;", " ").Replace("&lt;", "<").Replace("&gt;", ">").Replace("&amp;", "&");
            return line.Trim();
        }

        /// <summary>UTF-8 (BOM aware, also UTF-16 LE/BE BOM); invalid UTF-8 falls back to ISO-8859-1.</summary>
        public static string Decode(byte[] data)
        {
            if (data == null || data.Length == 0) return "";
            if (data.Length >= 2 && data[0] == 0xFF && data[1] == 0xFE) return Encoding.Unicode.GetString(data, 2, data.Length - 2);
            if (data.Length >= 2 && data[0] == 0xFE && data[1] == 0xFF) return Encoding.BigEndianUnicode.GetString(data, 2, data.Length - 2);
            int skip = data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF ? 3 : 0;
            try { return new UTF8Encoding(false, true).GetString(data, skip, data.Length - skip); }
            catch (DecoderFallbackException) { return Encoding.GetEncoding("ISO-8859-1").GetString(data, skip, data.Length - skip); }
        }
    }

    /// <summary>Cues sorted by start, queried by position.</summary>
    public sealed class SubtitleTrack
    {
        readonly IReadOnlyList<SubtitleCue> _cues;
        public SubtitleTrack(IReadOnlyList<SubtitleCue> cues) { _cues = cues ?? new SubtitleCue[0]; }

        /// <summary>Text of the cues with Start &lt;= p &lt; End (overlapping ones joined by a newline), else "".</summary>
        public string TextAt(long positionMs)
        {
            int lo = 0, hi = _cues.Count - 1, last = -1;
            while (lo <= hi)
            {
                int mid = (lo + hi) / 2;
                if (_cues[mid].StartMs <= positionMs) { last = mid; lo = mid + 1; } else hi = mid - 1;
            }
            List<string> hit = null;
            for (int i = last; i >= 0; i--)
                if (_cues[i].EndMs > positionMs) (hit ?? (hit = new List<string>())).Insert(0, _cues[i].Text);
            return hit == null ? "" : string.Join("\n", hit);
        }
    }

    /// <summary>What the screen shows: external cues by position, else the last embedded text until its duration passes.</summary>
    public sealed class SubtitleDisplay
    {
        SubtitleTrack _track;
        string _embedded = "";
        long _shownAt;
        int _duration;

        public void SetCues(IReadOnlyList<SubtitleCue> cues) { _track = cues == null ? null : new SubtitleTrack(cues); }

        /// <summary>Duration 0 keeps the text until the next ShowEmbedded or Clear.</summary>
        public void ShowEmbedded(string text, int durationMs, long nowMs)
        {
            _embedded = text ?? ""; _duration = durationMs; _shownAt = nowMs;
        }

        public void Clear() { _track = null; _embedded = ""; _duration = 0; }

        public string Text(long positionMs, long nowMs)
        {
            if (_track != null) return _track.TextAt(positionMs);
            if (_duration > 0 && nowMs >= _shownAt + _duration) return "";
            return _embedded;
        }
    }

    /// <summary>Fetches and parses an external subtitle.</summary>
    public static class SubtitleLoader
    {
        /// <summary>http/https: GET; anything else is a local file path (demo). Errors propagate.</summary>
        public static async Task<IReadOnlyList<SubtitleCue>> LoadAsync(string url, HttpClient http, CancellationToken ct)
        {
            byte[] data;
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                using (var r = await http.GetAsync(url, ct).ConfigureAwait(false))
                {
                    r.EnsureSuccessStatusCode();
                    data = await r.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                }
            }
            else data = File.ReadAllBytes(url);
            return SubtitleParser.Parse(SubtitleParser.Decode(data));
        }
    }
}
