namespace AIOSflix.Core.Playback
{
    /// <summary>Resume / watched / next-episode thresholds. 90000 ms matches the server's RESUME_MIN_DURATION_MS;
    /// 95 %, 5 min left and the 30 s prompt are this plan's choice, not a server value.
    /// Never used to filter server resume items: the server list is shown as it comes.</summary>
    public static class ResumeRules
    {
        const long MinDurationMs = 90000;
        const long WatchedLeftMs = 5 * 60 * 1000;
        const long PromptLeftMs = 30 * 1000;

        public static long ResumePositionMs(long positionMs, long durationMs) =>
            durationMs < MinDurationMs || IsWatched(positionMs, durationMs) || positionMs < 0 ? 0 : positionMs;

        public static bool IsWatched(long positionMs, long durationMs) =>
            durationMs > 0 && (positionMs * 100 >= durationMs * 95 || durationMs - positionMs < WatchedLeftMs);

        public static bool ShowNextEpisodePrompt(long positionMs, long durationMs) =>
            durationMs > 0 && durationMs - positionMs <= PromptLeftMs;
    }
}
