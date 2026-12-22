using System.Linq;
using AIOSflix.Core.Data;
using AIOSflix.Core.Playback;
using Xunit;

namespace AIOSflix.Core.Tests
{
    public class PlayerTextMenuTests
    {
        [Fact]
        public void Time()
        {
            Assert.Equal("0:00", PlayerText.Time(-5)); Assert.Equal("0:09", PlayerText.Time(9999));
            Assert.Equal("1:05", PlayerText.Time(65000)); Assert.Equal("59:59", PlayerText.Time(3599000));
            Assert.Equal("1:00:00", PlayerText.Time(3600000)); Assert.Equal("2:03:04", PlayerText.Time(7384000));
        }

        [Fact]
        public void Remaining()
        {
            Assert.Equal("0:40", PlayerText.Remaining(60000, 100000));
            Assert.Equal("0:00", PlayerText.Remaining(120000, 100000));
            Assert.Equal("1:00", PlayerText.Remaining(60000, 0));
        }

        [Fact]
        public void EpisodeLine()
        {
            Assert.Equal("S1:E2 Pilot", PlayerText.EpisodeLine(new Video("i", 1, 2, "Pilot", null, null, null)));
            Assert.Equal("E2 Pilot", PlayerText.EpisodeLine(new Video("i", null, 2, "Pilot", null, null, null)));
            Assert.Equal("Pilot", PlayerText.EpisodeLine(new Video("i", 1, null, "Pilot", null, null, null)));
            Assert.Equal("S1:E2", PlayerText.EpisodeLine(new Video("i", 1, 2, "", null, null, null)));
            Assert.Equal("S1:E2", PlayerText.EpisodeLine(new Video("i", 1, 2, null, null, null, null)));
        }

        [Fact]
        public void VersionLabel()
        {
            Assert.Equal("4K · HDR · 5 GB", PlayerText.VersionLabel(" 4K\nHDR\r\n5 GB \n"));
            Assert.Equal("one", PlayerText.VersionLabel("one")); Assert.Equal("", PlayerText.VersionLabel(null));
        }

        [Fact]
        public void LanguageNames()
        {
            Assert.Equal("English", Languages.Name("en")); Assert.Equal("English", Languages.Name("ENG"));
            Assert.Equal("French", Languages.Name("fre")); Assert.Equal("French", Languages.Name("fra"));
            Assert.Equal("Portuguese", Languages.Name("pt_BR")); Assert.Equal("English", Languages.Name("en-US"));
            Assert.Equal("Unknown", Languages.Name("und")); Assert.Equal("Chinese", Languages.Name("zho"));
            Assert.Equal("Track 3", Languages.Name(null, 3)); Assert.Equal("Track 1", Languages.Name(""));
            Assert.Equal("XYZ", Languages.Name("xyz")); Assert.Equal("Klingon", Languages.Name("Klingon"));
        }

        static SubtitleItem Sub(string id, string url, string lang) => new SubtitleItem(id, url, lang);

        [Fact]
        public void AudioEntriesAndDuplicates()
        {
            Assert.Empty(TrackMenu.Audio(new TrackInfo[0]));
            var a = TrackMenu.Audio(new[] { new TrackInfo(0, "eng"), new TrackInfo(1, "ita"), new TrackInfo(2, "en"), new TrackInfo(5, null) });
            Assert.Equal(new[] { "English", "Italian", "English 2", "Track 4" }, a.Select(x => x.Label));
            Assert.Equal(5, a[3].Index); Assert.Equal(TrackKind.Audio, a[0].Kind);
        }

        [Fact]
        public void SubtitleEntries()
        {
            var s = TrackMenu.Subtitles(new[] { new TrackInfo(0, "eng") },
                new[] { Sub("a", "http://x/1", "eng"), Sub("error.x", "http://x/2", "eng"), Sub("b", "", "ita"), Sub("c", "http://x/3", "ita"), Sub("d", "http://x/4", "ita") });
            Assert.Equal(5, s.Count);
            Assert.Equal("Off", s[0].Label); Assert.Equal(TrackKind.Off, s[0].Kind); Assert.Equal(-1, s[0].Index);
            Assert.Equal("English", s[1].Label); Assert.Equal(TrackKind.Embedded, s[1].Kind);
            Assert.Equal("English (external)", s[2].Label); Assert.Equal(TrackKind.External, s[2].Kind); Assert.Equal(0, s[2].Index);
            Assert.Equal("Italian (external)", s[3].Label); Assert.Equal(3, s[3].Index);
            Assert.Equal("Italian (external) 2", s[4].Label); Assert.Equal(4, s[4].Index);
        }

        [Fact]
        public void SubtitleOffOnly() { Assert.Single(TrackMenu.Subtitles(null, null)); }
    }
}
