using System.Collections.Generic;
using AIOSflix.Core.Data;
using AIOSflix.Core.Home;
using Xunit;

public class HomeTests
{
    static MetaPreview Meta(string[] genres, string release, string runtime, string imdb)
    {
        return new MetaPreview("id", "movie", "Name", null, null, null, null, genres, imdb, release, runtime, null);
    }

    static CatalogDef Cat(string type, string name) { return new CatalogDef(type, "id", name, new List<CatalogExtra>()); }

    [Fact]
    public void MetaLineJoinsNonEmptyParts()
    {
        var m = Meta(new[] { "Drama", "Crime" }, "2025", "2h 10m", "8.1");
        Assert.Equal("Drama \u2022 2025 \u2022 2h 10m \u2022 IMDb 8.1", HomeText.MetaLine(m));
    }

    [Fact]
    public void MetaLineSkipsMissingParts()
    {
        Assert.Equal("2025", HomeText.MetaLine(Meta(null, "2025", "", null)));
        Assert.Equal("Drama \u2022 IMDb 7", HomeText.MetaLine(Meta(new[] { "Drama" }, null, null, "7")));
        Assert.Equal("", HomeText.MetaLine(Meta(new string[0], " ", null, "")));
    }

    [Fact]
    public void FourthTabFromTypeOrNull()
    {
        Assert.Equal("Anime", HomeText.FourthTabLabel(new[] { Cat("movie", "A"), Cat("ANIME", "B") }));
        Assert.Equal("Live TV", HomeText.FourthTabLabel(new[] { Cat("tv", "A") }));
        Assert.Equal("Channels", HomeText.FourthTabLabel(new[] { Cat("Channel", "A") }));
        Assert.Equal("Podcast", HomeText.FourthTabLabel(new[] { Cat("series", "A"), Cat("podcast", "B") }));
        Assert.Equal("Radio Shows", HomeText.FourthTabLabel(new[] { Cat("radio_shows", "A") }));
        Assert.Null(HomeText.FourthTabLabel(new[] { Cat("movie", "A"), Cat("series", "B") }));
        Assert.Null(HomeText.FourthTabLabel(new CatalogDef[0]));
    }

    [Fact]
    public void FourthTabFallsBackToAnimeInName()
    {
        Assert.Equal("Anime", HomeText.FourthTabLabel(new[] { Cat("movie", "Top ANIME this week"), Cat("series", "B") }));
        Assert.Equal("Podcast", HomeText.FourthTabLabel(new[] { Cat("movie", "Anime"), Cat("podcast", "B") }));
    }

    static MetaPreview Badged(string type, string[] badges, string quote, int rank)
    {
        return new MetaPreview("id", type, "Name", null, null, null, null, null, null, null, null, null, badges, quote, rank);
    }

    [Fact]
    public void RankTextByType()
    {
        Assert.Equal("#3 in TV Shows", HomeBadges.RankText(Badged("series", null, null, 3)));
        Assert.Equal("#10 in Movies", HomeBadges.RankText(Badged("movie", null, null, 10)));
        Assert.Null(HomeBadges.RankText(Badged("series", null, null, 0)));
        Assert.Null(HomeBadges.RankText(Badged("series", null, null, 11)));
        Assert.Null(HomeBadges.RankText(Badged("channel", null, null, 2)));
    }

    [Fact]
    public void PillsOrderAndCap()
    {
        var p = HomeBadges.Pills(Badged("series", new[] { "New Season" }, "\"Tender\" - Le Parisien", 2));
        Assert.Equal(2, p.Count);
        Assert.Equal("New Season", p[0].Text);
        Assert.Equal("#2 in TV Shows", p[1].Text);
        Assert.False(p[1].IsQuote);
        var q = HomeBadges.Pills(Badged("movie", new[] { " ", "Recently Added" }, "\"Fine\" - Vox", 0));
        Assert.Equal(2, q.Count);
        Assert.True(q[1].IsQuote);
        Assert.Empty(HomeBadges.Pills(Badged("movie", null, null, 0)));
        Assert.Equal(2, HomeBadges.Pills(Badged("series", new[] { "A", "B", "C" }, null, 1)).Count);
    }

    [Fact]
    public void Top10ByCatalogName()
    {
        Assert.True(HomeBadges.IsTop10(Cat("series", "Top 10 TV Shows Today")));
        Assert.True(HomeBadges.IsTop10(Cat("movie", "top10 movies")));
        Assert.False(HomeBadges.IsTop10(Cat("movie", "Trending Now")));
        Assert.False(HomeBadges.IsTop10(null));
    }
}
