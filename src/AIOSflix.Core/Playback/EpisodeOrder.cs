using System.Collections.Generic;
using System.Linq;
using AIOSflix.Core.Data;

namespace AIOSflix.Core.Playback
{
    /// <summary>Playback order of a series' videos: by season then episode; season 0 (specials) and null season last. Stable.</summary>
    public static class EpisodeOrder
    {
        public static IReadOnlyList<Video> Sort(IEnumerable<Video> videos) =>
            videos.Select((v, i) => (v, i))
                .OrderBy(x => x.v.Season == null || x.v.Season == 0)
                .ThenBy(x => x.v.Season ?? 0)
                .ThenBy(x => x.v.Episode == null).ThenBy(x => x.v.Episode ?? 0)
                .ThenBy(x => x.i).Select(x => x.v).ToList();

        public static Video First(IEnumerable<Video> videos) => Sort(videos).FirstOrDefault();

        public static Video Next(IEnumerable<Video> videos, string videoId)
        {
            var l = Sort(videos); var i = IndexOf(l, videoId);
            return i >= 0 && i + 1 < l.Count ? l[i + 1] : null;
        }

        public static Video Previous(IEnumerable<Video> videos, string videoId)
        {
            var l = Sort(videos); var i = IndexOf(l, videoId);
            return i > 0 ? l[i - 1] : null;
        }

        static int IndexOf(IReadOnlyList<Video> l, string id)
        {
            for (var i = 0; i < l.Count; i++) if (l[i].Id == id) return i;
            return -1;
        }
    }
}
