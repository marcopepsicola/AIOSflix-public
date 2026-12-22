using System;
using AIOSflix.Core.Focus;
using AIOSflix.Core.Home;
using AIOSflix.Core.Playback;
using Xunit;

public class StartupTimingTests
{
    [Fact]
    public void LineHasIsoDateMsModeAndCache()
    {
        var d = new DateTime(2026, 12, 22, 10, 11, 12);
        Assert.Equal("2026-12-22T10:11:12 4123 ms live hit", StartupTiming.FormatLine(d, 4123, false, true));
        Assert.Equal("2026-12-22T10:11:12 87 ms demo miss", StartupTiming.FormatLine(d, 87, true, false));
        Assert.Equal(StartupTiming.FormatLine(d, 5, false, false), new StartupTiming(d, 5, false, false).Line());
    }

    [Fact]
    public void RemapKeepsColumnsWithTheirRowsAndClamps()
    {
        var r = new RowsOfRows(new[] { 5, 8, 6 });
        r.Move(Direction.Down); r.Move(Direction.Right); r.Move(Direction.Right); r.Move(Direction.Right);
        // a watch row is inserted in front: the old row 1 is now row 2, its column stays 3, the focus follows it
        r.Remap(new[] { 4, 5, 8, 6 }, new[] { -1, 0, 1, 2 }, 2);
        Assert.Equal(2, r.Row);
        Assert.Equal(3, r.Column);
        r.Remap(new[] { 8, 6 }, new[] { 2, 3 }, 0);
        Assert.Equal(0, r.Row);
        Assert.Equal(3, r.Column);
        r.Remap(new[] { 2 }, new[] { 0 }, 5);
        Assert.Equal(0, r.Row);
        Assert.Equal(1, r.Column);
    }

    [Fact]
    public void RowLoaderCopyRowCarriesTheState()
    {
        var a = new RowLoader(3);
        a.Begin(2);
        a.Complete(2, 100, 100);
        var b = new RowLoader(2);
        b.CopyRow(0, a, 2);
        Assert.Equal(100, b.LoadedCount(0));
        Assert.Equal(RowLoader.PageSize, b.NextSkip(0));
        Assert.False(b.ShouldLoadFirst(0, 0));
    }
}
