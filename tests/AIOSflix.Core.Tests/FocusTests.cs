using AIOSflix.Core.Focus;
using Xunit;

public class FocusTests
{
    static readonly Direction[] All = { Direction.Up, Direction.Down, Direction.Left, Direction.Right };

    [Fact]
    public void VerticalListMovesAndClamps()
    {
        var v = new VerticalList(3);
        Assert.False(v.Move(Direction.Up)); Assert.Equal(0, v.Index);
        Assert.False(v.Move(Direction.Left)); Assert.False(v.Move(Direction.Right));
        Assert.True(v.Move(Direction.Down)); Assert.True(v.Move(Direction.Down)); Assert.Equal(2, v.Index);
        Assert.False(v.Move(Direction.Down)); Assert.Equal(2, v.Index);
        Assert.True(v.Move(Direction.Up)); Assert.Equal(1, v.Index);
    }

    [Fact]
    public void EmptyListsNeverMove()
    {
        var v = new VerticalList(0); var h = new HorizontalRow(0);
        foreach (var d in All) { Assert.False(v.Move(d)); Assert.False(h.Move(d)); }
        var r = new RowsOfRows(new int[0], new TopBar(4));
        foreach (var d in All) Assert.False(r.Move(d));
    }

    [Fact]
    public void HorizontalRowMovesAndClamps()
    {
        var h = new HorizontalRow(2);
        Assert.False(h.Move(Direction.Left));
        Assert.False(h.Move(Direction.Up)); Assert.False(h.Move(Direction.Down));
        Assert.True(h.Move(Direction.Right)); Assert.Equal(1, h.Index);
        Assert.False(h.Move(Direction.Right));
        Assert.True(h.Move(Direction.Left)); Assert.Equal(0, h.Index);
    }

    [Fact]
    public void RowsRememberColumnPerRow()
    {
        var r = new RowsOfRows(new[] { 5, 2, 5 });
        r.Move(Direction.Right); r.Move(Direction.Right); r.Move(Direction.Right); // row0 col3
        Assert.True(r.Move(Direction.Down));
        Assert.Equal(0, r.Column);                       // row1 untouched
        r.Move(Direction.Right);
        Assert.False(r.Move(Direction.Right));           // edge of 2-item row
        Assert.Equal(1, r.Column);
        r.Move(Direction.Down); Assert.Equal(0, r.Column);
        r.Move(Direction.Up); r.Move(Direction.Up);
        Assert.Equal(0, r.Row); Assert.Equal(3, r.Column);
        Assert.True(r.Move(Direction.Left)); Assert.Equal(2, r.Column);
    }

    [Fact]
    public void RowsClampBottomAndLeftEdges()
    {
        var r = new RowsOfRows(new[] { 2, 2 });
        Assert.False(r.Move(Direction.Left));
        Assert.False(r.Move(Direction.Up));              // no TopBar
        Assert.True(r.Move(Direction.Down));
        Assert.False(r.Move(Direction.Down)); Assert.Equal(1, r.Row);
    }

    [Fact]
    public void UpFromRowZeroEntersTopBarAndDownReturns()
    {
        var r = new RowsOfRows(new[] { 4, 4 }, new TopBar(5));
        r.Move(Direction.Down); r.Move(Direction.Right); r.Move(Direction.Right);
        r.Move(Direction.Up);
        Assert.False(r.InTopBar);
        Assert.True(r.Move(Direction.Up)); Assert.True(r.InTopBar);
        Assert.False(r.Move(Direction.Up));              // nothing above the bar
        Assert.True(r.Move(Direction.Right)); Assert.Equal(1, r.TopBar.Index);
        Assert.True(r.Move(Direction.Down));
        Assert.False(r.InTopBar); Assert.Equal(0, r.Row);
        r.Move(Direction.Down); Assert.Equal(2, r.Column);
    }

    [Fact]
    public void EnterTopBarThenDownReturnsToSameRowAndColumn()
    {
        var r = new RowsOfRows(new[] { 4, 4 }, new TopBar(5));
        r.Move(Direction.Down); r.Move(Direction.Right);
        r.EnterTopBar();
        Assert.True(r.InTopBar);
        Assert.True(r.Move(Direction.Down));
        Assert.False(r.InTopBar); Assert.Equal(1, r.Row); Assert.Equal(1, r.Column);
    }

    [Fact]
    public void TopBarTabsClampAndHideFourth()
    {
        var t = new TopBar(5);
        Assert.False(t.Move(Direction.Left));
        Assert.False(t.Move(Direction.Up)); Assert.False(t.Move(Direction.Down));
        for (int i = 0; i < 4; i++) Assert.True(t.Move(Direction.Right));
        Assert.False(t.Move(Direction.Right)); Assert.Equal(4, t.Index);

        t = new TopBar(5) { HideableVisible = false };
        t.Move(Direction.Right); t.Move(Direction.Right);
        Assert.Equal(2, t.Index);
        Assert.True(t.Move(Direction.Right)); Assert.Equal(4, t.Index); // skips tab 3
        Assert.True(t.Move(Direction.Left)); Assert.Equal(2, t.Index);
    }

    [Fact]
    public void HidingFocusedTabMovesLeft()
    {
        var t = new TopBar(5);
        for (int i = 0; i < 3; i++) t.Move(Direction.Right);
        t.HideableVisible = false;
        Assert.Equal(2, t.Index);
    }

    [Fact]
    public void KeyMapNames()
    {
        Assert.Equal(KeyAction.Up, KeyMap.Map("Up"));
        Assert.Equal(KeyAction.Down, KeyMap.Map("Down"));
        Assert.Equal(KeyAction.Left, KeyMap.Map("Left"));
        Assert.Equal(KeyAction.Right, KeyMap.Map("Right"));
        Assert.Equal(KeyAction.Select, KeyMap.Map("Return"));
        Assert.Equal(KeyAction.Back, KeyMap.Map("XF86Back"));
        Assert.Equal(KeyAction.Back, KeyMap.Map("Escape"));
        Assert.Equal(KeyAction.ToggleFps, KeyMap.Map("Red"));
        Assert.Equal(KeyAction.Capture, KeyMap.Map("Green"));
        Assert.Equal(KeyAction.Capture, KeyMap.Map("2"));
        Assert.Equal(KeyAction.None, KeyMap.Map("x"));
        Assert.Equal(KeyAction.None, KeyMap.Map(null));
    }

    [Fact]
    public void CaptureNameFirstFree()
    {
        var taken = new System.Collections.Generic.HashSet<string> { "home-1.png", "home-2.png", "home-4.png" };
        Assert.Equal("home-3.png", AIOSflix.Core.CaptureName.Next("home", taken.Contains));
        Assert.Equal("picker-1.png", AIOSflix.Core.CaptureName.Next("picker", taken.Contains));
    }
}
