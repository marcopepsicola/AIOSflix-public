using System;
using System.Collections.Generic;

namespace AIOSflix.Core.Playback
{
    /// <summary>
    /// Player state machine. Seek(+1/-1) adds 10 s per call while repeats arrive and applies once no call came for
    /// SeekQuietMs; a 1 s tick reports progress to the IWatchSink. On Failed it offers the next stream version and the
    /// other engine; the screen acts on them via RetryStream / EngineRequested.
    /// </summary>
    public sealed class PlayerController
    {
        public const int SeekStepMs = 10000;
        public const int SeekQuietMs = 600;
        public const int TickMs = 100;
        public const int ProgressMs = 1000;

        readonly IPlayer _player;
        readonly IWatchSink _sink;
        readonly Func<long> _now;
        readonly ITicker _ticker;
        IReadOnlyList<StreamChoice> _others = new StreamChoice[0];
        int _nextIdx;
        string _title;
        long _pending, _seekBase, _lastSeekAt, _lastProgressAt;
        long _startMs, _lastPos;
        bool _wantPlay = true;

        public PlayerController(IPlayer player, IWatchSink sink, Func<long> nowMs, ITicker ticker)
        {
            _player = player; _sink = sink; _now = nowMs; _ticker = ticker;
            _player.Event += OnEvent;
        }

        public PlayerStatus Status { get; private set; }
        public int BufferingPercent { get; private set; }
        public string ErrorCode { get; private set; }
        /// <summary>Set on Failed: the next unused version from the pick, or null.</summary>
        public StreamChoice NextStream { get; private set; }
        /// <summary>Set on Failed: name of the other engine to try, or null.</summary>
        public string OtherEngine { get; private set; }
        /// <summary>The stream choice now playing (AutoPick at Open, then the Switch/Retry target); null when opened without a pick.</summary>
        public StreamChoice Current { get; private set; }
        /// <summary>True while seek presses are accumulating and not yet applied.</summary>
        public bool Seeking { get { return _pending != 0; } }
        /// <summary>Last live position seen (or the pending seek target); restarts resume from here.</summary>
        public long LastPositionMs { get { return _lastPos; } }
        public long DurationMs { get { return _player.DurationMs; } }
        /// <summary>Position to show: the engine's, or the pending seek target while seeks are accumulating.</summary>
        public long PositionMs
        {
            get
            {
                if (_pending == 0) return _player.PositionMs;
                return Clamp(_seekBase + _pending);
            }
        }

        public event Action Changed;
        /// <summary>Retry(engine) asks the screen to switch to that engine and reopen: (engine, source, positionMs).</summary>
        public event Action<string, PlaySource, long> EngineRequested;
        /// <summary>An embedded subtitle cue from the engine: (text, durationMs).</summary>
        public event Action<string, int> Subtitle;

        public void Open(PlaySource source, PickResult pick, string otherEngine, long startMs = 0)
        {
            _others = pick?.OtherVersions ?? new StreamChoice[0];
            _nextIdx = 0;
            Current = pick?.AutoPick;
            OtherEngine = otherEngine;
            Start(source, startMs);
        }

        void Start(PlaySource source, long startMs = 0)
        {
            _startMs = startMs; _lastPos = startMs;
            _title = source.Title;
            _current = source;
            _pending = 0; _wantPlay = true; ErrorCode = null; NextStream = null; BufferingPercent = 0;
            _lastProgressAt = _now();
            SetStatus(PlayerStatus.Opening);
            _ticker.Start(TickMs, Tick);
            _player.Open(source);
        }
        PlaySource _current;

        public void Play()
        {
            _wantPlay = true;
            if (Status == PlayerStatus.Paused) { _player.Play(); SetStatus(PlayerStatus.Playing); }
        }

        public void Pause()
        {
            _wantPlay = false;
            if (Status == PlayerStatus.Playing || Status == PlayerStatus.Buffering) { _player.Pause(); SetStatus(PlayerStatus.Paused); }
        }

        public void TogglePlayPause()
        {
            if (Status == PlayerStatus.Paused) Play(); else Pause();
        }

        public void Stop()
        {
            _ticker.Stop();
            _pending = 0;
            if (Status != PlayerStatus.Idle) _player.Stop();
            SetStatus(PlayerStatus.Idle);
        }

