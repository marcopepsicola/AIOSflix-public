using System;
using System.Linq;
using AIOSflix.Core.Data;

namespace AIOSflix.Core.Playback
{
    /// <summary>Which episode (or the movie) a Play press starts, and where. Mirrors HomeScreen.PlayAt, plus this TV's local watch entries.</summary>
    public static class PlayTarget
    {
        /// <summary>Series: hint's episode, else the latest-updated in-progress local entry, else the first episode (Episode null if none).
        /// Movie: Episode null, resume from hint or the local entry of the meta id.</summary>
        public static (Video Episode, long StartMs) Choose(MetaDetail meta, string type, ResumeItem hint, Func<string, WatchEntry> local)
        {
            if (type != "series") return (null, Start(meta.Preview.Id, hint, local));
            var vids = meta.Videos ?? Array.Empty<Video>();
            var ep = hint == null ? null : vids.FirstOrDefault(v => v.Id == hint.VideoId);
            if (ep == null)
                ep = vids.Select(v => (v, e: local?.Invoke(v.Id)))
                    .Where(x => x.e != null && ResumeRules.ResumePositionMs(x.e.PositionMs, x.e.DurationMs) > 0)
                    .OrderByDescending(x => x.e.UpdatedUtc).Select(x => x.v).FirstOrDefault();
            ep = ep ?? EpisodeOrder.First(vids);
            return ep == null ? (null, 0) : ChooseEpisode(ep, hint, local);
        }

        /// <summary>The episode's own resume point: the hint when it is for this episode, else the local entry.</summary>
        public static (Video Episode, long StartMs) ChooseEpisode(Video ep, ResumeItem hint, Func<string, WatchEntry> local) =>
            (ep, Start(ep.Id, hint, local));

        static long Start(string videoId, ResumeItem hint, Func<string, WatchEntry> local)
        {
            if (hint != null && hint.VideoId == videoId) return ResumeRules.ResumePositionMs(hint.PositionMs, hint.DurationMs);
            var e = local?.Invoke(videoId);
            return e == null ? 0 : ResumeRules.ResumePositionMs(e.PositionMs, e.DurationMs);
        }
    }
}
