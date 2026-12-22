using AIOSflix.Core.Focus;
using AIOSflix.Core.Playback;
using Xunit;

namespace AIOSflix.Core.Tests
{
    public class PlayerOverlayTests
    {
        long _now = 1000;
        readonly PlayerOverlay _o;
        public PlayerOverlayTests() { _o = new PlayerOverlay(() => _now); }

        void Hide() { _o.Update(PlayerStatus.Playing); _now += 5000; _o.Update(PlayerStatus.Playing); Assert.False(_o.Visible); }
        void ToControls() { _o.OnKey(KeyAction.Down); }
        void ToTracks(int ac = 3, int asel = 0, int sc = 3, int ssel = 0)
        {
            _o.SetTracks(ac, asel, sc, ssel); ToControls();
            for (int i = 0; i < 3; i++) _o.OnKey(KeyAction.Right);
            Assert.Equal(OverlayCommand.ShowTracks, _o.OnKey(KeyAction.Select));
        }

        [Fact] public void StartsVisibleOnBar() { Assert.True(_o.Visible); Assert.Equal(OverlayFocus.Bar, _o.Focus); }

        [Fact]
        public void HiddenKeysShow()
        {
            Hide();
            Assert.Equal(OverlayCommand.TogglePlay, _o.OnKey(KeyAction.Select)); Assert.True(_o.Visible); Assert.Equal(OverlayFocus.Bar, _o.Focus);
            Hide();
            Assert.Equal(OverlayCommand.SeekBack, _o.OnKey(KeyAction.Left)); Assert.True(_o.Visible);
            Hide();
            Assert.Equal(OverlayCommand.SeekForward, _o.OnKey(KeyAction.Right)); Assert.True(_o.Visible);
            Hide();
            Assert.Equal(OverlayCommand.None, _o.OnKey(KeyAction.Up)); Assert.True(_o.Visible);
            Hide();
            Assert.Equal(OverlayCommand.None, _o.OnKey(KeyAction.Down)); Assert.True(_o.Visible);
        }

        [Fact] public void HiddenBackExits() { Hide(); Assert.Equal(OverlayCommand.Exit, _o.OnKey(KeyAction.Back)); }

        [Fact]
        public void HidesAfterFiveSecondsPlayingNotBefore()
        {
            _o.Update(PlayerStatus.Playing);
            _now += 4999; Assert.False(_o.Update(PlayerStatus.Playing)); Assert.True(_o.Visible);
            _now += 1; Assert.True(_o.Update(PlayerStatus.Playing)); Assert.False(_o.Visible);
        }

        [Fact]
        public void KeyResetsTimer()
        {
            _o.Update(PlayerStatus.Playing);
            _now += 4000; _o.OnKey(KeyAction.Right);
            _now += 4000; _o.Update(PlayerStatus.Playing); Assert.True(_o.Visible);
            _now += 1000; _o.Update(PlayerStatus.Playing); Assert.False(_o.Visible);
        }

        [Fact]
        public void NeverHidesWhilePaused()
        {
            _o.Update(PlayerStatus.Paused); _now += 60000; _o.Update(PlayerStatus.Paused);
            Assert.True(_o.Visible);
        }

        [Fact]
        public void PauseShowsAndResumeRestartsCount()
        {
            Hide();
            Assert.True(_o.Update(PlayerStatus.Paused)); Assert.True(_o.Visible); Assert.Equal(OverlayFocus.Bar, _o.Focus);
            _now += 10000; _o.Update(PlayerStatus.Playing); Assert.True(_o.Visible);
            _now += 4999; _o.Update(PlayerStatus.Playing); Assert.True(_o.Visible);
            _now += 1; _o.Update(PlayerStatus.Playing); Assert.False(_o.Visible);
        }

        [Fact]
        public void NeverHidesInPanelsOrError()
        {
            ToTracks(); _o.Update(PlayerStatus.Playing); _now += 20000; _o.Update(PlayerStatus.Playing);
            Assert.True(_o.Visible); Assert.Equal(OverlayFocus.Tracks, _o.Focus);
            _o.OnKey(KeyAction.Back); _o.SetVersions(2, 0); _o.SetControls(false, true);
            _o.OnKey(KeyAction.Right); _o.OnKey(KeyAction.Select);
            Assert.Equal(OverlayFocus.Versions, _o.Focus);
            _now += 20000; _o.Update(PlayerStatus.Playing); Assert.True(_o.Visible);
            _o.OnKey(KeyAction.Back);
            _o.ShowError(false, false); _now += 20000; _o.Update(PlayerStatus.Playing);
            Assert.True(_o.Visible); Assert.Equal(OverlayFocus.Error, _o.Focus);
        }

