using System;
using System.Collections.Generic;
using AIOSflix.Core.Focus;

namespace AIOSflix.Core.Playback
{
    public enum OverlayFocus { BackArrow, Bar, Controls, Tracks, Versions, Error }
    public enum PlayerControl { PlayPause, Back10, Forward10, AudioSubtitles, NextEpisode, OtherVersions }
    public enum ErrorAction { Retry, NextVersion, SwitchEngine }
    public enum OverlayCommand
    {
        None, Exit, TogglePlay, Play, Pause, SeekBack, SeekForward, ShowTracks, ShowVersions,
        ClosePanel, ApplyAudio, ApplySubtitle, SwitchVersion, NextEpisode, Retry, NextVersion, SwitchEngine
    }

    /// <summary>
    /// Player overlay logic (no NUI): visibility, focus walk, the track and version panels and the error actions.
    /// The screen feeds it keys (OnKey) and statuses (Update) and executes the returned command.
    /// </summary>
    public sealed class PlayerOverlay
    {
        /// <summary>plan Context: the overlay fades after ~5 s idle.</summary>
        public const int HideAfterMs = 5000;
        /// <summary>own choice: the time bubble stays 1.5 s after the last seek key.</summary>
        public const int BubbleHoldMs = 1500;
        /// <summary>own choice: visible rows per panel column (scroll window).</summary>
        public const int PanelRows = 12;

        readonly Func<long> _now;
        long _lastKeyAt, _lastSeekKeyAt = long.MinValue / 2;
        PlayerStatus _prev = PlayerStatus.Idle;
        int _audioCount, _audioSel, _subCount, _subSel, _verCount, _verCur;
        bool _hasNext, _hasVersions;
        List<PlayerControl> _controls = new List<PlayerControl>();
        List<ErrorAction> _errors = new List<ErrorAction>();

        public PlayerOverlay(Func<long> nowMs)
        {
            _now = nowMs;
            _lastKeyAt = nowMs();
            Visible = true;
            Focus = OverlayFocus.Bar;
            SetControls(false, false);
        }

        public bool Visible { get; private set; }
        public OverlayFocus Focus { get; private set; }
        public IReadOnlyList<PlayerControl> Controls { get { return _controls; } }
        public int ControlIndex { get; private set; }
        /// <summary>0 audio, 1 subtitles.</summary>
        public int PanelColumn { get; private set; }
        public int PanelRow { get; private set; }
        /// <summary>First visible row of the focused column's list.</summary>
        public int PanelTop { get; private set; }
        public int VersionRow { get; private set; }
        public int VersionTop { get; private set; }
        public IReadOnlyList<ErrorAction> ErrorActions { get { return _errors; } }
        public int ErrorIndex { get; private set; }
        /// <summary>Row for ApplyAudio / ApplySubtitle / SwitchVersion.</summary>
        public int CommandIndex { get; private set; }

        public void SetControls(bool nextEpisode, bool versions)
        {
            _hasNext = nextEpisode; _hasVersions = versions;
            _controls = new List<PlayerControl> { PlayerControl.PlayPause, PlayerControl.Back10, PlayerControl.Forward10, PlayerControl.AudioSubtitles };
            if (nextEpisode) _controls.Add(PlayerControl.NextEpisode);
            if (versions) _controls.Add(PlayerControl.OtherVersions);
            ControlIndex = Math.Max(0, Math.Min(ControlIndex, _controls.Count - 1));
        }

        public void SetTracks(int audioCount, int audioSelected, int subtitleCount, int subtitleSelected)
        {
            _audioCount = Math.Max(0, audioCount); _audioSel = audioSelected;
            _subCount = Math.Max(0, subtitleCount); _subSel = subtitleSelected;
            if (Focus == OverlayFocus.Tracks)
            {
                if (Count(PanelColumn) == 0 && Count(1 - PanelColumn) > 0) PanelColumn = 1 - PanelColumn;
                PanelRow = Clamp(PanelRow, Count(PanelColumn));
                PanelTop = Window(PanelTop, PanelRow);
            }
        }

        public void SetVersions(int count, int current)
        {
            _verCount = Math.Max(0, count); _verCur = current;
            if (Focus == OverlayFocus.Versions)
            {
                VersionRow = Clamp(VersionRow, _verCount);
                VersionTop = Window(VersionTop, VersionRow);
            }
        }

        public void ShowError(bool hasNextVersion, bool hasOtherEngine)
        {
            _errors = new List<ErrorAction> { ErrorAction.Retry };
            if (hasNextVersion) _errors.Add(ErrorAction.NextVersion);
            if (hasOtherEngine) _errors.Add(ErrorAction.SwitchEngine);
            ErrorIndex = 0;
            Focus = OverlayFocus.Error;
            Visible = true;
        }

