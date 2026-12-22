using System;
using System.Collections.Generic;
using System.Linq;
using AIOSflix.Core.Data;
using AIOSflix.Core.Playback;
using AIOSflix.Core.Title;
using Xunit;

namespace AIOSflix.Core.Tests
{
    public class TitleTests
    {
        const string Series = @"{""meta"":{""id"":""tt1"",""type"":""series"",""name"":""S"",""releaseInfo"":""2019-2022"",""genres"":[""Drama"",""Crime""],
          ""links"":[{""name"":""A"",""category"":""actor""},{""name"":""Dir"",""category"":""director""},{""name"":""B"",""category"":""actor""},{""name"":""C"",""category"":""actor""},{""name"":""D"",""category"":""actor""},{""name"":""E"",""category"":""actor""}],
          ""videos"":[{""id"":""tt1:0:1"",""season"":0,""episode"":1,""runtime"":""45 min""},{""id"":""tt1:2:1"",""season"":2,""episode"":1,""runtime"":30},{""id"":""tt1:1:2"",""season"":1,""episode"":2},{""id"":""tt1:1:1"",""season"":1,""episode"":1}]}}";
        const string Movie = @"{""meta"":{""id"":""tt2"",""type"":""movie"",""name"":""M"",""releaseInfo"":""2020"",""genres"":[""Action""],""runtime"":""2h 1min"",""cast"":[""X"",""Y""]}}";

        [Fact]
        public void Parse_CastAndRuntime()
        {
            var s = AioJson.Meta(Series); var m = AioJson.Meta(Movie);
            Assert.Equal(new[] { "A", "B", "C", "D", "E" }, s.Preview.Cast);
            Assert.Equal(new[] { "X", "Y" }, m.Preview.Cast);
            Assert.Equal(45, s.Videos.First(v => v.Id == "tt1:0:1").RuntimeMin);
            Assert.Equal(30, s.Videos.First(v => v.Id == "tt1:2:1").RuntimeMin);
            Assert.Null(s.Videos.First(v => v.Id == "tt1:1:1").RuntimeMin);
        }

        [Fact]
        public void MetaLine_SeriesAndMovie()
        {
            Assert.Equal("2019 · Drama · 4 Episodes", TitleBuilder.Build(AioJson.Meta(Series), "series").MetaLine);
            Assert.Equal("2020 · Action · 2h 1min", TitleBuilder.Build(AioJson.Meta(Movie), "movie").MetaLine);
            var one = new MetaDetail(AioJson.Meta(Movie).Preview with { ReleaseInfo = null, Genres = new List<string>() }, new[] { new Video("v", 1, 1, null, null, null, null) });
            Assert.Equal("1 Episode", TitleBuilder.Build(one, "series").MetaLine);
        }

        [Fact]
        public void Seasons_GroupedSpecialsLast_CastMax4()
        {
            var t = TitleBuilder.Build(AioJson.Meta(Series), "series");
            Assert.Equal(new[] { "Season 1", "Season 2", "Specials" }, t.Seasons.Select(x => x.Label).ToArray());
            Assert.Equal(new[] { "tt1:1:1", "tt1:1:2" }, t.Seasons[0].Episodes.Select(v => v.Id).ToArray());
            Assert.Equal(4, t.Cast.Count);
        }

        static WatchEntry E(string id, long pos, int minAgo) =>
            new WatchEntry { VideoId = id, PositionMs = pos, DurationMs = 3000000, UpdatedUtc = new DateTime(2024, 1, 1).AddMinutes(-minAgo) };

        [Fact]
        public void Choose_Series_HintThenLocalThenFirst()
        {
            var m = AioJson.Meta(Series);
            var hint = new ResumeItem("series", "tt1", "tt1:2:1", "S", null, 100000, 3000000);
            Assert.Equal(("tt1:2:1", 100000L), Pair(PlayTarget.Choose(m, "series", hint, _ => null)));
            var loc = new Dictionary<string, WatchEntry> { ["tt1:1:2"] = E("tt1:1:2", 50000, 5), ["tt1:2:1"] = E("tt1:2:1", 70000, 1), ["tt1:1:1"] = E("tt1:1:1", 2990000, 0) };
            Func<string, WatchEntry> f = id => loc.TryGetValue(id, out var e) ? e : null;
            Assert.Equal(("tt1:2:1", 70000L), Pair(PlayTarget.Choose(m, "series", null, f)));
            Assert.Equal(("tt1:1:1", 0L), Pair(PlayTarget.Choose(m, "series", null, _ => null)));
        }

        [Fact]
        public void Choose_Movie_And_Episode()
        {
            var m = AioJson.Meta(Movie);
            var r = PlayTarget.Choose(m, "movie", null, id => id == "tt2" ? E("tt2", 80000, 0) : null);
            Assert.Null(r.Episode); Assert.Equal(80000, r.StartMs);
            var ep = new Video("e", 1, 1, null, null, null, null);
            Assert.Equal(60000, PlayTarget.ChooseEpisode(ep, null, id => E(id, 60000, 0)).StartMs);
        }

        static (string, long) Pair((Video Episode, long StartMs) r) => (r.Episode?.Id, r.StartMs);
    }
}
