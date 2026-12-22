using System;
using System.IO;
using System.Linq;
using AIOSflix.Core.Data;
using AIOSflix.Core.Playback;
using Xunit;

namespace AIOSflix.Core.Tests
{
    public class PlaybackTests
    {
        static string Fx(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", name + ".json"));

        [Fact]
        public void Picker_MixedFixture_PicksHttpOnly()
        {
            var r = StreamPicker.Pick(AioJson.Streams(Fx("streams_mixed")));
            Assert.Equal("https://cdn.example.test/v.mkv", r.AutoPick.Stream.Url);
            Assert.Empty(r.OtherVersions);
            Assert.False(r.AutoPick.NeedsProxy);
        }

        [Fact]
        public void Picker_OrdersNormalThenDtsThenProxy()
        {
            var r = StreamPicker.Pick(AioJson.Streams(Fx("streams_picker")));
            var all = new[] { r.AutoPick }.Concat(r.OtherVersions).ToList();
            Assert.Equal(new[] { "a.mkv", "b.mkv", "dts.mkv", "hdr.mkv" }, all.Select(c => c.Stream.Url.Split('/').Last()).ToArray());
            Assert.True(all[2].Demoted); Assert.False(all[2].NeedsProxy);
            Assert.True(all[3].NeedsProxy);
            Assert.False(all[0].NeedsProxy); // User-Agent/Cookie only, case-insensitive
        }

        [Fact]
        public void Picker_Labels()
        {
            var all = StreamPicker.Pick(AioJson.Streams(Fx("streams_picker")));
            var l = new[] { all.AutoPick }.Concat(all.OtherVersions).ToDictionary(c => c.Stream.Url.Split('/').Last(), c => c.Label);
            Assert.Equal("720p · 1.1 GB · RD", l["a.mkv"]);
            Assert.Equal("4K · 12.5 GB · RD", l["hdr.mkv"]);
            Assert.Equal("734 MB", l["b.mkv"]);
        }

        [Fact]
        public void Picker_NoPlayable_ReasonWithErrorTitle()
        {
            var r = StreamPicker.Pick(AioJson.Streams(Fx("streams_errors")));
            Assert.Null(r.AutoPick);
            Assert.Equal("No playable stream: Provider down", r.NoPlayableReason);
            Assert.Equal("No playable stream", StreamPicker.Pick(new StreamItem[0]).NoPlayableReason);
        }

        [Fact]
        public void Episodes_OrderNextPrevious()
        {
            var v = AioJson.Meta(Fx("meta_series")).Videos;
            var o = EpisodeOrder.Sort(v);
            Assert.Equal("tt-syn-1:1:1", EpisodeOrder.First(v).Id);
            Assert.Equal("tt-syn-1:0:1", o[o.Count - 2].Id);
            Assert.Equal("tt-syn-1:x", o[o.Count - 1].Id);
            Assert.Equal("tt-syn-1:1:2", EpisodeOrder.Next(v, "tt-syn-1:1:1").Id);
            Assert.Equal("tt-syn-1:2:1", EpisodeOrder.Next(v, "tt-syn-1:1:2").Id);
            Assert.Null(EpisodeOrder.Next(v, "tt-syn-1:x"));
            Assert.Null(EpisodeOrder.Previous(v, "tt-syn-1:1:1"));
            Assert.Equal("tt-syn-1:1:2", EpisodeOrder.Previous(v, "tt-syn-1:2:1").Id);
        }

        [Fact]
        public void Resume_Rules()
        {
            Assert.Equal(0, ResumeRules.ResumePositionMs(50000, 89999));
            Assert.Equal(50000, ResumeRules.ResumePositionMs(50000, 3600000));
            Assert.Equal(0, ResumeRules.ResumePositionMs(3500000, 3600000)); // >=95%
        }

        [Fact]
        public void Watched_And_Prompt()
        {
            Assert.True(ResumeRules.IsWatched(95, 100));
            Assert.True(ResumeRules.IsWatched(3400000, 3600000));   // 200 s left
            Assert.False(ResumeRules.IsWatched(1800000, 3600000));
            Assert.True(ResumeRules.ShowNextEpisodePrompt(3570000, 3600000));
            Assert.False(ResumeRules.ShowNextEpisodePrompt(3500000, 3600000));
        }

        [Fact]
        public void WatchStore_RoundTrip_UpsertsAndCaps()
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "watchstore-" + Guid.NewGuid().ToString("N"));
            var s = new WatchStore(dir);
            WatchEntry E(string m, string v, long p) => new WatchEntry { Type = "series", MetaId = m, VideoId = v, Name = "n", PositionMs = p, DurationMs = 100, UpdatedUtc = DateTime.UtcNow };
            s.Save("u1", E("m1", "v1", 1)); s.Save("u1", E("m2", "v1", 2)); s.Save("u1", E("m1", "v1", 3));
            var l = s.Load("u1");
            Assert.Equal(2, l.Count);
            Assert.Equal(3, l[0].PositionMs); Assert.Equal("m2", l[1].MetaId);
            Assert.Empty(s.Load("u2"));
            Assert.Equal(2, s.Get("u1", "m2", "v1").PositionMs);
            s.Remove("u1", "m2", "v1");
            Assert.Single(s.Load("u1"));
            for (var i = 0; i < 60; i++) s.Save("u1", E("m" + i, "v", i));
            var c = s.Load("u1");
            Assert.Equal(50, c.Count); Assert.Equal("m59", c[0].MetaId);
            Directory.Delete(dir, true);
        }
    }
}