        [Fact]
        public void PanelCloseRestartsCount()
        {
            ToTracks(); _o.Update(PlayerStatus.Playing); _now += 20000;
            _o.OnKey(KeyAction.Back);
            _now += 4999; _o.Update(PlayerStatus.Playing); Assert.True(_o.Visible);
            _now += 1; _o.Update(PlayerStatus.Playing); Assert.False(_o.Visible);
        }

        [Fact]
        public void MediaKeysWorkHiddenWithoutShowing()
        {
            Hide();
            Assert.Equal(OverlayCommand.Play, _o.OnKey(KeyAction.Play)); Assert.False(_o.Visible);
            Assert.Equal(OverlayCommand.Pause, _o.OnKey(KeyAction.Pause)); Assert.False(_o.Visible);
            Assert.Equal(OverlayCommand.TogglePlay, _o.OnKey(KeyAction.PlayPause)); Assert.False(_o.Visible);
            Assert.Equal(OverlayCommand.None, _o.OnKey(KeyAction.Stop)); Assert.False(_o.Visible);
            Assert.Equal(OverlayCommand.SeekBack, _o.OnKey(KeyAction.Rewind)); Assert.True(_o.Visible); Assert.Equal(OverlayFocus.Bar, _o.Focus);
            Hide();
            Assert.Equal(OverlayCommand.SeekForward, _o.OnKey(KeyAction.FastForward)); Assert.True(_o.Visible);
        }

        [Fact]
        public void MediaKeysIgnoredInError()
        {
            _o.ShowError(true, true);
            foreach (var k in new[] { KeyAction.Play, KeyAction.Pause, KeyAction.PlayPause, KeyAction.Rewind, KeyAction.FastForward, KeyAction.Stop })
                Assert.Equal(OverlayCommand.None, _o.OnKey(k));
        }

        [Fact]
        public void ToggleFpsDoesNothingNotEvenTimer()
        {
            _o.Update(PlayerStatus.Playing); _now += 4000;
            Assert.Equal(OverlayCommand.None, _o.OnKey(KeyAction.ToggleFps));
            _now += 1000; _o.Update(PlayerStatus.Playing); Assert.False(_o.Visible);
        }

        [Fact]
        public void FocusWalk()
        {
            Assert.Equal(OverlayCommand.None, _o.OnKey(KeyAction.Up)); Assert.Equal(OverlayFocus.BackArrow, _o.Focus);
            _o.OnKey(KeyAction.Down); Assert.Equal(OverlayFocus.Bar, _o.Focus);
            _o.OnKey(KeyAction.Down); Assert.Equal(OverlayFocus.Controls, _o.Focus); Assert.Equal(0, _o.ControlIndex);
            _o.OnKey(KeyAction.Up); Assert.Equal(OverlayFocus.Bar, _o.Focus);
        }

        [Fact]
        public void BackArrowSelectAndBackExit()
        {
            _o.OnKey(KeyAction.Up);
            Assert.Equal(OverlayCommand.Exit, _o.OnKey(KeyAction.Select));
            Assert.Equal(OverlayCommand.Exit, _o.OnKey(KeyAction.Back));
        }

        [Fact]
        public void BarKeys()
        {
            Assert.Equal(OverlayCommand.SeekBack, _o.OnKey(KeyAction.Left));
            Assert.Equal(OverlayCommand.SeekForward, _o.OnKey(KeyAction.Right));
            Assert.Equal(OverlayCommand.TogglePlay, _o.OnKey(KeyAction.Select));
            Assert.Equal(OverlayCommand.Exit, _o.OnKey(KeyAction.Back));
        }

        [Fact]
        public void BackExitsFromControls() { ToControls(); Assert.Equal(OverlayCommand.Exit, _o.OnKey(KeyAction.Back)); }

        [Fact]
        public void ControlsList()
        {
            Assert.Equal(new[] { PlayerControl.PlayPause, PlayerControl.Back10, PlayerControl.Forward10, PlayerControl.AudioSubtitles }, _o.Controls);
            _o.SetControls(true, false);
            Assert.Equal(PlayerControl.NextEpisode, _o.Controls[4]); Assert.Equal(5, _o.Controls.Count);
            _o.SetControls(false, true);
            Assert.Equal(PlayerControl.OtherVersions, _o.Controls[4]);
            _o.SetControls(true, true);
            Assert.Equal(6, _o.Controls.Count); Assert.Equal(PlayerControl.OtherVersions, _o.Controls[5]);
        }

