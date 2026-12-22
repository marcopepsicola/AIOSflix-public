using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AIOSflix.Core.Data;

namespace AIOSflix.Core.Playback
{
    /// <summary>What is playing: Type "movie"/"series", MetaId (tt...), VideoId (movie: MetaId; episode: tt...:s:e), ItemId = server item id when known (else null).</summary>
    public sealed record PlayRef(string Type, string MetaId, string VideoId, string ItemId);

    /// <summary>One continue-watching / next-up entry. Image may be null (the screen can use the meta's poster).</summary>
    public sealed record ResumeItem(string Type, string MetaId, string VideoId, string Name, string Image, int PositionMs, int DurationMs);

    /// <summary>Watch state of the signed-in profile: the server's (AioWatchState) or this TV's (LocalWatchState).</summary>
    public interface IWatchState
    {
        Task StartAsync(PlayRef r, int positionMs, int durationMs, CancellationToken ct);
        Task ProgressAsync(PlayRef r, int positionMs, int durationMs, bool paused, CancellationToken ct);
        Task StopAsync(PlayRef r, int positionMs, int durationMs, CancellationToken ct);
        Task<IReadOnlyList<ResumeItem>> ResumeAsync(OpenedProfile p, int limit, CancellationToken ct);
        Task<IReadOnlyList<ResumeItem>> NextUpAsync(OpenedProfile p, int limit, CancellationToken ct);
        /// <summary>True while progress goes to the server; false for this TV only.</summary>
        bool IsServer { get; }
    }
}
