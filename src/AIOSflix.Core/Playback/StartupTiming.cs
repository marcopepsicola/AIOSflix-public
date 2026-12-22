using System;
using System.Globalization;

namespace AIOSflix.Core.Playback
{
    /// <summary>One cold start: the time from process start until the first Home row's visible posters were ready (startup.log).</summary>
    public sealed record StartupTiming(DateTime When, long Ms, bool Demo, bool CacheHit)
    {
        /// <summary>"2026-12-22T10:11:12 4123 ms live hit": ISO date and time, milliseconds, demo|live, hit|miss.</summary>
        public static string FormatLine(DateTime when, long ms, bool demo, bool cacheHit) =>
            when.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture) + " " + ms.ToString(CultureInfo.InvariantCulture) + " ms "
            + (demo ? "demo" : "live") + " " + (cacheHit ? "hit" : "miss");

        public string Line() => FormatLine(When, Ms, Demo, CacheHit);
    }
}
