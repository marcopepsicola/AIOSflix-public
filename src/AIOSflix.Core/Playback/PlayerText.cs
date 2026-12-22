using System;
using AIOSflix.Core.Data;

namespace AIOSflix.Core.Playback
{
    /// <summary>Text the player overlay shows.</summary>
    public static class PlayerText
    {
        /// <summary>"h:mm:ss" from one hour, else "m:ss"; negative is 0.</summary>
        public static string Time(long ms)
        {
            if (ms < 0) ms = 0;
            long s = ms / 1000, h = s / 3600, m = s / 60 % 60;
            return h > 0 ? string.Format("{0}:{1:00}:{2:00}", h, m, s % 60) : string.Format("{0}:{1:00}", m, s % 60);
        }

        /// <summary>Time left when the duration is known, else the position.</summary>
        public static string Remaining(long pos, long dur)
        {
            return dur > 0 ? Time(Math.Max(0, dur - pos)) : Time(pos);
        }

        /// <summary>"S1:E2 Title", "E2 Title", or just the title.</summary>
        public static string EpisodeLine(Video v)
        {
            if (v == null) return "";
            string title = v.Title ?? "";
            if (v.Episode == null) return title;
            string tag = (v.Season != null ? "S" + v.Season + ":" : "") + "E" + v.Episode;
            return title.Length == 0 ? tag : tag + " " + title;
        }

        /// <summary>One line: newlines become " · ".</summary>
        public static string VersionLabel(string label)
        {
            if (string.IsNullOrEmpty(label)) return "";
            var parts = label.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            var keep = new System.Collections.Generic.List<string>();
            foreach (var p in parts) { var t = p.Trim(); if (t.Length > 0) keep.Add(t); }
            return string.Join(" · ", keep);
        }
    }
}