        [Fact]
        public void ControlIndexClampsNoWrapAndOnShrink()
        {
            ToControls();
            _o.OnKey(KeyAction.Left); Assert.Equal(0, _o.ControlIndex);
            for (int i = 0; i < 9; i++) _o.OnKey(KeyAction.Right);
            Assert.Equal(3, _o.ControlIndex);
            _o.SetControls(true, true); for (int i = 0; i < 9; i++) _o.OnKey(KeyAction.Right);
            Assert.Equal(5, _o.ControlIndex);
            _o.SetControls(false, false); Assert.Equal(3, _o.ControlIndex);
        }

        [Fact]
        public void SelectPerControl()
        {
            _o.SetControls(true, true); ToControls();
            Assert.Equal(OverlayCommand.TogglePlay, _o.OnKey(KeyAction.Select));
            _o.OnKey(KeyAction.Right); Assert.Equal(OverlayCommand.SeekBack, _o.OnKey(KeyAction.Select));
            _o.OnKey(KeyAction.Right); Assert.Equal(OverlayCommand.SeekForward, _o.OnKey(KeyAction.Select));
            _o.OnKey(KeyAction.Right); _o.OnKey(KeyAction.Right);
            Assert.Equal(OverlayCommand.NextEpisode, _o.OnKey(KeyAction.Select));
        }

        [Fact]
        public void TracksOpenAtSelectedRowsAndColumnMoves()
        {
            ToTracks(3, 2, 4, 1);
            Assert.Equal(OverlayFocus.Tracks, _o.Focus); Assert.Equal(0, _o.PanelColumn); Assert.Equal(2, _o.PanelRow);
            _o.OnKey(KeyAction.Right); Assert.Equal(1, _o.PanelColumn); Assert.Equal(1, _o.PanelRow);
            _o.OnKey(KeyAction.Left); Assert.Equal(0, _o.PanelColumn); Assert.Equal(2, _o.PanelRow);
        }

        [Fact]
        public void EmptyColumnCannotTakeFocus()
        {
            ToTracks(3, 0, 0, -1);
            _o.OnKey(KeyAction.Right); Assert.Equal(0, _o.PanelColumn);
            _o.SetTracks(0, 0, 3, 0); _o.OnKey(KeyAction.Back); ToControls();
        }

        [Fact]
        public void TrackRowsClampAndScrollWindow()
        {
            ToTracks(30, 0, 2, 0);
            _o.OnKey(KeyAction.Up); Assert.Equal(0, _o.PanelRow);
            for (int i = 0; i < 12; i++) _o.OnKey(KeyAction.Down);
            Assert.Equal(12, _o.PanelRow); Assert.Equal(1, _o.PanelTop);
            for (int i = 0; i < 40; i++) _o.OnKey(KeyAction.Down);
            Assert.Equal(29, _o.PanelRow); Assert.Equal(18, _o.PanelTop);
            for (int i = 0; i < 12; i++) _o.OnKey(KeyAction.Up);
            Assert.Equal(17, _o.PanelRow); Assert.Equal(17, _o.PanelTop);
        }

        [Fact]
        public void TrackApplyCommandIndexAndPanelStays()
        {
            ToTracks(3, 0, 3, 0);
            _o.OnKey(KeyAction.Down);
            Assert.Equal(OverlayCommand.ApplyAudio, _o.OnKey(KeyAction.Select));
            Assert.Equal(1, _o.CommandIndex); Assert.Equal(OverlayFocus.Tracks, _o.Focus);
            _o.OnKey(KeyAction.Right); _o.OnKey(KeyAction.Down);
            Assert.Equal(OverlayCommand.ApplySubtitle, _o.OnKey(KeyAction.Select));
            Assert.Equal(1, _o.CommandIndex);
        }

        [Fact]
        public void TracksBackClosesToAudioSubtitles()
        {
            ToTracks();
            Assert.Equal(OverlayCommand.ClosePanel, _o.OnKey(KeyAction.Back));
            Assert.Equal(OverlayFocus.Controls, _o.Focus); Assert.Equal(PlayerControl.AudioSubtitles, _o.Controls[_o.ControlIndex]);
        }