        /// <summary>direction +1 forward, -1 backward; each call adds one 10 s step.</summary>
        public void Seek(int direction)
        {
            if (Status != PlayerStatus.Playing && Status != PlayerStatus.Paused && Status != PlayerStatus.Buffering) return;
            if (_pending == 0) _seekBase = _player.PositionMs;
            _pending += direction >= 0 ? SeekStepMs : -SeekStepMs;
            _lastPos = Clamp(_seekBase + _pending);
            _lastSeekAt = _now();
            Changed?.Invoke();
        }

        /// <summary>Restarts on the given version at the last position (Other versions list).</summary>
        public void Switch(StreamChoice c) { Retry(c); }

        /// <summary>Restarts the same source at the last position.</summary>
        public void RetryCurrent()
        {
            long pos = RestartPosition();
            Start(_current, pos);
        }

        public void Retry(StreamChoice stream)
        {
            if (stream == null) return;
            long pos = RestartPosition();
            int i = IndexOf(stream);
            if (i >= 0) _nextIdx = i + 1;
            Current = stream;
            Start(PlaySource.From(stream, _title), pos);
        }

        long RestartPosition()
        {
            if (_pending == 0 && (Status == PlayerStatus.Playing || Status == PlayerStatus.Paused || Status == PlayerStatus.Buffering))
                _lastPos = _player.PositionMs;
            return _lastPos;
        }

        public void RetryStream() { Retry(NextStream); }

        public void Retry(string engine)
        {
            if (string.IsNullOrEmpty(engine)) return;
            _ticker.Stop();
            EngineRequested?.Invoke(engine, _current, RestartPosition());
        }

        /// <summary>Re-attach after the screen swapped engines: the new controller instance replaces this one, so nothing to do here.</summary>
        public void Detach() { _player.Event -= OnEvent; _ticker.Stop(); }

        int IndexOf(StreamChoice c)
        {
            for (int i = 0; i < _others.Count; i++) if (ReferenceEquals(_others[i], c)) return i;
            return -1;
        }

        long Clamp(long ms)
        {
            long d = _player.DurationMs;
            if (d > 0 && ms > d) ms = d;
            return ms < 0 ? 0 : ms;
        }

        void OnEvent(PlayerEvent e)
        {
            switch (e.Kind)
            {
                case PlayerEventKind.Prepared:
                    if (Status != PlayerStatus.Opening) return;
                    if (_startMs > 0) _player.SeekTo(_startMs);
                    if (_wantPlay) { _player.Play(); SetStatus(PlayerStatus.Playing); } else SetStatus(PlayerStatus.Paused);
                    break;
                case PlayerEventKind.Buffering:
                    BufferingPercent = e.Percent;
                    if (Status == PlayerStatus.Playing && e.Percent < 100) SetStatus(PlayerStatus.Buffering);
                    else if (Status == PlayerStatus.Buffering && e.Percent >= 100) SetStatus(PlayerStatus.Playing);
                    else Changed?.Invoke();
                    break;
                case PlayerEventKind.Subtitle:
                    Subtitle?.Invoke(e.Text, e.DurationMs);
                    break;
                case PlayerEventKind.Completed:
                    _ticker.Stop();
                    SetStatus(PlayerStatus.Ended);
                    break;
                case PlayerEventKind.Error:
                    _ticker.Stop();
                    ErrorCode = e.ErrorCode ?? "Unknown";
                    NextStream = _nextIdx < _others.Count ? _others[_nextIdx] : null;
                    SetStatus(PlayerStatus.Failed);
                    break;
            }
        }

        void Tick()
        {
            long now = _now();
            if (_pending != 0 && now - _lastSeekAt >= SeekQuietMs)
            {
                long target = Clamp(_seekBase + _pending);
                _pending = 0;
                _player.SeekTo(target);
                _lastPos = target;
                Changed?.Invoke();
            }
            bool live = Status == PlayerStatus.Playing || Status == PlayerStatus.Paused || Status == PlayerStatus.Buffering;
            if (live && _pending == 0) _lastPos = _player.PositionMs;
            if (live && now - _lastProgressAt >= ProgressMs)
            {
                _lastProgressAt = now;
                _sink?.Progress(PositionMs, DurationMs, Status == PlayerStatus.Paused);
                Changed?.Invoke();
            }
        }

        void SetStatus(PlayerStatus s)
        {
            Status = s;
            Changed?.Invoke();
        }
    }
}
