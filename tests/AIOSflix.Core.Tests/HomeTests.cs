using System.Collections.Generic;
using System.Linq;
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

    static CatalogDef C(string type, string id, string name, bool req = false, bool disc = false)
    {
        return new CatalogDef(type, id, name, req ? new[] { new CatalogExtra("search", true, null) } : new CatalogExtra[0], disc);
    }

    static readonly CatalogDef[] Mixed =
    {
        C("movie", "m1", "Movies One"), C("series", "s1", "Shows One"), C("movie", "m2", "Movies Two"),
        C("series", "s2", "Shows Two"), C("movie", "m3", "Top 10 Movies"), C("series", "s3", "Trending Shows"),
    };

    static string[] Ids(PagePlan p) { return p.Rows.Select(r => r.Catalog == null ? r.Title : r.Catalog.Id).ToArray(); }

    [Fact]
    public void PagesFilterByType()
    {
        Assert.All(PageMap.Build(PageKind.Shows, Mixed, true, true, null).Rows, r => Assert.Equal("series", r.Catalog.Type));
        Assert.All(PageMap.Build(PageKind.Movies, Mixed, false, false, null).Rows, r => Assert.Equal("movie", r.Catalog.Type));
        var home = PageMap.Build(PageKind.Home, new[] { C("movie", "m", "M"), C("channel", "c", "C"), C("series", "s", "S") }, false, false, null);
        Assert.Equal(new[] { "m", "s" }, Ids(home));
    }

    [Fact]
    public void RequiredExtraCatalogIsNeverARow()
    {
        var p = PageMap.Build(PageKind.Home, new[] { C("movie", "a", "A"), C("movie", "b", "B", req: true) }, false, false, null);
        Assert.Equal(new[] { "a" }, Ids(p));
    }

    [Fact]
    public void EmptyRowsAreDropped()
    {
        var p = PageMap.Build(PageKind.Home, Mixed, true, false, null).WithoutEmpty(c => c.Id == "m2" || c.Id == "m1");
        Assert.DoesNotContain("m2", Ids(p));
        Assert.Equal("Continue Watching", p.Rows[0].Title);
        Assert.Equal("s1", p.BillboardSource.Id);
        Assert.Equal(RowRole.Top10, p.Rows[2].Role);
    }

    [Fact]
    public void Top10IsThird()
    {
        var p = PageMap.Build(PageKind.Movies, Mixed, false, false, null);
        Assert.Equal(new[] { "m1", "m2", "m3" }, Ids(p));
        Assert.Equal(RowRole.Top10, p.Rows[2].Role);
        var h = PageMap.Build(PageKind.Shows, Mixed, false, false, null);
        Assert.Equal(new[] { "s1", "s2", "s3" }, Ids(h));
        Assert.Equal("s3", h.Rows[2].Catalog.Id);
        var few = PageMap.Build(PageKind.Home, new[] { C("movie", "a", "A"), C("movie", "t", "Popular") }, false, false, null);
        Assert.Equal(RowRole.Top10, few.Rows[1].Role);
        var none = PageMap.Build(PageKind.Home, new[] { C("movie", "a", "A") }, false, false, null);
        Assert.DoesNotContain(none.Rows, r => r.Role == RowRole.Top10);
    }

    [Fact]
    public void Top10OnHomeIsFirstMatchOfEitherTypeAtThirdPlace()
    {
        var p = PageMap.Build(PageKind.Home, Mixed, true, true, null);
        Assert.Equal(new[] { "Continue Watching", "Next Up", "m3", "m1", "s1", "m2", "s2", "s3" }, Ids(p));
        Assert.Equal(RowRole.Top10, p.Rows[2].Role);
    }

    [Fact]
    public void WatchRowsFirstOnHomeOnly()
    {
        var home = PageMap.Build(PageKind.Home, Mixed, true, true, null);
        Assert.Equal(RowRole.ContinueWatching, home.Rows[0].Role);
        Assert.Equal(RowRole.NextUp, home.Rows[1].Role);
        Assert.Null(home.Rows[0].Catalog);
        Assert.Equal("m3", home.BillboardSource.Id); // first non-watch row; the Top 10 row sits third
        Assert.Equal("m1", PageMap.Build(PageKind.Home, Mixed, false, false, null).BillboardSource.Id);
        Assert.DoesNotContain(PageMap.Build(PageKind.Shows, Mixed, true, true, null).Rows, r => r.Catalog == null);
        Assert.DoesNotContain(PageMap.Build(PageKind.Movies, Mixed, true, true, null).Rows, r => r.Catalog == null);
        Assert.Equal("s1", PageMap.Build(PageKind.Shows, Mixed, true, true, null).BillboardSource.Id);
        Assert.Null(PageMap.Build(PageKind.Shows, new CatalogDef[0], true, true, null).BillboardSource);
    }

    [Fact]
    public void OverrideWinsWhenEligible()
    {
        var p = PageMap.Build(PageKind.Shows, Mixed, false, false, new CatalogOverrides("s1"));
        Assert.Equal(RowRole.Top10, p.Rows.Single(r => r.Catalog.Id == "s1").Role);
        Assert.Equal(RowRole.Row, p.Rows.Single(r => r.Catalog.Id == "s3").Role);
        var bad = PageMap.Build(PageKind.Shows, Mixed, false, false, new CatalogOverrides("m1"));
        Assert.Equal(RowRole.Top10, bad.Rows.Single(r => r.Catalog.Id == "s3").Role);
    }

    [Fact]
    public void OnlyOnDiscoverIsOffHomeOnly()
    {
        var cats = new[] { C("movie", "a", "A"), C("movie", "d", "D", disc: true) };
        Assert.Equal(new[] { "a" }, Ids(PageMap.Build(PageKind.Home, cats, false, false, null)));
        Assert.Equal(new[] { "a", "d" }, Ids(PageMap.Build(PageKind.Movies, cats, false, false, null)));
    }

    [Fact]
    public void ManifestParsesOnlyOnDiscover()
    {
        var c = AioJson.Catalogs(Newtonsoft.Json.Linq.JToken.Parse("[{\"type\":\"movie\",\"id\":\"x\",\"onlyOnDiscover\":true},{\"type\":\"movie\",\"id\":\"y\"}]"));
        Assert.True(c[0].OnlyOnDiscover);
        Assert.False(c[1].OnlyOnDiscover);
    }

    [Fact]
    public void RankPillIsIndexPlusOne()
    {
        Assert.Equal("#1 in TV Shows", HomeBadges.RankPill(0, "series").Text);
        Assert.Equal("#10 in Movies", HomeBadges.RankPill(9, "movie").Text);
        Assert.Null(HomeBadges.RankPill(10, "movie"));
    }

    static MetaDetail Detail(string type, params Video[] v) { return new MetaDetail(new MetaPreview("id", type, "N", null, null, null, null, null, null, null, null, null), v); }
    static Video V(int s, int e, string d) { return new Video("v" + s + e, s, e, "t", d, null, null); }
    static readonly System.DateTime Now = new System.DateTime(2026, 6, 30);

    [Fact]
    public void DateBadgeRules()
    {
        Assert.Equal("New Season", HomeBadges.DateBadge(Detail("series", V(1, 1, "2020-01-01T00:00:00Z"), V(2, 1, "2026-06-10T00:00:00Z")), Now));
        Assert.Equal("Recently Added", HomeBadges.DateBadge(Detail("series", V(1, 1, "2020-01-01T00:00:00Z"), V(1, 2, "2026-06-20T00:00:00Z")), Now));
        Assert.Equal("Recently Added", HomeBadges.DateBadge(Detail("movie", V(1, 1, "2026-06-29T00:00:00Z")), Now));
        Assert.Null(HomeBadges.DateBadge(Detail("series", V(2, 1, "2026-04-01T00:00:00Z")), Now));
        Assert.Null(HomeBadges.DateBadge(Detail("movie", V(1, 1, "2026-08-01T00:00:00Z")), Now));
        Assert.Null(HomeBadges.DateBadge(Detail("movie"), Now));
    }

    static CatalogDef CatId(string type, string id, string name) { return new CatalogDef(type, id, name, new List<CatalogExtra>()); }

    [Fact]
    public void WithoutEmpty_EmptyTop10_HandsRoleToNextMatch_InThirdSlot()
    {
        var cats = new[] { CatId("movie", "a", "Action"), CatId("movie", "t", "Top 10 Movies"), CatId("series", "b", "Drama"), CatId("series", "p", "Popular Shows") };
        var plan = PageMap.Build(PageKind.Home, cats, true, true, null).WithoutEmpty(c => c.Id == "t");
        Assert.Equal(RowRole.Top10, plan.Rows[PageMap.Top10Slot].Role);
        Assert.Equal("p", plan.Rows[PageMap.Top10Slot].Catalog.Id);
        Assert.Single(plan.Rows, r => r.Role == RowRole.Top10);
    }

    [Fact]
    public void WithoutEmpty_EmptyTop10_NextMatchMustBePageType()
    {
        var cats = new[] { CatId("series", "t", "Trending Shows"), CatId("movie", "p", "Popular Movies"), CatId("series", "d", "Drama") };
        var plan = PageMap.Build(PageKind.Shows, cats, false, false, null).WithoutEmpty(c => c.Id == "t");
        Assert.DoesNotContain(plan.Rows, r => r.Role == RowRole.Top10);
        Assert.DoesNotContain(plan.Rows, r => r.Catalog?.Id == "p");
    }

    [Fact]
    public void WithoutEmpty_EmptyTop10_NoMatchLeft_DropsRole()
    {
        var cats = new[] { CatId("movie", "t", "Top 10"), CatId("movie", "p", "Popular"), CatId("movie", "a", "Action") };
        var plan = PageMap.Build(PageKind.Movies, cats, false, false, null).WithoutEmpty(c => c.Id != "a");
        Assert.DoesNotContain(plan.Rows, r => r.Role == RowRole.Top10);
        Assert.Equal("a", Assert.Single(plan.Rows).Catalog.Id);
    }

    [Fact]
    public void WithoutEmpty_EmptyOverrideTop10_NoReplacement()
    {
        var cats = new[] { CatId("movie", "a", "Action"), CatId("movie", "o", "My Pick"), CatId("movie", "p", "Popular") };
        var plan = PageMap.Build(PageKind.Movies, cats, false, false, new CatalogOverrides("o"));
        Assert.True(plan.Top10FromOverride);
        var after = plan.WithoutEmpty(c => c.Id == "o");
        Assert.DoesNotContain(after.Rows, r => r.Role == RowRole.Top10);
        Assert.Equal(new[] { "a", "p" }, after.Rows.Select(r => r.Catalog.Id));
    }

    [Fact]
    public void WithoutEmpty_NonEmptyTop10_Unchanged()
    {
        var cats = new[] { CatId("movie", "a", "Action"), CatId("movie", "b", "B"), CatId("movie", "t", "Trending"), CatId("movie", "p", "Popular") };
        var plan = PageMap.Build(PageKind.Movies, cats, false, false, null).WithoutEmpty(c => false);
        Assert.Equal("t", plan.Rows[PageMap.Top10Slot].Catalog.Id);
        Assert.Equal(RowRole.Row, plan.Rows.Single(r => r.Catalog.Id == "p").Role);
    }
}