        public void ClearError()
        {
            if (Focus != OverlayFocus.Error) return;
            Focus = OverlayFocus.Bar;
            Visible = true;
            _lastKeyAt = _now();
        }

        public bool BubbleVisible(bool seeking)
        {
            return Visible && (seeking || _now() - _lastSeekKeyAt < BubbleHoldMs);
        }

        public OverlayCommand OnKey(KeyAction a)
        {
            if (a == KeyAction.ToggleFps || a == KeyAction.None) return OverlayCommand.None;
            _lastKeyAt = _now();

            if (Focus != OverlayFocus.Error)
            {
                switch (a)
                {
                    case KeyAction.Play: return OverlayCommand.Play;
                    case KeyAction.Pause: return OverlayCommand.Pause;
                    case KeyAction.PlayPause: return OverlayCommand.TogglePlay;
                    case KeyAction.Stop: return OverlayCommand.None;
                    case KeyAction.Rewind: ShowBar(); return Seek(OverlayCommand.SeekBack);
                    case KeyAction.FastForward: ShowBar(); return Seek(OverlayCommand.SeekForward);
                }
            }
            else
            {
                switch (a)
                {
                    case KeyAction.Play: case KeyAction.Pause: case KeyAction.PlayPause:
                    case KeyAction.Stop: case KeyAction.Rewind: case KeyAction.FastForward:
                        return OverlayCommand.None;
                }
            }

            if (!Visible) return OnHidden(a);
            switch (Focus)
            {
                case OverlayFocus.BackArrow: return OnBackArrow(a);
                case OverlayFocus.Bar: return OnBar(a);
                case OverlayFocus.Controls: return OnControls(a);
                case OverlayFocus.Tracks: return OnTracks(a);
                case OverlayFocus.Versions: return OnVersions(a);
                default: return OnError(a);
            }
        }

        public bool Update(PlayerStatus s)
        {
            bool vis = Visible; var foc = Focus;
            if (s == PlayerStatus.Paused && _prev != PlayerStatus.Paused)
            {
                if (!Visible) { Visible = true; Focus = OverlayFocus.Bar; }
            }
            if (s == PlayerStatus.Playing && _prev != PlayerStatus.Playing) _lastKeyAt = _now();
            if (Visible && s == PlayerStatus.Playing
                && (Focus == OverlayFocus.BackArrow || Focus == OverlayFocus.Bar || Focus == OverlayFocus.Controls)
                && _now() - _lastKeyAt >= HideAfterMs)
            {
                Visible = false; Focus = OverlayFocus.Bar;
            }
            _prev = s;
            return vis != Visible || foc != Focus;
        }

        void ShowBar()
        {
            if (!Visible) { Visible = true; Focus = OverlayFocus.Bar; }
        }

        OverlayCommand Seek(OverlayCommand c)
        {
            _lastSeekKeyAt = _now();
            return c;
        }

        OverlayCommand OnHidden(KeyAction a)
        {
            switch (a)
            {
                case KeyAction.Back: return OverlayCommand.Exit;
                case KeyAction.Select: ShowBar(); return OverlayCommand.TogglePlay;
                case KeyAction.Left: ShowBar(); return Seek(OverlayCommand.SeekBack);
                case KeyAction.Right: ShowBar(); return Seek(OverlayCommand.SeekForward);
                case KeyAction.Up: case KeyAction.Down: ShowBar(); return OverlayCommand.None;
            }
            return OverlayCommand.None;
        }

        OverlayCommand OnBackArrow(KeyAction a)
        {
            switch (a)
            {
                case KeyAction.Select: case KeyAction.Back: return OverlayCommand.Exit;
                case KeyAction.Down: Focus = OverlayFocus.Bar; break;
            }
            return OverlayCommand.None;
        }

        OverlayCommand OnBar(KeyAction a)
        {
            switch (a)
            {
                case KeyAction.Left: return Seek(OverlayCommand.SeekBack);
                case KeyAction.Right: return Seek(OverlayCommand.SeekForward);
                case KeyAction.Select: return OverlayCommand.TogglePlay;
                case KeyAction.Up: Focus = OverlayFocus.BackArrow; break;
                case KeyAction.Down: Focus = OverlayFocus.Controls; ControlIndex = 0; break;
                case KeyAction.Back: return OverlayCommand.Exit;
            }
            return OverlayCommand.None;
        }

