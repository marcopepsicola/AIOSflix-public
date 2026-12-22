using AIOSflix.Core.Data;
using AIOSflix.Core.Title;
using Xunit;

namespace AIOSflix.Core.Tests
{
    public class TitleTextTests
    {
        static Video V(int? s, int? e) => new Video("v", s, e, null, null, null, null);

        [Fact]
        public void PlayLabel_Movie()
        {
            Assert.Equal("Play", TitleText.PlayLabel("movie", null, 0));
            Assert.Equal("Resume", TitleText.PlayLabel("movie", null, 5000));
        }

        [Fact]
        public void PlayLabel_Series()
        {
            Assert.Equal("Play", TitleText.PlayLabel("series", null, 0));
            Assert.Equal("Play Episode 3", TitleText.PlayLabel("series", V(1, 3), 0));
            Assert.Equal("Resume Episode 3", TitleText.PlayLabel("series", V(null, 3), 9));
            Assert.Equal("Play S2:E4", TitleText.PlayLabel("series", V(2, 4), 0));
            Assert.Equal("Resume S2:E4", TitleText.PlayLabel("series", V(2, 4), 9));
            Assert.Equal("Resume", TitleText.PlayLabel("series", V(2, null), 9));
        }
    }
}
