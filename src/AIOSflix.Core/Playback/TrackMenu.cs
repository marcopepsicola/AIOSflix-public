using System;
using System.Collections.Generic;
using AIOSflix.Core.Data;

namespace AIOSflix.Core.Playback
{
    public enum TrackKind { Audio, Embedded, External, Off }

    /// <summary>One panel row. Index: engine track index (Audio/Embedded), index into the external list (External), -1 (Off).</summary>
    public sealed class TrackEntry
    {
        public string Label { get; }
        public TrackKind Kind { get; }
        public int Index { get; }
        public TrackEntry(string label, TrackKind kind, int index) { Label = label; Kind = kind; Index = index; }
    }

    /// <summary>Builds the two columns of the audio/subtitles panel.</summary>
    public static class TrackMenu
    {
        public static IReadOnlyList<TrackEntry> Audio(IReadOnlyList<TrackInfo> audio)
        {
            var l = new List<TrackEntry>();
            if (audio != null)
                for (int i = 0; i < audio.Count; i++)
                    l.Add(new TrackEntry(Languages.Name(audio[i].Language, i + 1), TrackKind.Audio, audio[i].Index));
            return Number(l);
        }

        /// <summary>"Off" first, then embedded, then external (errors and empty URLs skipped; Index = position in the given external list).</summary>
        public static IReadOnlyList<TrackEntry> Subtitles(IReadOnlyList<TrackInfo> embedded, IReadOnlyList<SubtitleItem> external)
        {
            var l = new List<TrackEntry> { new TrackEntry("Off", TrackKind.Off, -1) };
            if (embedded != null)
                for (int i = 0; i < embedded.Count; i++)
                    l.Add(new TrackEntry(Languages.Name(embedded[i].Language, i + 1), TrackKind.Embedded, embedded[i].Index));
            if (external != null)
                for (int i = 0; i < external.Count; i++)
                {
                    var e = external[i];
                    if (e == null || e.IsError || string.IsNullOrEmpty(e.Url)) continue;
                    l.Add(new TrackEntry(Languages.Name(e.Lang, i + 1) + " (external)", TrackKind.External, i));
                }
            return Number(l);
        }

        /// <summary>Duplicate labels get " 2", " 3" ... in order.</summary>
        static IReadOnlyList<TrackEntry> Number(List<TrackEntry> l)
        {
            var seen = new Dictionary<string, int>();
            for (int i = 0; i < l.Count; i++)
            {
                string lab = l[i].Label;
                seen.TryGetValue(lab, out int n);
                seen[lab] = ++n;
                if (n > 1) l[i] = new TrackEntry(lab + " " + n, l[i].Kind, l[i].Index);
            }
            return l;
        }
    }

    /// <summary>Language codes to English names.</summary>
    public static class Languages
    {
        static readonly Dictionary<string, string> Map = Build();

        static Dictionary<string, string> Build()
        {
            var d = new Dictionary<string, string>();
            void A(string name, params string[] codes) { foreach (var c in codes) d[c] = name; }
            A("English", "en", "eng"); A("Italian", "it", "ita"); A("Spanish", "es", "spa"); A("French", "fr", "fre", "fra");
            A("German", "de", "ger", "deu"); A("Portuguese", "pt", "por"); A("Japanese", "ja", "jpn"); A("Korean", "ko", "kor");
            A("Chinese", "zh", "chi", "zho"); A("Russian", "ru", "rus"); A("Arabic", "ar", "ara"); A("Hindi", "hi", "hin");
            A("Dutch", "nl", "dut", "nld"); A("Polish", "pl", "pol"); A("Turkish", "tr", "tur"); A("Swedish", "sv", "swe");
            A("Norwegian", "no", "nor", "nob"); A("Danish", "da", "dan"); A("Finnish", "fi", "fin"); A("Greek", "el", "gre", "ell");
            A("Hebrew", "he", "heb"); A("Czech", "cs", "cze", "ces"); A("Hungarian", "hu", "hun"); A("Romanian", "ro", "rum", "ron");
            A("Thai", "th", "tha"); A("Vietnamese", "vi", "vie"); A("Indonesian", "id", "ind"); A("Ukrainian", "uk", "ukr");
            A("Unknown", "und");
            return d;
        }

        /// <summary>English name of an ISO 639 code (region suffix ignored); position (1-based) names an empty code "Track n".</summary>
        public static string Name(string code, int position = 1)
        {
            if (string.IsNullOrWhiteSpace(code)) return "Track " + position;
            string t = code.Trim();
            int cut = t.IndexOfAny(new[] { '-', '_' });
            string b = (cut > 0 ? t.Substring(0, cut) : t).ToLowerInvariant();
            if (Map.TryGetValue(b, out string n)) return n;
            return t.Length <= 3 ? t.ToUpperInvariant() : t;
        }
    }
}
