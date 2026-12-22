using System.Collections.Generic;
using AIOSflix.Core.Auth;
using AIOSflix.Core.Data;
using AIOSflix.Core.Focus;
using Xunit;

public class AuthTests
{
    class MemStore : ISecureStore
    {
        public Dictionary<string, string> D = new Dictionary<string, string>();
        public string Get(string k) { return D.TryGetValue(k, out var v) ? v : null; }
        public void Set(string k, string v) { D[k] = v; }
        public void Remove(string k) { D.Remove(k); }
    }

    static void Go(OnScreenKeyboard kb, params Direction[] ds) { foreach (var d in ds) kb.Move(d); }

    [Fact]
    public void KeyboardStartsOnSpaceAndLaysOutSixColumns()
    {
        var kb = new OnScreenKeyboard();
        Assert.Equal("space", kb.Focused.Label);
        Assert.Equal(8, kb.Rows);
        Assert.Equal(45, kb.Keys.Count);
        Assert.Equal("abc", kb.Keys[1].Label);
        Assert.Equal("a", kb.Keys[3].Label);
        Assert.Equal("@", kb.Keys[44].Label);
    }

    [Fact]
    public void KeyboardMovesAndClamps()
    {
        var kb = new OnScreenKeyboard();
        Assert.False(kb.Move(Direction.Up));
        Assert.False(kb.Move(Direction.Left));
        Assert.True(kb.Move(Direction.Right));          // space spans 2 cols -> shift
        Assert.True(kb.Focused.IsShift);
        Assert.True(kb.Move(Direction.Right));          // -> backspace
        Assert.True(kb.Focused.IsBackspace);
        Assert.False(kb.Move(Direction.Right));
        Assert.True(kb.Move(Direction.Down));           // col 4 -> "e"
        Assert.Equal("e", kb.Focused.Label);
        Go(kb, Direction.Right);
        Assert.Equal("f", kb.Focused.Label);
        Assert.False(kb.Move(Direction.Right));
        Assert.True(kb.Move(Direction.Left));
        Assert.Equal("e", kb.Focused.Label);
    }

    [Fact]
    public void KeyboardKeepsColumnAndStopsAtBottomEdge()
    {
        var kb = new OnScreenKeyboard();
        Go(kb, Direction.Right, Direction.Right, Direction.Down);   // "e" (row1 col4)
        Go(kb, Direction.Down, Direction.Down, Direction.Down, Direction.Down); // row5 col4 = idx 28
        Assert.Equal("2", kb.Focused.Label);
        Go(kb, Direction.Down);                                     // row6 col4 = idx 34
        Assert.Equal("8", kb.Focused.Label);
        Assert.True(kb.Move(Direction.Down));                       // row7: idx 40 -> "_"
        Assert.Equal("_", kb.Focused.Label);
        Assert.False(kb.Move(Direction.Down));
        Go(kb, Direction.Up, Direction.Up, Direction.Up, Direction.Up, Direction.Up, Direction.Up, Direction.Up);
        Assert.True(kb.Focused.IsBackspace);                        // column 4 under the backspace span
        Go(kb, Direction.Down);
        Assert.Equal("e", kb.Focused.Label);                        // preferred column kept
    }

    [Fact]
    public void ShortLastRowHasNoKeyBelow()
    {
        var kb = new OnScreenKeyboard();
        Go(kb, Direction.Right, Direction.Right, Direction.Down, Direction.Right); // row1 col5 "f"
        for (int i = 0; i < 6; i++) kb.Move(Direction.Down);
        Assert.Equal("@", kb.Focused.Label);                        // row7 has 6 keys (idx 36..41)
        Assert.False(kb.Move(Direction.Down));
    }

    [Fact]
    public void PressEditsTargetAndBackspaceRemoves()
    {
        var f = new TextBuffer("x");
        var kb = new OnScreenKeyboard(f);
        Assert.True(kb.Press());                 // space
        Assert.Equal("x ", f.Text);
        Go(kb, Direction.Right, Direction.Right); // backspace
        kb.Press();
        Assert.Equal("x", f.Text);
        kb.Press(); kb.Press();                  // extra backspace on empty is a no-op
        Assert.Equal("", f.Text);
        Go(kb, Direction.Down);                  // "e"
        kb.Press();
        Assert.Equal("e", f.Text);
    }

