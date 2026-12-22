using System;
using System.Collections.Generic;
using AIOSflix.Core.Data;
using AIOSflix.Core.Focus;
using AIOSflix.Core.Playback;
using Xunit;

namespace AIOSflix.Core.Tests
{
    class FakePlayer : IPlayer
    {
        public string Name => "fake";
        public event Action<PlayerEvent> Event;
        public PlaySource Opened;
        public List<string> Calls = new List<string>();
        public long PositionMs { get; set; }
        public long DurationMs { get; set; } = 600000;
        public long? LastSeek;
        public void Open(PlaySource s) { Opened = s; Calls.Add("open"); }
        public void Play() { Calls.Add("play"); }
        public void Pause() { Calls.Add("pause"); }
        public void Stop() { Calls.Add("stop"); }
        public void SeekTo(long ms) { LastSeek = ms; Calls.Add("seek"); }
        public void Dispose() { }
        public IReadOnlyList<TrackInfo> AudioTracks { get; set; } = new TrackInfo[0];
        public int SelectedAudio { get; set; }
        public IReadOnlyList<TrackInfo> SubtitleTracks { get; set; } = new TrackInfo[0];
        public int SelectedSubtitle { get; set; } = -1;
        public void SelectAudio(int index) { SelectedAudio = index; Calls.Add("audio:" + index); }
        public void SelectSubtitle(int index) { SelectedSubtitle = index; Calls.Add("sub:" + index); }
        public void Raise(PlayerEvent e) { Event?.Invoke(e); }
    }

    class FakeTicker : ITicker
    {
        public bool Running; Action _tick;
        public void Start(int intervalMs, Action tick) { Running = true; _tick = tick; }
        public void Stop() { Running = false; }
        public void Fire() { if (Running) _tick(); }
    }

    class FakeSink : IWatchSink
    {
        public List<(long, long, bool)> Got = new List<(long, long, bool)>();
        public void Progress(long p, long d, bool paused) { Got.Add((p, d, paused)); }
    }

    public class PlayerControllerTests
    {
        long _now;
        readonly FakePlayer _p = new FakePlayer();
        readonly FakeTicker _t = new FakeTicker();
        readonly FakeSink _s = new FakeSink();
        readonly PlayerController _c;

        public PlayerControllerTests() { _c = new PlayerController(_p, _s, () => _now, _t); }

        static StreamChoice Choice(string url, IReadOnlyDictionary<string, string> h = null) =>
            new StreamChoice(new StreamItem("n", "d", url, null, null, null, null, false, null, h, null, null, null, null, null), "l", false, false);

        PickResult Pick(params StreamChoice[] others) => new PickResult(Choice("http://a/1"), null, others);

        void OpenPlaying(PickResult pick = null, string other = "videoview")
        {
            _c.Open(new PlaySource("http://a/1", null, null, "T"), pick ?? Pick(), other);
            _p.Raise(new PlayerEvent(PlayerEventKind.Prepared));
        }

        void Advance(long ms) { _now += ms; _t.Fire(); }

        [Fact]
        public void Starts_Idle_Open_Is_Opening_Then_Prepared_Plays()
        {
            Assert.Equal(PlayerStatus.Idle, _c.Status);
            _c.Open(new PlaySource("http://a/1", null, null, "T"), Pick(), null);
            Assert.Equal(PlayerStatus.Opening, _c.Status);
            Assert.True(_t.Running);
            _p.Raise(new PlayerEvent(PlayerEventKind.Prepared));
            Assert.Equal(PlayerStatus.Playing, _c.Status);
            Assert.Contains("play", _p.Calls);
        }

        [Fact]
        public void Buffering_Toggles_Playing()
        {
            OpenPlaying();
            _p.Raise(new PlayerEvent(PlayerEventKind.Buffering, 40));
            Assert.Equal(PlayerStatus.Buffering, _c.Status);
            Assert.Equal(40, _c.BufferingPercent);
            _p.Raise(new PlayerEvent(PlayerEventKind.Buffering, 100));
            Assert.Equal(PlayerStatus.Playing, _c.Status);
        }

        [Fact]
        public void Pause_Play_Toggle()
        {
            OpenPlaying();
            _c.Pause();
            Assert.Equal(PlayerStatus.Paused, _c.Status);
            _c.Play();
            Assert.Equal(PlayerStatus.Playing, _c.Status);
            _c.TogglePlayPause();
            Assert.Equal(PlayerStatus.Paused, _c.Status);
            _c.TogglePlayPause();
            Assert.Equal(PlayerStatus.Playing, _c.Status);
        }

        [Fact]
        public void Completed_Is_Ended_And_Stops_Ticker()
        {
            OpenPlaying();
            _p.Raise(new PlayerEvent(PlayerEventKind.Completed));
            Assert.Equal(PlayerStatus.Ended, _c.Status);
            Assert.False(_t.Running);
        }

        [Fact]
        public void Stop_Goes_Idle()
        {
            OpenPlaying();
            _c.Stop();
            Assert.Equal(PlayerStatus.Idle, _c.Status);
            Assert.Contains("stop", _p.Calls);
            Assert.False(_t.Running);
        }

