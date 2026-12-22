using System;
using System.Collections.Generic;
using System.Diagnostics;
using AIOSflix.Core.Playback;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;

namespace AIOSflix.Tv.Player
{
    /// <summary>
    /// Second engine on NUI VideoView (Underlay). The API has no position, duration, error or header support: position is
    /// estimated by a stopwatch (adjusted on seek), duration is unknown (0), and no Error event is ever raised.
    /// </summary>
    public sealed class VideoViewPlayer : IPlayer
    {
        VideoView _v;
        readonly Stopwatch _sw = new Stopwatch();
        long _baseMs;

        /// <summary>The view to add to the screen root (created on Open).</summary>
        public View View { get { return _v; } }
        public event Action<View> ViewReady;

        public string Name { get { return "videoview"; } }
        public event Action<PlayerEvent> Event;
        public long DurationMs { get { return 0; } }
        public long PositionMs { get { return Math.Max(0, _baseMs + _sw.ElapsedMilliseconds); } }

        public void Open(PlaySource s)
        {
            Release();
            _baseMs = 0;
            _sw.Reset();
            _v = new VideoView(s.Url) { Underlay = true, Size = new Size(1920, 1080), Position = new Position(0, 0) };
            _v.Finished += OnFinished;
            ViewReady?.Invoke(_v);
            ElmSharp.EcoreMainloop.PostAndWakeUp(() => Event?.Invoke(new PlayerEvent(PlayerEventKind.Prepared)));
        }

        void OnFinished(object sender, VideoView.FinishedEventArgs e)
        {
            _sw.Stop();
            Event?.Invoke(new PlayerEvent(PlayerEventKind.Completed));
        }

        public void Play() { _v?.Play(); _sw.Start(); }
        public void Pause() { _v?.Pause(); _sw.Stop(); }
        public void Stop() { Release(); }

        public void SeekTo(long positionMs)
        {
            if (_v == null) return;
            long delta = positionMs - PositionMs;
            if (delta > 0) _v.Forward((int)delta); else if (delta < 0) _v.Backward((int)-delta);
            _baseMs = positionMs;
            if (_sw.IsRunning) _sw.Restart(); else _sw.Reset();
        }

        void Release()
        {
            _sw.Reset();
            var v = _v;
            _v = null;
            if (v == null) return;
            v.Finished -= OnFinished;
            try { v.Stop(); } catch (Exception) { }
            try { v.Unparent(); v.Dispose(); } catch (Exception) { }
        }

        public void Dispose() { Release(); }

        public IReadOnlyList<TrackInfo> AudioTracks { get { return new TrackInfo[0]; } }
        public int SelectedAudio { get { return 0; } }
        public void SelectAudio(int index) { }
        public IReadOnlyList<TrackInfo> SubtitleTracks { get { return new TrackInfo[0]; } }
        public int SelectedSubtitle { get { return -1; } }
        public void SelectSubtitle(int index) { }
    }
}