        [Fact]
        public void SetTracksClampsFocusedRow()
        {
            ToTracks(5, 4, 1, 0);
            _o.SetTracks(2, 1, 1, 0); Assert.Equal(1, _o.PanelRow);
        }

        [Fact]
        public void VersionsPanel()
        {
            _o.SetControls(false, true); _o.SetVersions(20, 3); ToControls();
            for (int i = 0; i < 4; i++) _o.OnKey(KeyAction.Right);
            Assert.Equal(OverlayCommand.ShowVersions, _o.OnKey(KeyAction.Select));
            Assert.Equal(OverlayFocus.Versions, _o.Focus); Assert.Equal(3, _o.VersionRow);
            for (int i = 0; i < 30; i++) _o.OnKey(KeyAction.Down);
            Assert.Equal(19, _o.VersionRow); Assert.Equal(8, _o.VersionTop);
            _o.OnKey(KeyAction.Up); Assert.Equal(18, _o.VersionRow);
            Assert.Equal(OverlayCommand.SwitchVersion, _o.OnKey(KeyAction.Select));
            Assert.Equal(18, _o.CommandIndex); Assert.Equal(OverlayFocus.Controls, _o.Focus);
            Assert.Equal(PlayerControl.OtherVersions, _o.Controls[_o.ControlIndex]);
        }

        [Fact]
        public void VersionsBackClosesPanel()
        {
            _o.SetControls(false, true); _o.SetVersions(3, 0); ToControls();
            for (int i = 0; i < 4; i++) _o.OnKey(KeyAction.Right);
            _o.OnKey(KeyAction.Select);
            Assert.Equal(OverlayCommand.ClosePanel, _o.OnKey(KeyAction.Back));
            Assert.Equal(OverlayFocus.Controls, _o.Focus); Assert.Equal(4, _o.ControlIndex);
        }

        [Fact]
        public void ErrorActionLists()
        {
            _o.ShowError(false, false); Assert.Equal(new[] { ErrorAction.Retry }, _o.ErrorActions);
            _o.ShowError(true, false); Assert.Equal(new[] { ErrorAction.Retry, ErrorAction.NextVersion }, _o.ErrorActions);
            _o.ShowError(false, true); Assert.Equal(new[] { ErrorAction.Retry, ErrorAction.SwitchEngine }, _o.ErrorActions);
            _o.ShowError(true, true); Assert.Equal(new[] { ErrorAction.Retry, ErrorAction.NextVersion, ErrorAction.SwitchEngine }, _o.ErrorActions);
            Assert.Equal(OverlayFocus.Error, _o.Focus); Assert.Equal(0, _o.ErrorIndex);
        }

        [Fact]
        public void ErrorSelectCommandsAndKeys()
        {
            Hide();
            _o.ShowError(true, true); Assert.True(_o.Visible);
            Assert.Equal(OverlayCommand.Retry, _o.OnKey(KeyAction.Select));
            _o.OnKey(KeyAction.Right); Assert.Equal(OverlayCommand.NextVersion, _o.OnKey(KeyAction.Select));
            _o.OnKey(KeyAction.Right); _o.OnKey(KeyAction.Right); Assert.Equal(2, _o.ErrorIndex);
            Assert.Equal(OverlayCommand.SwitchEngine, _o.OnKey(KeyAction.Select));
            _o.OnKey(KeyAction.Left); Assert.Equal(1, _o.ErrorIndex);
            Assert.Equal(OverlayCommand.None, _o.OnKey(KeyAction.Up));
            Assert.Equal(OverlayCommand.Exit, _o.OnKey(KeyAction.Back));
        }

        [Fact]
        public void ClearErrorReturnsToBar()
        {
            _o.ShowError(false, false); _o.ClearError();
            Assert.Equal(OverlayFocus.Bar, _o.Focus); Assert.True(_o.Visible);
            _o.OnKey(KeyAction.Down); _o.ClearError(); Assert.Equal(OverlayFocus.Controls, _o.Focus);
        }

        [Fact]
        public void BubbleFollowsSeekKeys()
        {
            Assert.False(_o.BubbleVisible(false));
            _o.OnKey(KeyAction.Right); Assert.True(_o.BubbleVisible(false));
            _now += 1499; Assert.True(_o.BubbleVisible(false));
            _now += 1; Assert.False(_o.BubbleVisible(false));
            Assert.True(_o.BubbleVisible(true));
            Hide(); Assert.False(_o.BubbleVisible(true));
        }
    }
}