        [Fact]
        public void Seek_Accumulates_And_Applies_After_Quiet()
        {
            OpenPlaying();
            _p.PositionMs = 100000;
            _c.Seek(1); Advance(200);
            _c.Seek(1); Advance(200);
            _c.Seek(1);
            Assert.Equal(130000, _c.PositionMs);
            Advance(500);
            Assert.Null(_p.LastSeek);
            Advance(100);
            Assert.Equal(130000, _p.LastSeek);
            _p.PositionMs = 130000;
            Assert.Equal(130000, _c.PositionMs);
        }

        [Fact]
        public void Seek_Backward_Clamps_At_Zero_And_Duration()
        {
            OpenPlaying();
            _p.PositionMs = 5000;
            _c.Seek(-1);
            Advance(600);
            Assert.Equal(0, _p.LastSeek);
            _p.PositionMs = 595000;
            _c.Seek(1); _c.Seek(1);
            Advance(600);
            Assert.Equal(600000, _p.LastSeek);
        }

        [Fact]
        public void Seek_Ignored_When_Not_Playing()
        {
            _c.Seek(1);
            Advance(1000);
            Assert.Null(_p.LastSeek);
        }

        [Fact]
        public void Tick_Reports_Progress_Each_Second()
        {
            OpenPlaying();
            _p.PositionMs = 7000;
            Advance(500);
            Assert.Empty(_s.Got);
            Advance(500);
            Assert.Single(_s.Got);
            Assert.Equal((7000L, 600000L, false), _s.Got[0]);
            _c.Pause();
            Advance(1000);
            Assert.True(_s.Got[1].Item3);
        }

        [Fact]
        public void Failure_Offers_Next_Stream_And_Other_Engine()
        {
            var next = Choice("http://a/2");
            OpenPlaying(Pick(next), "videoview");
            _p.Raise(new PlayerEvent(PlayerEventKind.Error, 0, "NotSupportedFile"));
            Assert.Equal(PlayerStatus.Failed, _c.Status);
            Assert.Equal("NotSupportedFile", _c.ErrorCode);
            Assert.Same(next, _c.NextStream);
            Assert.Equal("videoview", _c.OtherEngine);
            Assert.False(_t.Running);
        }

        [Fact]
        public void Failure_Without_Alternatives_Offers_Nothing()
        {
            OpenPlaying(Pick(), null);
            _p.Raise(new PlayerEvent(PlayerEventKind.Error, 0, "X"));
            Assert.Null(_c.NextStream);
            Assert.Null(_c.OtherEngine);
        }

        [Fact]
        public void RetryStream_Opens_Next_Url_With_Headers_And_Advances()
        {
            var h = new Dictionary<string, string> { { "User-Agent", "UA/1" }, { "Cookie", "c=1" } };
            var n1 = Choice("http://a/2", h);
            var n2 = Choice("http://a/3");
            OpenPlaying(Pick(n1, n2));
            _p.Raise(new PlayerEvent(PlayerEventKind.Error, 0, "E"));
            _c.RetryStream();
            Assert.Equal(PlayerStatus.Opening, _c.Status);
            Assert.Equal("http://a/2", _p.Opened.Url);
            Assert.Equal("UA/1", _p.Opened.UserAgent);
            Assert.Equal("c=1", _p.Opened.Cookie);
            Assert.Equal("T", _p.Opened.Title);
            _p.Raise(new PlayerEvent(PlayerEventKind.Error, 0, "E"));
            Assert.Same(n2, _c.NextStream);
            _c.RetryStream();
            _p.Raise(new PlayerEvent(PlayerEventKind.Error, 0, "E"));
            Assert.Null(_c.NextStream);
        }

        [Fact]
        public void Retry_Engine_Raises_Request_With_Same_Source()
        {
            OpenPlaying(null, "videoview");
            string eng = null; PlaySource src = null;
            _c.EngineRequested += (e, s, pos) => { eng = e; src = s; };
            _p.Raise(new PlayerEvent(PlayerEventKind.Error, 0, "E"));
            _c.Retry(_c.OtherEngine);
            Assert.Equal("videoview", eng);
            Assert.Equal("http://a/1", src.Url);
        }

        [Theory]
        [InlineData("XF86AudioPlay", KeyAction.Play)]
        [InlineData("MediaPlay", KeyAction.Play)]
        [InlineData("XF86AudioPause", KeyAction.Pause)]
        [InlineData("MediaPause", KeyAction.Pause)]
        [InlineData("XF86PlayBack", KeyAction.PlayPause)]
        [InlineData("MediaPlayPause", KeyAction.PlayPause)]
        [InlineData("XF86AudioStop", KeyAction.Stop)]
        [InlineData("MediaStop", KeyAction.Stop)]
        [InlineData("XF86AudioRewind", KeyAction.Rewind)]
        [InlineData("MediaRewind", KeyAction.Rewind)]
        [InlineData("XF86AudioForward", KeyAction.FastForward)]
        [InlineData("MediaFastForward", KeyAction.FastForward)]
        [InlineData("SomethingElse", KeyAction.None)]
        public void KeyMap_Media_Keys(string name, KeyAction expected) { Assert.Equal(expected, KeyMap.Map(name)); }
    }
}
