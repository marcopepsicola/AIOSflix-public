using System;
using System.Globalization;
using System.Text.RegularExpressions;
using AIOSflix.Core.Data;
using Newtonsoft.Json.Linq;

namespace AIOSflix.Core.Playback
{
    /// <summary>
    /// Maps AIOStreams' Jellyfin items to Stremio ids and back (R1.2-009). Item -> ids reads ProviderIds.Imdb (episodes fall back
    /// to SeriesProviderIds) and builds "tt:s:e" from ParentIndexNumber / IndexNumber. Ids -> item id packs the 0xa1 layout
    /// (only tt + 7..8 digits pack; anything else is hashed server-side and cannot be computed here).
    /// </summary>
    public static class JellyfinIds
    {
        // UNVERIFIED: kind code 4 (content) and IMDb id-type code 1 come from one example vector (tt0000123:1:2), not from source.
        const int KindCode = 4;
        const int ImdbIdType = 1;
        const int MovieCode = 0x01, SeriesCode = 0x02;
        static readonly Regex Imdb = new Regex("^tt(\\d{7,8})$", RegexOptions.Compiled);

        public const long TicksPerMs = 10000; // UNVERIFIED on the server side (R1.2-009 item 3)

        public static long ToTicks(long ms) => ms * TicksPerMs;
        public static int ToMs(long ticks) => (int)Math.Min(int.MaxValue, ticks / TicksPerMs);

        /// <summary>Item id for (type, metaId, videoId), or null when it cannot be packed.</summary>
        public static string Pack(string type, string metaId, string videoId)
        {
            if (string.IsNullOrEmpty(metaId) || string.IsNullOrEmpty(videoId)) return null;
            bool series = type == "series";
            int season = 0xffff, episode = 0xffff;
            string imdb = metaId;
            if (videoId != metaId)
            {
                var parts = videoId.Split(':');
                if (!series || parts.Length != 3 || parts[0] != metaId) return null;
                if (!ushort.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var s) || s == 0xffff) return null;
                if (!ushort.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var e) || e == 0xffff) return null;
                season = s; episode = e;
            }
            var m = Imdb.Match(imdb);
            if (!m.Success) return null;
            long n = long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            var b = new byte[16];
            b[0] = 0xa1;
            b[1] = (byte)((KindCode << 4) | ImdbIdType);
            b[2] = series ? (byte)SeriesCode : (byte)MovieCode;
            for (int i = 0; i < 6; i++) b[3 + i] = (byte)(n >> (8 * (5 - i)));
            b[9] = (byte)(season >> 8); b[10] = (byte)season;
            b[11] = (byte)(episode >> 8); b[12] = (byte)episode;
            var sb = new System.Text.StringBuilder(32);
            foreach (var x in b) sb.Append(x.ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        /// <summary>A server item as a ResumeItem plus its item id; null when it has no usable IMDb id (skip it).</summary>
        public static (ResumeItem Item, string ItemId)? FromItem(JToken it)
        {
            string kind = (string)it["Type"];
            bool episode = kind == "Episode";
            if (!episode && kind != "Movie") return null;
            string meta = (string)it["ProviderIds"]?["Imdb"];
            if (episode && string.IsNullOrEmpty(meta)) meta = (string)it["SeriesProviderIds"]?["Imdb"];
            string id = (string)it["Id"];
            if (string.IsNullOrEmpty(meta) || string.IsNullOrEmpty(id)) return null;
            string video = meta;
            if (episode)
            {
                // an episode's own Imdb id is an episode id; the series id is the meta
                string series = (string)it["SeriesProviderIds"]?["Imdb"];
                if (!string.IsNullOrEmpty(series)) meta = series;
                int? s = (int?)it["ParentIndexNumber"], e = (int?)it["IndexNumber"];
                if (s == null || e == null) return null;
                video = meta + ":" + s.Value.ToString(CultureInfo.InvariantCulture) + ":" + e.Value.ToString(CultureInfo.InvariantCulture);
            }
            string name = episode ? ((string)it["SeriesName"] ?? (string)it["Name"]) : (string)it["Name"];
            int pos = ToMs((long?)it["UserData"]?["PlaybackPositionTicks"] ?? 0);
            int dur = ToMs((long?)it["RunTimeTicks"] ?? 0);
            return (new ResumeItem(episode ? "series" : "movie", meta, video, name, null, pos, dur), id);
        }
    }
}
