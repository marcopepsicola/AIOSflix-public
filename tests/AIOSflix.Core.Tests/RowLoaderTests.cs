using AIOSflix.Core.Focus;
using AIOSflix.Core.Home;
using Xunit;

public class RowLoaderTests
{
    [Fact]
    public void FirstPageWindowIsFocusRowPlusMinusTwo()
    {
        var l = new RowLoader(10);
        for (int r = 0; r < 10; r++) Assert.Equal(r <= 2, l.ShouldLoadFirst(r, 0));
        Assert.True(l.ShouldLoadFirst(3, 5));
        Assert.False(l.ShouldLoadFirst(2, 5));
    }

    [Fact]
    public void FirstPageNotAskedTwiceOnceLoadingOrLoaded()
    {
        var l = new RowLoader(3);
        l.Begin(0);
        Assert.False(l.ShouldLoadFirst(0, 0));
        l.Complete(0, 100, 100);
        Assert.False(l.ShouldLoadFirst(0, 0));
    }

    [Fact]
    public void FailedFirstPageIsAskedAgain()
    {
        var l = new RowLoader(3);
        l.Begin(0);
        l.Fail(0);
        Assert.True(l.ShouldLoadFirst(0, 0));
    }

    [Fact]
    public void NextPageAskedWhenFewerThanTenAfterFocus()
    {
        var l = new RowLoader(1);
        l.Begin(0);
        l.Complete(0, 100, 100);
        Assert.False(l.ShouldLoadNext(0, 89)); // 100-1-89 = 10
        Assert.True(l.ShouldLoadNext(0, 90));  // 9 left
        l.Begin(0);
        Assert.False(l.ShouldLoadNext(0, 99)); // loading
    }

    [Fact]
    public void NextSkipAdvancesByHundred()
    {
        var l = new RowLoader(1);
        Assert.Equal(0, l.Begin(0));
        l.Complete(0, 100, 100);
        Assert.Equal(100, l.Begin(0));
        l.Complete(0, 100, 200);
        Assert.Equal(200, l.Begin(0));
    }

    [Fact]
    public void ShortPageExhaustsTheRow()
    {
        var l = new RowLoader(1);
        l.Begin(0);
        l.Complete(0, 40, 40);
        Assert.True(l.IsExhausted(0));
        Assert.False(l.ShouldLoadNext(0, 39));
    }

    [Fact]
    public void UnpagedRowAndStaticRowNeverAskNext()
    {
        var l = new RowLoader(2);
        l.Begin(0);
        l.Complete(0, 100, 10, paged: false); // Top 10
        Assert.False(l.ShouldLoadNext(0, 9));
        l.MarkStatic(1, 5);
        Assert.False(l.ShouldLoadNext(1, 4));
        Assert.False(l.ShouldLoadFirst(1, 1));
    }

    [Fact]
    public void RowGrowthKeepsFocusPosition()
    {
        var r = new RowsOfRows(new[] { 100, 100, 3 });
        for (int i = 0; i < 95; i++) r.Move(Direction.Right);
        r.Move(Direction.Down);
        r.Move(Direction.Right);
        r.Move(Direction.Up);
        Assert.Equal(95, r.Column);
        r.SetRowLength(0, 200);
        Assert.Equal(0, r.Row);
        Assert.Equal(95, r.Column);
        Assert.True(r.Move(Direction.Right));
        Assert.Equal(96, r.Column);
        r.Move(Direction.Down);
        Assert.Equal(1, r.Column); // other rows keep their columns
    }
}