        OverlayCommand OnControls(KeyAction a)
        {
            switch (a)
            {
                case KeyAction.Left: ControlIndex = Math.Max(0, ControlIndex - 1); break;
                case KeyAction.Right: ControlIndex = Math.Min(_controls.Count - 1, ControlIndex + 1); break;
                case KeyAction.Up: Focus = OverlayFocus.Bar; break;
                case KeyAction.Back: return OverlayCommand.Exit;
                case KeyAction.Select:
                    switch (_controls[ControlIndex])
                    {
                        case PlayerControl.PlayPause: return OverlayCommand.TogglePlay;
                        case PlayerControl.Back10: return Seek(OverlayCommand.SeekBack);
                        case PlayerControl.Forward10: return Seek(OverlayCommand.SeekForward);
                        case PlayerControl.NextEpisode: return OverlayCommand.NextEpisode;
                        case PlayerControl.AudioSubtitles:
                            Focus = OverlayFocus.Tracks;
                            // Spec says column 0; an empty audio list falls back to subtitles so the panel can take focus.
                            PanelColumn = _audioCount == 0 && _subCount > 0 ? 1 : 0;
                            EnterColumn();
                            return OverlayCommand.ShowTracks;
                        case PlayerControl.OtherVersions:
                            Focus = OverlayFocus.Versions;
                            VersionRow = Clamp(_verCur, _verCount);
                            VersionTop = Window(0, VersionRow);
                            return OverlayCommand.ShowVersions;
                    }
                    break;
            }
            return OverlayCommand.None;
        }

        OverlayCommand OnTracks(KeyAction a)
        {
            switch (a)
            {
                case KeyAction.Left: if (PanelColumn != 0 && _audioCount > 0) { PanelColumn = 0; EnterColumn(); } break;
                case KeyAction.Right: if (PanelColumn != 1 && _subCount > 0) { PanelColumn = 1; EnterColumn(); } break;
                case KeyAction.Up: PanelRow = Clamp(PanelRow - 1, Count(PanelColumn)); PanelTop = Window(PanelTop, PanelRow); break;
                case KeyAction.Down: PanelRow = Clamp(PanelRow + 1, Count(PanelColumn)); PanelTop = Window(PanelTop, PanelRow); break;
                case KeyAction.Select:
                    if (Count(PanelColumn) == 0) break;
                    CommandIndex = PanelRow;
                    return PanelColumn == 0 ? OverlayCommand.ApplyAudio : OverlayCommand.ApplySubtitle;
                case KeyAction.Back: return CloseToControls(PlayerControl.AudioSubtitles);
            }
            return OverlayCommand.None;
        }

        OverlayCommand OnVersions(KeyAction a)
        {
            switch (a)
            {
                case KeyAction.Up: VersionRow = Clamp(VersionRow - 1, _verCount); VersionTop = Window(VersionTop, VersionRow); break;
                case KeyAction.Down: VersionRow = Clamp(VersionRow + 1, _verCount); VersionTop = Window(VersionTop, VersionRow); break;
                case KeyAction.Select:
                    if (_verCount == 0) break;
                    CommandIndex = VersionRow;
                    Focus = OverlayFocus.Controls;
                    FocusControl(PlayerControl.OtherVersions);
                    return OverlayCommand.SwitchVersion;
                case KeyAction.Back: return CloseToControls(PlayerControl.OtherVersions);
            }
            return OverlayCommand.None;
        }

        OverlayCommand OnError(KeyAction a)
        {
            switch (a)
            {
                case KeyAction.Left: ErrorIndex = Math.Max(0, ErrorIndex - 1); break;
                case KeyAction.Right: ErrorIndex = Math.Min(_errors.Count - 1, ErrorIndex + 1); break;
                case KeyAction.Back: return OverlayCommand.Exit;
                case KeyAction.Select:
                    switch (_errors[ErrorIndex])
                    {
                        case ErrorAction.Retry: return OverlayCommand.Retry;
                        case ErrorAction.NextVersion: return OverlayCommand.NextVersion;
                        default: return OverlayCommand.SwitchEngine;
                    }
            }
            return OverlayCommand.None;
        }

        OverlayCommand CloseToControls(PlayerControl c)
        {
            Focus = OverlayFocus.Controls;
            FocusControl(c);
            return OverlayCommand.ClosePanel;
        }

        void FocusControl(PlayerControl c)
        {
            int i = _controls.IndexOf(c);
            if (i >= 0) ControlIndex = i;
        }

        void EnterColumn()
        {
            int sel = PanelColumn == 0 ? _audioSel : _subSel;
            PanelRow = Clamp(sel, Count(PanelColumn));
            PanelTop = Window(0, PanelRow);
        }

        int Count(int column) { return column == 0 ? _audioCount : _subCount; }

        static int Clamp(int row, int count) { return count <= 0 ? 0 : Math.Max(0, Math.Min(row, count - 1)); }

        /// <summary>Scroll window: keeps top &lt;= row &lt; top + PanelRows.</summary>
        static int Window(int top, int row)
        {
            if (row < top) top = row;
            if (row >= top + PanelRows) top = row - PanelRows + 1;
            return Math.Max(0, top);
        }
    }
}
