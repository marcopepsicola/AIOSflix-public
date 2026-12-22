using AIOSflix.Core.Data;

namespace AIOSflix.Core.Playback
{
    /// <summary>Everything the player screen needs to start: what to play, from where, and the picked streams.</summary>
    public sealed class PlayRequest
    {
        public OpenedProfile Profile { get; }
        public string Type { get; }
        public string MetaId { get; }
        public string Title { get; }
        public MetaDetail Meta { get; }
        public Video Episode { get; }
        public PickResult Pick { get; }
        public long StartMs { get; }
        public string VideoId { get { return Episode?.Id ?? MetaId; } }
        public bool IsSeries { get { return Episode != null; } }

        public PlayRequest(OpenedProfile profile, string type, string metaId, string title, MetaDetail meta, Video episode, PickResult pick, long startMs = 0)
        {
            Profile = profile; Type = type; MetaId = metaId; Title = title; Meta = meta; Episode = episode; Pick = pick; StartMs = startMs;
        }
    }
}