    [Theory]
    [InlineData("https://aio.example.com", "https://aio.example.com/")]
    [InlineData("aio.example.com", "https://aio.example.com/")]
    [InlineData("https://aio.example.com/jellyfin", "https://aio.example.com/")]
    [InlineData("https://aio.example.com/jellyfin/", "https://aio.example.com/")]
    [InlineData("  https://aio.example.com/stremio/u/p/manifest.json ", "https://aio.example.com/")]
    [InlineData("https://aio.example.com/configure", "https://aio.example.com/")]
    [InlineData("http://192.168.1.20:3000/api/v1/status", "http://192.168.1.20:3000/")]
    [InlineData("https://host.example.com/aio/jellyfin", "https://host.example.com/aio/")]
    public void ServerAddressKeepsOnlyTheRoot(string typed, string expected)
    {
        Assert.Equal(expected, ServerAddress.Parse(typed).ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ftp://aio.example.com")]
    public void ServerAddressRejectsNonAddresses(string typed)
    {
        Assert.Null(ServerAddress.Parse(typed));
    }

    [Fact]
    public void ShiftTogglesCapsAndTypesUpperCase()
    {
        var f = new TextBuffer("");
        var kb = new OnScreenKeyboard(f);
        Go(kb, Direction.Right);                 // shift
        kb.Press();
        Assert.True(kb.Caps);
        Assert.Equal("ABC", kb.Display(kb.Focused));
        Go(kb, Direction.Right, Direction.Down); // "e"
        Assert.Equal("E", kb.Display(kb.Focused));
        kb.Press();
        Assert.Equal("E", f.Text);
        Go(kb, Direction.Up, Direction.Left);    // back to shift, off again
        kb.Press();
        Go(kb, Direction.Right, Direction.Down);
        kb.Press();
        Assert.Equal("Ee", f.Text);
    }

    [Fact]
    public void PressWithoutTargetIsNoOp()
    {
        Assert.False(new OnScreenKeyboard().Press());
    }

    [Fact]
    public void TextFieldCapsLength()
    {
        var f = new TextBuffer(new string('a', TextBuffer.MaxLength));
        f.Append("b");
        Assert.Equal(TextBuffer.MaxLength, f.Text.Length);
    }

    [Fact]
    public void MaskingHidesCharacters()
    {
        Assert.Equal("*****", Masking.Display("pa$$w", true));
        Assert.DoesNotContain("pa", Masking.Display("pa$$w", true));
        Assert.Equal("pa$$w", Masking.Display("pa$$w", false));
        Assert.Equal("", Masking.Display(null, true));
    }

    [Fact]
    public void StartupRouteNeedsCookieAndServer()
    {
        var s = new MemStore();
        Assert.Equal(StartRoute.SignIn, StartupRoute.Choose(s));
        s.Set(StoreKeys.Cookie, "aiostreams.config-session=abc");
        Assert.Equal(StartRoute.SignIn, StartupRoute.Choose(s));
        s.Set(StoreKeys.Server, "https://aio.example.com");
        Assert.Equal(StartRoute.Profiles, StartupRoute.Choose(s));
        s.Remove(StoreKeys.Cookie);
        Assert.Equal(StartRoute.SignIn, StartupRoute.Choose(s));
    }

    static ConfigProfile P(string id, string label, string alias = null) =>
        new ConfigProfile(id, "u-" + id, label, alias, false, null, null, null);

    [Fact]
    public void ProfileListKeepsListedProfilesInOrder()
    {
        var t = ProfileListBuilder.Build(new[] { P("1", "Ember"), P("2", null, "willow"), P("3", "") }, "u-9");
        Assert.Equal(3, t.Count);
        Assert.Equal("Ember", t[0].Name);
        Assert.Equal("willow", t[1].Name);
        Assert.Equal("u-3", t[2].Name);
        Assert.All(t, x => Assert.Equal(TileKind.Profile, x.Kind));
    }

    [Fact]
    public void EmptyListGivesSignedInConfigAndAddTile()
    {
        var t = ProfileListBuilder.Build(new List<ConfigProfile>(), "u-9");
        Assert.Equal(2, t.Count);
        Assert.Equal(TileKind.SignedInConfig, t[0].Kind);
        Assert.Equal("u-9", t[0].Profile.Uuid);
        Assert.Equal(TileKind.AddProfile, t[1].Kind);
        Assert.Equal("Add profile", t[1].Name);
        Assert.Equal(2, ProfileListBuilder.Build(null, "u-9").Count);
    }
}
