using System;
using System.Collections.Generic;
using AIOSflix.Core.Playback;
using Tizen.Multimedia;

namespace AIOSflix.Tv.Player
{
    /// <summary>
    /// Engine on Tizen.Multimedia.Player drawing into the NUI window. UserAgent/Cookie need the Idle state, so they are
    /// set before Prepare. Engine callbacks are re-posted to the UI thread (ElmSharp.EcoreMainloop.PostAndWakeUp).
    /// A new native player is created per Open and released by Stop/Dispose.
    /// </summary>
    public sealed class TizenMediaPlayer : IPlayer
    {
        Tizen.Multimedia.Player _p;
        long _duration;
        IReadOnlyList<TrackInfo> _audio = new TrackInfo[0], _subs = new TrackInfo[0];
        int _selAudio, _selSub = -1;
        volatile bool _subtitlesOn;
        int _gen; // bumped per Open/Stop so late callbacks of a released player are ignored

        public string Name { get { return "media"; } }
        public event Action<PlayerEvent> Event;

        public long DurationMs { get { return _duration; } }

        public long PositionMs
        {
            get
            {
                try { return _p == null ? 0 : _p.GetPlayPosition(); } catch (Exception) { return 0; }
            }
        }

        void Post(int gen, PlayerEvent e)
        {
            ElmSharp.EcoreMainloop.PostAndWakeUp(() => { if (gen == _gen) Event?.Invoke(e); });
        }

        public async void Open(PlaySource s)
        {
            Release();
            int gen = ++_gen;
            try
            {
                var p = new Tizen.Multimedia.Player();
                _p = p;
                _duration = 0;
                _audio = _subs = new TrackInfo[0]; _selAudio = 0; _selSub = -1;
                p.Display = new Display(Tizen.NUI.Window.Instance);
                p.DisplaySettings.Mode = PlayerDisplayMode.LetterBox;
                if (!string.IsNullOrEmpty(s.UserAgent)) p.UserAgent = s.UserAgent;
                if (!string.IsNullOrEmpty(s.Cookie)) p.Cookie = s.Cookie;
                p.ErrorOccurred += (o, e) => Post(gen, new PlayerEvent(PlayerEventKind.Error, 0, e.Error.ToString()));
                p.BufferingProgressChanged += (o, e) => Post(gen, new PlayerEvent(PlayerEventKind.Buffering, e.Percent));
                p.PlaybackCompleted += (o, e) => Post(gen, new PlayerEvent(PlayerEventKind.Completed));
                p.SubtitleUpdated += (o, e) =>
                {
                    // runs on an internal thread; Post re-posts to the UI thread
                    if (_subtitlesOn) Post(gen, new PlayerEvent(PlayerEventKind.Subtitle, 0, null, e.Text, (int)e.Duration));
                };
                p.SetSource(new MediaUriSource(s.Url));
                await p.PrepareAsync();
                if (gen != _gen) return;
                _duration = p.StreamInfo.GetDuration(); // unit unstated by the API docs; treated as ms (R1.2-007)
                _audio = ReadTracks(p.AudioTrackInfo, out _selAudio);
                _subs = ReadTracks(p.SubtitleTrackInfo, out _selSub);
                Post(gen, new PlayerEvent(PlayerEventKind.Prepared));
            }
            catch (Exception ex)
            {
                if (gen == _gen) Post(gen, new PlayerEvent(PlayerEventKind.Error, 0, ex.GetType().Name));
            }
        }

        public void Play() { try { _p?.Start(); } catch (Exception ex) { Fail(ex); } }
        public void Pause() { try { _p?.Pause(); } catch (Exception ex) { Fail(ex); } }
        public void Stop() { Release(); }

        public async void SeekTo(long positionMs)
        {
            var p = _p;
            if (p == null) return;
            try { await p.SetPlayPositionAsync((int)positionMs, false); }
            catch (Exception ex) { Fail(ex); }
        }

        void Fail(Exception ex) { Post(_gen, new PlayerEvent(PlayerEventKind.Error, 0, ex.GetType().Name)); }

        void Release()
        {
            _gen++;
            _subtitlesOn = false;
            var p = _p;
            _p = null;
            if (p == null) return;
            try { p.Stop(); } catch (Exception) { }
            try { p.Dispose(); } catch (Exception) { }
        }

        public void Dispose() { Release(); }

        /// <summary>GetCount / GetLanguageCode of one track list (Ready state or later); any failure gives an empty list.</summary>
        static IReadOnlyList<TrackInfo> ReadTracks(PlayerTrackInfo info, out int selected)
        {
            selected = -1;
            var l = new List<TrackInfo>();
            try
            {
                int n = info.GetCount();
                for (int i = 0; i < n; i++) l.Add(new TrackInfo(i, info.GetLanguageCode(i)));
                if (n > 0) selected = info.Selected;
            }
            catch (Exception) { l.Clear(); selected = -1; }
            return l;
        }

        public IReadOnlyList<TrackInfo> AudioTracks { get { return _audio; } }
        public int SelectedAudio { get { return _selAudio; } }

        public void SelectAudio(int index)
        {
            try { if (_p != null) { _p.AudioTrackInfo.Selected = index; _selAudio = index; } } catch (Exception) { }
        }

        public IReadOnlyList<TrackInfo> SubtitleTracks { get { return _subs; } }
        public int SelectedSubtitle { get { return _selSub; } }

        /// <summary>index >= 0 selects that embedded track and forwards SubtitleUpdated as Subtitle events; -1 stops forwarding.</summary>
        public void SelectSubtitle(int index)
        {
            if (index < 0) { _subtitlesOn = false; _selSub = -1; return; }
            try { if (_p != null) { _p.SubtitleTrackInfo.Selected = index; _selSub = index; _subtitlesOn = true; } } catch (Exception) { }
        }
    }
}
