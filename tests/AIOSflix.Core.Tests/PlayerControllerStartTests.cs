using System.Collections.Generic;
using AIOSflix.Core.Data;
using AIOSflix.Core.Playback;
using Xunit;

namespace AIOSflix.Core.Tests
{
    public class PlayerControllerStartTests
    {
        long _now;
        readonly FakePlayer _p = new FakePlayer();
        readonly FakeTicker _t = new FakeTicker();
        readonly PlayerController _c;
        public PlayerControllerStartTests() { _c = new PlayerController(_p, new FakeSink(), () => _now, _t); }

        static StreamChoice Choice(string url) =>
            new StreamChoice(new StreamItem("n", "d", url, null, null, null, null, false, null, null, null, null, null, null, null), "l", false, false);

        readonly StreamChoice _auto = Choice("http://a/1"), _b = Choice("http://a/2"), _c2 = Choice("http://a/3");
        PickResult Pick() => new PickResult(_auto, null, new[] { _b, _c2 });
        PlaySource Src => new PlaySource("http://a/1", null, null, "T");

        void Play(long startMs = 0)
        {
            _c.Open(Src, Pick(), "videoview", startMs);
            _p.Raise(new PlayerEvent(PlayerEventKind.Prepared));
        }

        [Fact]
        public void StartMsSeeksOnPreparedBeforePlay()
        {
            _c.Open(Src, Pick(), "videoview", 42000);
            Assert.DoesNotContain("seek", _p.Calls);
            _p.Raise(new PlayerEvent(PlayerEventKind.Prepared));
            Assert.Equal(42000, _p.LastSeek);
            Assert.True(_p.Calls.IndexOf("seek") < _p.Calls.IndexOf("play"));
        }

        [Fact]
        public void NoStartMsNoSeek() { Play(); Assert.Null(_p.LastSeek); }

        [Fact]
        public void CurrentIsAutoPickThenSwitchTarget()
        {
            Play(); Assert.Same(_auto, _c.Current);
            _c.Switch(_c2); Assert.Same(_c2, _c.Current);
        }

        [Fact]
        public void SwitchKeepsPositionAndNextIndex()
        {
            Play(); _p.PositionMs = 70000; _now += 100; _t.Fire();
            _c.Switch(_b);
            Assert.Equal("http://a/2", _p.Opened.Url);
            Assert.Equal(70000, _c.LastPositionMs);
            _p.Raise(new PlayerEvent(PlayerEventKind.Prepared));
            Assert.Equal(70000, _p.LastSeek);
            _p.Raise(new PlayerEvent(PlayerEventKind.Error, 0, "X"));
            Assert.Same(_c2, _c.NextStream);
        }

        [Fact]
        public void RetryCurrentKeepsPositionSameSource()
        {
            Play(); _p.PositionMs = 33000; _now += 100; _t.Fire();
            _p.Raise(new PlayerEvent(PlayerEventKind.Error, 0, "X"));
            _c.RetryCurrent();
            Assert.Equal("http://a/1", _p.Opened.Url);
            _p.Raise(new PlayerEvent(PlayerEventKind.Prepared));
            Assert.Equal(33000, _p.LastSeek);
        }

        [Fact]
        public void RetryNextVersionKeepsPosition()
        {
            Play(); _p.PositionMs = 12000; _now += 100; _t.Fire();
            _p.Raise(new PlayerEvent(PlayerEventKind.Error, 0, "X"));
            _c.RetryStream();
            _p.Raise(new PlayerEvent(PlayerEventKind.Prepared));
            Assert.Equal(12000, _p.LastSeek); Assert.Same(_b, _c.Current);
        }

        [Fact]
        public void EngineRequestedPassesPosition()
        {
            Play(); _p.PositionMs = 55000; _now += 100; _t.Fire();
            string eng = null; PlaySource src = null; long pos = -1;
            _c.EngineRequested += (e, s, p) => { eng = e; src = s; pos = p; };
            _c.Retry("videoview");
            Assert.Equal("videoview", eng); Assert.Equal("http://a/1", src.Url); Assert.Equal(55000, pos);
        }

        [Fact]
        public void EngineRequestedBeforeAnyTickKeepsStart()
        {
            Play(9000); long pos = -1;
            _c.EngineRequested += (e, s, p) => pos = p;
            _p.Raise(new PlayerEvent(PlayerEventKind.Error, 0, "X"));
            _c.Retry("videoview");
            Assert.Equal(9000, pos);
        }

        [Fact]
        public void SubtitleEventForwarded()
        {
            Play(); string t = null; int d = -1;
            _c.Subtitle += (x, y) => { t = x; d = y; };
            _p.Raise(new PlayerEvent(PlayerEventKind.Subtitle, 0, null, "Hello", 1500));
            Assert.Equal("Hello", t); Assert.Equal(1500, d);
        }

        [Fact]
        public void SeekingFlagAndLastPosition()
        {
            Play(); _p.PositionMs = 100000;
            Assert.False(_c.Seeking);
            _c.Seek(1); Assert.True(_c.Seeking); Assert.Equal(110000, _c.LastPositionMs);
            _now += 700; _t.Fire();
            Assert.False(_c.Seeking); Assert.Equal(110000, _p.LastSeek);
        }

        [Fact]
        public void SwitchDuringPendingSeekUsesTarget()
        {
            Play(); _p.PositionMs = 100000; _c.Seek(1);
            _c.Switch(_b);
            _p.Raise(new PlayerEvent(PlayerEventKind.Prepared));
            Assert.Equal(110000, _p.LastSeek);
        }
    }
}
