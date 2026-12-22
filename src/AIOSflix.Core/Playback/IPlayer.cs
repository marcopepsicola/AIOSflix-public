using System;
using System.Collections.Generic;
using System.Linq;

namespace AIOSflix.Core.Playback
{
    /// <summary>What an engine is asked to open. Cookie/UserAgent come from the stream's request headers.</summary>
    public sealed class PlaySource
    {
        public string Url { get; }
        public string UserAgent { get; }
        public string Cookie { get; }
        public string Title { get; }

        public PlaySource(string url, string userAgent, string cookie, string title)
        {
            Url = url; UserAgent = userAgent; Cookie = cookie; Title = title;
        }

        /// <summary>Builds a source from a picked stream: only User-Agent and Cookie headers are used (others mean proxy, ranked last).</summary>
        public static PlaySource From(StreamChoice c, string title)
        {
            string ua = null, cookie = null;
            var h = c.Stream.RequestHeaders;
            if (h != null)
                foreach (var kv in h)
                {
                    if (kv.Key.Equals("User-Agent", StringComparison.OrdinalIgnoreCase)) ua = kv.Value;
                    else if (kv.Key.Equals("Cookie", StringComparison.OrdinalIgnoreCase)) cookie = kv.Value;
                }
            return new PlaySource(c.Stream.Url, ua, cookie, title);
        }
    }

    public enum PlayerStatus { Idle, Opening, Buffering, Playing, Paused, Ended, Failed }

    public enum PlayerEventKind { Prepared, Buffering, Completed, Error, Subtitle }

    /// <summary>An engine report, delivered on the UI thread. Percent for Buffering (100 = full); ErrorCode for Error (a name, never a URL); Text/DurationMs for Subtitle (embedded cue, duration 0 = until the next one).</summary>
    public sealed class PlayerEvent
    {
        public PlayerEventKind Kind { get; }
        public int Percent { get; }
        public string ErrorCode { get; }
        public string Text { get; }
        public int DurationMs { get; }
        public PlayerEvent(PlayerEventKind kind, int percent = 0, string errorCode = null, string text = null, int durationMs = 0)
        { Kind = kind; Percent = percent; ErrorCode = errorCode; Text = text; DurationMs = durationMs; }
    }

    /// <summary>An audio or embedded subtitle track. Language is the engine's code and may be null or empty.</summary>
    public sealed class TrackInfo
    {
        public int Index { get; }
        public string Language { get; }
        public TrackInfo(int index, string language) { Index = index; Language = language; }
    }

    public interface IPlayer : IDisposable
    {
        string Name { get; }
        event Action<PlayerEvent> Event;
        /// <summary>Starts opening (async); Prepared or Error follows.</summary>
        void Open(PlaySource source);
        void Play();
        void Pause();
        void Stop();
        void SeekTo(long positionMs);
        long PositionMs { get; }
        /// <summary>0 when unknown.</summary>
        long DurationMs { get; }
        /// <summary>Audio tracks; valid after Prepared, empty before or when unsupported.</summary>
        IReadOnlyList<TrackInfo> AudioTracks { get; }
        int SelectedAudio { get; }
        void SelectAudio(int index);
        /// <summary>Embedded subtitle tracks; valid after Prepared, empty before or when unsupported.</summary>
        IReadOnlyList<TrackInfo> SubtitleTracks { get; }
        /// <summary>-1 = off.</summary>
        int SelectedSubtitle { get; }
        /// <summary>-1 = off.</summary>
        void SelectSubtitle(int index);
    }

    public interface IWatchSink
    {
        void Progress(long positionMs, long durationMs, bool paused);
    }

    /// <summary>Repeating timer the controller drives itself with (a UI timer on the TV, a fake in tests).</summary>
    public interface ITicker
    {
        void Start(int intervalMs, Action tick);
        void Stop();
    }
}
