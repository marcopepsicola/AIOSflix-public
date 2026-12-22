using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AIOSflix.Core.Data;

namespace AIOSflix.Core.Playback
{
    /// <summary>IWatchState over the local WatchStore (one file per profile uuid). Name/poster of an item come from Describe.
    /// A finished item (ResumeRules.IsWatched) is removed on Stop. Next Up is not available locally (needs the series' episodes).</summary>
    public sealed class LocalWatchState : IWatchState
    {
        readonly WatchStore _store;
        readonly string _uuid;
        readonly Dictionary<string, (string Name, string Image)> _info = new Dictionary<string, (string, string)>();

        public LocalWatchState(WatchStore store, string profileUuid) { _store = store; _uuid = profileUuid; }

        public bool IsServer => false;

        /// <summary>Remembers the name and image to store with entries of this meta.</summary>
        public void Describe(string metaId, string name, string image) { _info[metaId] = (name, image); }

        /// <summary>Saved position of an item, or null.</summary>
        public WatchEntry Find(string metaId, string videoId) => _store.Get(_uuid, metaId, videoId);

        public Task StartAsync(PlayRef r, int positionMs, int durationMs, CancellationToken ct) { Save(r, positionMs, durationMs); return Task.FromResult(0); }

        public Task ProgressAsync(PlayRef r, int positionMs, int durationMs, bool paused, CancellationToken ct) { Save(r, positionMs, durationMs); return Task.FromResult(0); }

        public Task StopAsync(PlayRef r, int positionMs, int durationMs, CancellationToken ct)
        {
            if (ResumeRules.IsWatched(positionMs, durationMs)) _store.Remove(_uuid, r.MetaId, r.VideoId);
            else Save(r, positionMs, durationMs);
            return Task.FromResult(0);
        }

        public Task<IReadOnlyList<ResumeItem>> ResumeAsync(OpenedProfile p, int limit, CancellationToken ct)
        {
            IReadOnlyList<ResumeItem> l = _store.Load(_uuid)
                .Where(e => e.PositionMs > 0 && !ResumeRules.IsWatched(e.PositionMs, e.DurationMs))
                .Take(limit)
                .Select(e => new ResumeItem(e.Type, e.MetaId, e.VideoId, e.Name, e.Image, (int)e.PositionMs, (int)e.DurationMs)).ToList();
            return Task.FromResult(l);
        }

        public Task<IReadOnlyList<ResumeItem>> NextUpAsync(OpenedProfile p, int limit, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ResumeItem>>(new ResumeItem[0]);

        void Save(PlayRef r, int positionMs, int durationMs)
        {
            _info.TryGetValue(r.MetaId, out var i);
            _store.Save(_uuid, new WatchEntry
            {
                Type = r.Type, MetaId = r.MetaId, VideoId = r.VideoId, Name = i.Name, Image = i.Image,
                PositionMs = positionMs, DurationMs = durationMs, UpdatedUtc = DateTime.UtcNow,
            });
        }
    }
}
