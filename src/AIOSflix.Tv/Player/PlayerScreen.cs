using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AIOSflix.Core.Data;
using AIOSflix.Core.Focus;
using AIOSflix.Core.Playback;
using AIOSflix.Tv.Ui;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;

namespace AIOSflix.Tv.Player
{
    /// <summary>
    /// Full-screen playback with the Netflix-TV-style overlay (T4): the logic lives in Core (PlayerOverlay, PlayerController,
    /// SubtitleDisplay, TrackMenu); this screen only draws it and runs its commands. Root is transparent (the video is under
    /// the window). The debug line (engine, status, buffering %, error code, URL scheme+host, subtitle mode) is toggled by the
    /// FPS key. Back is offered to the overlay first (OnBack); on Exit the stack pops and Hide stops the engine.
    /// Failures append to Data/player.log without cookie, password or full URL.
    /// Watch state (T5): start on first progress, progress every 10 s and on a pause change, stopped on Back, at the end and
    /// when switching episode; at the end of a series episode with a next one a "Next episode in 10 s" card counts down
    /// (Select plays now, Back cancels).
    /// </summary>
    public sealed class PlayerScreen : Screen, IWatchSink
    {
        static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

        sealed class Row
        {
            public View Pill;
            public ImageView Check;
            public TextLabel Text;
        }

        readonly AppServices _svc;
        readonly PlayRequest _req;
        readonly PlayerOverlay _ov = new PlayerOverlay(() => Environment.TickCount);
        readonly SubtitleDisplay _display = new SubtitleDisplay();
        readonly NuiTicker _uiTick = new NuiTicker();

        // views
        readonly View _ui, _ringBack, _fill, _dot, _bubble, _row, _scrimRoot, _scrim, _panel, _card;
        readonly TextLabel _title, _subTitle, _remaining, _bubbleText, _sub, _msg, _debug;
        readonly TextLabel _hdr0, _hdr1, _hdrV, _errTitle, _errDetail, _errNext;
        readonly ImageView _spinner;
        readonly Row[] _rows0, _rows1, _rowsV;
        readonly View[] _errBtn = new View[3];
        readonly TextLabel[] _errBtnText = new TextLabel[3];
        View[] _ctlPills = new View[0];
        ImageView _playIcon;
        PropertyMap _bold, _regular;

        // playback
        IPlayer _player;
        PlayerController _ctl;
        PickResult _pick;
        List<StreamChoice> _versions = new List<StreamChoice>();
        Video _episode;
        string _title0 = "";
        string _host = "";

        // watch state
        const int WatchProgressMs = 10000;
        readonly IWatchState _watch;
        PlayRef _ref;
        bool _wsStarted, _wsPaused;
        int _wsSent;
        View _nextCard;
        TextLabel _nextText;
        int _nextEnd; // TickCount when the next episode starts by itself; 0 = no card
        bool _nextCancelled;

        // tracks and subtitles
        IReadOnlyList<TrackEntry> _audioEntries = new TrackEntry[0], _subEntries = new TrackEntry[0];
        IReadOnlyList<SubtitleItem> _extSubs = new SubtitleItem[0];
        StreamChoice _subsFor;
        bool _extReady, _tracksRead;
        int _audioIdx = -1, _subIdx = -1, _subGen, _loadGen;
        TrackKind _subKind = TrackKind.Off;
        string _wantLang;

        // screen state
        PlayerStatus _lastStatus = PlayerStatus.Idle;
        bool _failedShown, _uiVisible = true, _debugOn, _stopped, _busyNext, _spinOn, _lastPaused;
        int _panelKind; // 0 closed, 1 audio & subtitles, 2 other versions
        Tween _fade, _slide;
        Animation _spin;
        string _note = "";
        long _noteUntil;

        public PlayerScreen(AppServices svc, PlayRequest req)
        {
            _svc = svc;
            _req = req;
            _pick = req.Pick;
            _episode = req.Episode;
            _watch = svc.WatchFor(req.Profile);
            _ref = RefFor(_episode);
            _versions = VersionsOf(_pick);
            _title0 = _episode != null ? PlayerText.EpisodeLine(_episode) : req.Title;
            var rect = new Size(Theme.PlayerW, Theme.PlayerH);
            Root = new View { BackgroundColor = Color.Transparent, Size = rect };

            // subtitle label: above the video, below everything else
            var st = Theme.PlayerSubtitle;
            _sub = UiKit.PxLabel("", Theme.PlayerSubtitleSize, Theme.TextPrimary, st[0], st[1], st[2], st[3]);
            _sub.MultiLine = true;
            _sub.HorizontalAlignment = HorizontalAlignment.Center;
            _sub.VerticalAlignment = VerticalAlignment.Bottom;
            var shadow = new PropertyMap();
            shadow.Add("offset", new PropertyValue(new Vector2(Theme.PlayerSubtitleShadow, Theme.PlayerSubtitleShadow)));
            shadow.Add("color", new PropertyValue(new Vector4(0f, 0f, 0f, Theme.PlayerSubtitleShadowAlpha)));
            _sub.Shadow = shadow;
            Root.Add(_sub);

            // overlay group
            _ui = new View { BackgroundColor = Color.Transparent, Size = rect };
            Root.Add(_ui);
            AddFade(Theme.PlayerTopFade, Theme.PlayerTopFadeStrips, Theme.PlayerTopFadeMax, false);
            AddFade(Theme.PlayerBottomFade, Theme.PlayerBottomFadeStrips, Theme.PlayerBottomFadeMax, true);
            var br = Theme.PlayerBackRing;
            _ringBack = new View { BackgroundColor = Col(Theme.TextPrimary, Theme.PlayerFocusAlpha), Position = new Position(br[0], br[1]), Size = new Size(br[2], br[3]), CornerRadius = br[2] / 2f };
            _ringBack.Hide();
            _ui.Add(_ringBack);
            var bk = Theme.PlayerBack;
            _ui.Add(Icon("back_arrow", bk[0], bk[1], bk[2], bk[3]));
            var ti = Theme.PlayerTitle;
            _title = UiKit.PxLabel(_title0, Theme.PlayerTitleSize, Theme.TextPrimary, ti[0], ti[1], ti[2], ti[3], false, true);
            _title.VerticalAlignment = VerticalAlignment.Center;
            _ui.Add(_title);
            var s2 = Theme.PlayerSubTitle;
            _subTitle = UiKit.PxLabel(_episode != null ? req.Title : "", Theme.PlayerSubTitleSize, Theme.TextSecondary, s2[0], s2[1], s2[2], s2[3]);
            _subTitle.VerticalAlignment = VerticalAlignment.Center;
            _ui.Add(_subTitle);
            var tr = Theme.PlayerTrack;
            _ui.Add(new View { BackgroundColor = Col(Theme.TextPrimary, Theme.PlayerTrackAlpha), Position = new Position(tr[0], tr[1]), Size = new Size(tr[2], tr[3]) });
            _fill = new View { BackgroundColor = UiKit.Rgb(Theme.Accent), Position = new Position(tr[0], tr[1]), Size = new Size(0, tr[3]) };
            _ui.Add(_fill);
            _dot = new View { BackgroundColor = UiKit.Rgb(Theme.Accent) };
            _ui.Add(_dot);
            var rm = Theme.PlayerRemaining;
            _remaining = UiKit.PxLabel("", Theme.PlayerRemainingSize, Theme.TextPrimary, rm[0], rm[1], rm[2], rm[3]);
            _remaining.VerticalAlignment = VerticalAlignment.Center;
            _ui.Add(_remaining);
            _bubble = new View
            {
                BackgroundColor = Col(Theme.PlayerBubbleFill, Theme.PlayerBubbleAlpha), Size = new Size(Theme.PlayerBubbleW, Theme.PlayerBubbleH),
                CornerRadius = Theme.PlayerBubbleRadius,
            };
            _bubbleText = UiKit.PxLabel("", Theme.PlayerBubbleSize, Theme.TextPrimary, 0, 0, Theme.PlayerBubbleW, Theme.PlayerBubbleH, true);
            _bubble.Add(_bubbleText);
            _bubble.Hide();
            _ui.Add(_bubble);
            _row = new View { BackgroundColor = Color.Transparent, Size = rect };
            _ui.Add(_row);

            // spinner
            var sp = Theme.PlayerSpinner;
            _spinner = Icon("spinner", sp[0], sp[1], sp[2], sp[3]);
            _spinner.Hide();
            Root.Add(_spinner);

            // panels
            _scrimRoot = new View { BackgroundColor = Color.Transparent, Size = rect };
            _scrim = new View { BackgroundColor = Col(0x000000, Theme.PlayerScrimAlpha), Size = rect };
            var pn = Theme.PlayerPanel;
            _panel = new View { BackgroundColor = Col(Theme.PlayerPanelFill, Theme.PlayerPanelAlpha), Position = new Position(Theme.PlayerW, pn[1]), Size = new Size(pn[2], pn[3]) };
            _scrimRoot.Add(_scrim);
            _scrimRoot.Add(_panel);
            _hdr0 = Header("Audio", 0);
            _hdr1 = Header("Subtitles", 1);
            _hdrV = Header("Other versions", 0);
            _rows0 = MakeRows(Theme.PlayerPanelCols[0], Theme.PlayerPanelColW);
            _rows1 = MakeRows(Theme.PlayerPanelCols[1], Theme.PlayerPanelColW);
            _rowsV = MakeRows(Theme.PlayerPanelCols[0], Theme.PlayerVersionColW);
            _scrimRoot.Hide();
            Root.Add(_scrimRoot);

            // error card
            var ec = Theme.PlayerErrorCard;
            _card = new View { BackgroundColor = Col(Theme.PlayerPanelFill, Theme.PlayerPanelAlpha), Position = new Position(ec[0], ec[1]), Size = new Size(ec[2], ec[3]), CornerRadius = Theme.PlayerErrorRadius };
            int tw = ec[2] - 2 * Theme.PlayerErrorPadX;
            _errTitle = UiKit.PxLabel("Playback failed", Theme.PlayerErrorTitleSize, Theme.TextPrimary, Theme.PlayerErrorPadX, Theme.PlayerErrorTitleY, tw, Theme.PlayerErrorLineH + 10, false, true);
            _errDetail = UiKit.PxLabel("", Theme.PlayerErrorTextSize, Theme.TextSecondary, Theme.PlayerErrorPadX, Theme.PlayerErrorDetailY, tw, Theme.PlayerErrorLineH);
            _errNext = UiKit.PxLabel("", Theme.PlayerErrorTextSize, Theme.TextSecondary, Theme.PlayerErrorPadX, Theme.PlayerErrorNextY, tw, Theme.PlayerErrorLineH);
            _errDetail.Ellipsis = true;
            _errNext.Ellipsis = true;
            _card.Add(_errTitle);
            _card.Add(_errDetail);
            _card.Add(_errNext);
            for (int i = 0; i < _errBtn.Length; i++)
            {
                _errBtn[i] = new View { Size = new Size(Theme.PlayerErrorBtnW, Theme.PlayerErrorBtnH), CornerRadius = Theme.PlayerErrorRadius };
                _errBtnText[i] = UiKit.PxLabel("", Theme.PlayerErrorBtnSize, Theme.TextPrimary, 0, 0, Theme.PlayerErrorBtnW, Theme.PlayerErrorBtnH, true);
                _errBtn[i].Add(_errBtnText[i]);
                _card.Add(_errBtn[i]);
            }
            _card.Hide();
            Root.Add(_card);

            var mg = Theme.PlayerMessage;
            _msg = UiKit.PxLabel("", Theme.PlayerMessageSize, Theme.TextPrimary, mg[0], mg[1], mg[2], mg[3], true);
            _msg.MultiLine = true;
            Root.Add(_msg);
            var nc = Theme.PlayerNextCard;
            _nextCard = new View { BackgroundColor = UiKit.Rgb(Theme.PlayerErrorBtnFill), Position = new Position(nc[0], nc[1]), Size = new Size(nc[2], nc[3]), CornerRadius = Theme.PlayerErrorRadius };
            _nextText = UiKit.PxLabel("", Theme.PlayerNextSize, Theme.TextPrimary, 0, 0, nc[2], nc[3], true);
            _nextCard.Add(_nextText);
            _nextCard.Hide();
            Root.Add(_nextCard);
            var db = Theme.PlayerDebug;
            _debug = UiKit.PxLabel("", Theme.PlayerDebugSize, Theme.TextPrimary, db[0], db[1], db[2], db[3]);
            _debug.Hide();
            Root.Add(_debug);

            SetControls();
            BuildMenus();
            _ov.SetVersions(_versions.Count, 0);
            _uiTick.Start(Theme.PlayerUiTickMs, Refresh);
            StartEngine("media", PlaySource.From(_pick.AutoPick, _title0), false, req.StartMs);
        }

        // ---------- view helpers ----------

        static Color Col(int rgb, float alpha)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
        }

        ImageView Icon(string name, int x, int y, int w, int h)
        {
            return new ImageView { ResourceUrl = _svc.ImagePath("res/ui/" + name + ".png"), Position = new Position(x, y), Size = new Size(w, h) };
        }

        /// <summary>Black strips of falling (top) or rising (bottom) opacity; no gradient asset in API 8 views.</summary>
        void AddFade(int[] box, int strips, float max, bool rising)
        {
            for (int i = 0; i < strips; i++)
            {
                int y0 = box[1] + i * box[3] / strips, y1 = box[1] + (i + 1) * box[3] / strips;
                float k = i / (float)(strips - 1);
                _ui.Add(new View
                {
                    BackgroundColor = new Color(0f, 0f, 0f, max * (rising ? k : 1f - k)),
                    Position = new Position(box[0], y0), Size = new Size(box[2], y1 - y0),
                });
            }
        }

        TextLabel Header(string text, int col)
        {
            var h = UiKit.PxLabel(text, Theme.PlayerPanelHeaderSize, Theme.TextPrimary, Theme.PlayerPanelCols[col] - Theme.PlayerPanel[0], Theme.PlayerPanelHeaderY,
                Theme.PlayerPanelColW, Theme.PlayerPanelHeaderH, false, true);
            h.VerticalAlignment = VerticalAlignment.Center;
            h.Hide();
            _panel.Add(h);
            return h;
        }

        Row[] MakeRows(int colX, int colW)
        {
            int rx = colX - Theme.PlayerPanel[0];
            var rows = new Row[PlayerOverlay.PanelRows];
            for (int i = 0; i < rows.Length; i++)
            {
                int y = Theme.PlayerPanelRowY + i * Theme.PlayerPanelPitch;
                var r = new Row
                {
                    Pill = new View
                    {
                        BackgroundColor = Col(Theme.TextPrimary, Theme.PlayerPanelPillAlpha), CornerRadius = Theme.PlayerPanelRowH / 2f,
                        Position = new Position(rx - Theme.PlayerPanelPillInset, y), Size = new Size(colW + Theme.PlayerPanelPillExtra, Theme.PlayerPanelRowH),
                    },
                    Check = Icon("check", rx, y + Theme.PlayerCheckY, Theme.PlayerCheckSize, Theme.PlayerCheckSize),
                    Text = UiKit.PxLabel("", Theme.PlayerPanelRowSize, Theme.TextSecondary, rx + Theme.PlayerPanelTextInset, y,
                        colW - Theme.PlayerPanelTextInset, Theme.PlayerPanelRowH),
                };
                r.Text.VerticalAlignment = VerticalAlignment.Center;
                r.Text.Ellipsis = true;
                r.Pill.Hide(); r.Check.Hide(); r.Text.Hide();
                _panel.Add(r.Pill); _panel.Add(r.Check); _panel.Add(r.Text);
                rows[i] = r;
            }
            return rows;
        }

        void SetBold(TextLabel t, bool bold)
        {
            if (_bold == null)
            {
                _bold = new PropertyMap();
                _bold.Add("weight", new PropertyValue("bold"));
                _regular = new PropertyMap();
                _regular.Add("weight", new PropertyValue("regular"));
            }
            t.FontStyle = bold ? _bold : _regular;
        }

        static List<StreamChoice> VersionsOf(PickResult p)
        {
            var l = new List<StreamChoice> { p.AutoPick };
            if (p.OtherVersions != null) l.AddRange(p.OtherVersions);
            return l;
        }

        /// <summary>The pick with the given version first, the others after it (engine switch keeps the playing version).</summary>
        PickResult PickFor(StreamChoice cur)
        {
            if (cur == null || ReferenceEquals(cur, _pick.AutoPick)) return _pick;
            return new PickResult(cur, null, _versions.Where(v => !ReferenceEquals(v, cur)).ToList());
        }

        int CurrentVersion()
        {
            for (int i = 0; i < _versions.Count; i++) if (ReferenceEquals(_versions[i], _ctl?.Current)) return i;
            return 0;
        }

        // ---------- engine ----------

        static string Other(string engine) { return engine == "media" ? "videoview" : "media"; }

        void StartEngine(string engine, PlaySource src, bool replace, long startMs = 0)
        {
            var cur = _ctl?.Current;
            if (replace) { _ctl?.Detach(); _player?.Dispose(); }
            var vv = engine == "videoview" ? new VideoViewPlayer() : null;
            if (vv != null) vv.ViewReady += v => { Root.Add(v); v.LowerToBottom(); };
            _player = vv != null ? (IPlayer)vv : new TizenMediaPlayer();
            _ctl = new PlayerController(_player, this, () => Environment.TickCount, new NuiTicker());
            _ctl.Changed += Refresh;
            _ctl.Subtitle += (text, ms) => _display.ShowEmbedded(text, ms, Environment.TickCount);
            _ctl.EngineRequested += (name, s, pos) => StartEngine(name, s, true, pos);
            _msg.Text = "";
            _ctl.Open(src, replace ? PickFor(cur) : _pick, Other(engine), startMs);
            Refresh();
        }

        // ---------- watch state ----------

        PlayRef RefFor(Video ep) { return new PlayRef(_req.Type, _req.MetaId, ep?.Id ?? _req.MetaId, null); }

        static int Ms(long v) { return (int)Math.Min(int.MaxValue, Math.Max(0, v)); }

        /// <summary>Fire and forget: a failing write must never stop playback.</summary>
        static void Fire(Func<Task> send)
        {
            try { send().ContinueWith(t => { var _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted); }
            catch (Exception) { }
        }

        /// <summary>IWatchSink (the controller calls it every second): start once, then progress every 10 s and when pause changes.</summary>
        public void Progress(long positionMs, long durationMs, bool paused)
        {
            if (_stopped) return;
            int now = Environment.TickCount, pos = Ms(positionMs), dur = Ms(durationMs);
            var r = _ref;
            if (!_wsStarted)
            {
                _wsStarted = true; _wsSent = now; _wsPaused = paused;
                Fire(() => _watch.StartAsync(r, pos, dur, CancellationToken.None));
            }
            else if (paused != _wsPaused || now - _wsSent >= WatchProgressMs)
            {
                _wsSent = now; _wsPaused = paused;
                Fire(() => _watch.ProgressAsync(r, pos, dur, paused, CancellationToken.None));
            }
        }

        /// <summary>Stopped for the current playback, once (no-op when it never started or already stopped).</summary>
        void StopWatch(bool ended)
        {
            if (!_wsStarted) return;
            _wsStarted = false;
            int dur = Ms(_ctl.DurationMs), pos = ended ? dur : Ms(_ctl.LastPositionMs);
            var r = _ref;
            Fire(() => _watch.StopAsync(r, pos, dur, CancellationToken.None));
        }

        bool HasNext { get { return _episode != null && _req.Meta != null && EpisodeOrder.Next(_req.Meta.Videos, _episode.Id) != null; } }

        void HideNextCard() { _nextEnd = 0; _nextCard.Hide(); }

        /// <summary>The next-episode card: appears when a series episode ends, counts down, then plays the next one.</summary>
        void UpdateNextCard(PlayerStatus st)
        {
            if (st != PlayerStatus.Ended) { _nextCancelled = false; if (_nextEnd != 0) HideNextCard(); return; }
            StopWatch(true);
            int now = Environment.TickCount;
            if (_nextEnd == 0)
            {
                if (_nextCancelled || _busyNext || !HasNext) return;
                _nextEnd = now + Theme.PlayerNextSeconds * 1000;
                if (_nextEnd == 0) _nextEnd = 1;
                _nextCard.Show();
            }
            int left = _nextEnd - now;
            if (left <= 0) { HideNextCard(); var _ = PlayNextEpisode(); return; }
            string t = "Next episode in " + ((left + 999) / 1000) + " s";
            if (_nextText.Text != t) _nextText.Text = t;
        }

        /// <summary>Overlay controls follow the title: Next Episode when the series has one, Other versions when there are several.</summary>
        void SetControls()
        {
            bool next = _episode != null && _req.Meta != null && EpisodeOrder.Next(_req.Meta.Videos, _episode.Id) != null;
            _ov.SetControls(next, _versions.Count > 1);
            BuildControls();
        }

        void BuildControls()
        {
            foreach (var c in _row.Children.ToList()) { _row.Remove(c); c.Dispose(); }
            var pills = new List<View>();
            int x = Theme.PlayerControlX, y = Theme.PlayerControlY;
            _playIcon = null;
            foreach (var c in _ov.Controls)
            {
                string icon = null, label = null;
                switch (c)
                {
                    case PlayerControl.PlayPause: icon = "pause"; break;
                    case PlayerControl.Back10: icon = "back10"; break;
                    case PlayerControl.Forward10: icon = "fwd10"; break;
                    case PlayerControl.AudioSubtitles: icon = "audio_subs"; label = "Audio & Subtitles"; break;
                    case PlayerControl.NextEpisode: icon = "next_ep"; label = "Next Episode"; break;
                    default: icon = "versions"; label = "Other versions"; break;
                }
                int w = Theme.PlayerControlIconOnlyW + (label == null ? 0 : label.Length * Theme.PlayerControlCharW + Theme.PlayerControlLabelPad);
                var pill = new View { BackgroundColor = Col(Theme.TextPrimary, Theme.PlayerFocusAlpha), Position = new Position(x, y), Size = new Size(w, Theme.PlayerControlH), CornerRadius = Theme.PlayerControlRadius };
                pill.Hide();
                _row.Add(pill);
                pills.Add(pill);
                var ic = Icon(icon, x + Theme.PlayerControlIconInset, y + (Theme.PlayerControlH - Theme.PlayerControlIcon) / 2, Theme.PlayerControlIcon, Theme.PlayerControlIcon);
                _row.Add(ic);
                if (c == PlayerControl.PlayPause) { _playIcon = ic; _lastPaused = false; }
                if (label != null)
                {
                    var t = UiKit.PxLabel(label, Theme.PlayerControlLabelSize, Theme.TextPrimary, x + Theme.PlayerControlIconOnlyW - Theme.PlayerControlLabelGap, y,
                        w - Theme.PlayerControlIconOnlyW + Theme.PlayerControlLabelGap, Theme.PlayerControlH);
                    t.VerticalAlignment = VerticalAlignment.Center;
                    _row.Add(t);
                }
                x += w + Theme.PlayerControlGap;
            }
            _ctlPills = pills.ToArray();
        }

        void UpdateTitles()
        {
            _title.Text = _title0;
            _subTitle.Text = _episode != null ? _req.Title : "";
        }

        // ---------- tracks and subtitles ----------

        void OnSourceStart()
        {
            _tracksRead = false;
            if (_subKind == TrackKind.External && _subIdx >= 0 && _subIdx < _extSubs.Count) _wantLang = _extSubs[_subIdx].Lang;
            _subKind = TrackKind.Off; _subIdx = -1; _audioIdx = -1;
            _display.Clear();
            _loadGen++;
            Uri u;
            _host = _ctl.Current != null && Uri.TryCreate(_ctl.Current.Stream.Url, UriKind.Absolute, out u) ? u.Scheme + "://" + u.Host : "";
            BuildMenus();
        }

        void ReadTracks()
        {
            _tracksRead = true;
            _audioIdx = _player.SelectedAudio;
            BuildMenus();
        }

        void BuildMenus()
        {
            _audioEntries = TrackMenu.Audio(_tracksRead ? _player?.AudioTracks : null);
            _subEntries = TrackMenu.Subtitles(_tracksRead ? _player?.SubtitleTracks : null, _extSubs);
            PushTracks();
            if (_wantLang != null && _tracksRead && _extReady)
            {
                string lang = _wantLang;
                _wantLang = null;
                for (int i = 0; i < _subEntries.Count; i++)
                    if (_subEntries[i].Kind == TrackKind.External && string.Equals(_extSubs[_subEntries[i].Index].Lang, lang, StringComparison.OrdinalIgnoreCase))
                    {
                        ApplySubtitleRow(i);
                        break;
                    }
            }
        }

        int AudioRow()
        {
            for (int i = 0; i < _audioEntries.Count; i++) if (_audioEntries[i].Index == _audioIdx) return i;
            return 0;
        }

        int SubRow()
        {
            for (int i = 0; i < _subEntries.Count; i++)
                if (_subEntries[i].Kind == _subKind && (_subKind == TrackKind.Off || _subEntries[i].Index == _subIdx)) return i;
            return 0;
        }

        void PushTracks() { _ov.SetTracks(_audioEntries.Count, AudioRow(), _subEntries.Count, SubRow()); }

        void FetchExternal()
        {
            var cur = _ctl.Current;
            _subsFor = cur;
            _extReady = false;
            _extSubs = new SubtitleItem[0];
            int gen = ++_subGen;
            if (cur == null) { _extReady = true; return; }
            var _ = LoadExternalList(cur, gen);
        }

        async Task LoadExternalList(StreamChoice cur, int gen)
        {
            IReadOnlyList<SubtitleItem> l = null;
            try { l = await _svc.Data.GetSubtitlesAsync(_req.Profile, _req.Type, _episode?.Id ?? _req.MetaId, cur.Stream, CancellationToken.None); }
            catch (Exception) { }
            if (_stopped || gen != _subGen) return;
            _extSubs = l ?? new SubtitleItem[0];
            _extReady = true;
            BuildMenus();
        }

        void ApplySubtitleRow(int row)
        {
            if (row < 0 || row >= _subEntries.Count) return;
            var e = _subEntries[row];
            int gen = ++_loadGen;
            _display.Clear();
            switch (e.Kind)
            {
                case TrackKind.Embedded:
                    _player.SelectSubtitle(e.Index);
                    _subKind = TrackKind.Embedded; _subIdx = e.Index;
                    break;
                case TrackKind.External:
                    _player.SelectSubtitle(-1);
                    _subKind = TrackKind.Off; _subIdx = -1;
                    var item = e.Index < _extSubs.Count ? _extSubs[e.Index] : null;
                    if (item != null) { var _ = LoadSubtitle(item.Url, e.Index, gen); }
                    break;
                default:
                    _player.SelectSubtitle(-1);
                    _subKind = TrackKind.Off; _subIdx = -1;
                    break;
            }
            PushTracks();
        }

        async Task LoadSubtitle(string url, int extIndex, int gen)
        {
            try
            {
                var cues = await SubtitleLoader.LoadAsync(url, Http, CancellationToken.None);
                if (_stopped || gen != _loadGen) return;
                _display.SetCues(cues);
                _subKind = TrackKind.External; _subIdx = extIndex;
                PushTracks();
            }
            catch (Exception ex)
            {
                if (!_stopped && gen == _loadGen) LogLine("subtitle load failed " + ex.GetType().Name);
            }
        }

        string SubMode()
        {
            return _subKind == TrackKind.Embedded ? "embedded" : _subKind == TrackKind.External ? "external" : "off";
        }

        // ---------- next episode ----------

        void Note(string text)
        {
            _note = text;
            _noteUntil = Environment.TickCount + Theme.PlayerMessageMs;
        }

        async Task PlayNextEpisode()
        {
            if (_busyNext) return;
            _busyNext = true;
            try
            {
                var next = _episode == null || _req.Meta == null ? null : EpisodeOrder.Next(_req.Meta.Videos, _episode.Id);
                if (next == null) { Note("No next episode"); return; }
                var streams = await _svc.Data.GetStreamsAsync(_req.Profile, _req.Type, next.Id, CancellationToken.None);
                if (_stopped) return;
                var pick = StreamPicker.Pick(streams);
                if (pick.AutoPick == null) { Note(pick.NoPlayableReason ?? "No playable stream"); return; }
                StopWatch(false);
                HideNextCard();
                _nextCancelled = false;
                _episode = next;
                _ref = RefFor(next);
                _pick = pick;
                _versions = VersionsOf(pick);
                _title0 = PlayerText.EpisodeLine(next);
                UpdateTitles();
                _subsFor = null;
                _ctl.Open(PlaySource.From(pick.AutoPick, _title0), pick, Other(_player.Name), 0);
                SetControls();
            }
            catch (Exception ex) { Note(AppServices.Message(ex)); }
            finally { _busyNext = false; }
        }

        // ---------- commands ----------

        void Execute(OverlayCommand c)
        {
            switch (c)
            {
                case OverlayCommand.TogglePlay: _ctl.TogglePlayPause(); break;
                case OverlayCommand.Play: _ctl.Play(); break;
                case OverlayCommand.Pause: _ctl.Pause(); break;
                case OverlayCommand.SeekBack: _ctl.Seek(-1); break;
                case OverlayCommand.SeekForward: _ctl.Seek(1); break;
                case OverlayCommand.ShowTracks: OpenPanel(1); break;
                case OverlayCommand.ShowVersions: OpenPanel(2); break;
                case OverlayCommand.ClosePanel: ClosePanel(); break;
                case OverlayCommand.ApplyAudio:
                    if (_ov.CommandIndex < _audioEntries.Count)
                    {
                        var a = _audioEntries[_ov.CommandIndex];
                        _player.SelectAudio(a.Index);
                        _audioIdx = a.Index;
                        PushTracks();
                    }
                    break;
                case OverlayCommand.ApplySubtitle: ApplySubtitleRow(_ov.CommandIndex); break;
                case OverlayCommand.SwitchVersion:
                    ClosePanel();
                    if (_ov.CommandIndex < _versions.Count) _ctl.Switch(_versions[_ov.CommandIndex]);
                    break;
                case OverlayCommand.NextEpisode: var _ = PlayNextEpisode(); break;
                case OverlayCommand.Retry: _ctl.RetryCurrent(); break;
                case OverlayCommand.NextVersion: _ctl.RetryStream(); break;
                case OverlayCommand.SwitchEngine: _ctl.Retry(_ctl.OtherEngine); break;
                case OverlayCommand.Exit: _svc.Pop(); break;
            }
        }

        void CompleteTweens()
        {
            _fade?.Complete();
            _slide?.Complete();
        }

        public override bool OnKey(KeyAction action)
        {
            if (_stopped) return false;
            if (_nextEnd != 0 && (action == KeyAction.Select || action == KeyAction.Back))
            {
                HideNextCard();
                if (action == KeyAction.Select) { var _ = PlayNextEpisode(); } else _nextCancelled = true;
                return true;
            }
            switch (action)
            {
                case KeyAction.None: return false;
                case KeyAction.ToggleFps:
                    _debugOn = !_debugOn;
                    if (_debugOn) _debug.Show(); else _debug.Hide();
                    return true;
                case KeyAction.Stop: // debug: switch engine
                    _ctl.Retry(Other(_player.Name));
                    return true;
                case KeyAction.Back: return !Back();
            }
            CompleteTweens();
            _ov.SetVersions(_versions.Count, CurrentVersion());
            Execute(_ov.OnKey(action));
            Refresh();
            return true;
        }

        /// <summary>Feeds Back to the overlay; true when the player should exit (the stack pops).</summary>
        bool Back()
        {
            CompleteTweens();
            var c = _ov.OnKey(KeyAction.Back);
            if (c == OverlayCommand.Exit) return true;
            Execute(c);
            Refresh();
            return false;
        }

        public override bool OnBack()
        {
            if (_stopped) return false;
            if (_nextEnd != 0) { HideNextCard(); _nextCancelled = true; return true; }
            return !Back();
        }

        // ---------- panels ----------

        void OpenPanel(int kind)
        {
            _slide?.Complete();
            _panelKind = kind;
            _hdr0.Hide(); _hdr1.Hide(); _hdrV.Hide();
            if (kind == 1) { _hdr0.Show(); _hdr1.Show(); } else _hdrV.Show();
            _scrimRoot.Show();
            _panel.PositionX = Theme.PlayerW;
            RenderPanel();
            _slide = new Tween(Theme.PlayerPanelSlideMs, a => Tween.To(a, _panel, "PositionX", Theme.PlayerPanel[0]), () => _panel.PositionX = Theme.PlayerPanel[0]);
        }

        void ClosePanel()
        {
            if (_panelKind == 0) return;
            _slide?.Complete();
            _panelKind = 0;
            _slide = new Tween(Theme.PlayerPanelSlideMs, a => Tween.To(a, _panel, "PositionX", Theme.PlayerW), () => { _panel.PositionX = Theme.PlayerW; if (_panelKind == 0) _scrimRoot.Hide(); });
        }

        static int TopFor(int sel) { return Math.Max(0, sel - (PlayerOverlay.PanelRows - 1)); }

        void RenderColumn(Row[] rows, IReadOnlyList<string> labels, int top, int sel, int focusRow)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                int idx = top + i;
                var r = rows[i];
                if (idx >= labels.Count) { r.Pill.Hide(); r.Check.Hide(); r.Text.Hide(); continue; }
                bool focused = idx == focusRow, use = idx == sel;
                r.Text.Text = labels[idx];
                r.Text.TextColor = UiKit.Rgb(focused || use ? Theme.TextPrimary : Theme.TextSecondary);
                SetBold(r.Text, focused);
                r.Text.Show();
                if (focused) r.Pill.Show(); else r.Pill.Hide();
                if (use) r.Check.Show(); else r.Check.Hide();
            }
        }

        void RenderPanel()
        {
            if (_panelKind == 1)
            {
                bool tracks = _ov.Focus == OverlayFocus.Tracks;
                int ar = AudioRow(), sr = SubRow();
                RenderColumn(_rows0, _audioEntries.Select(e => e.Label).ToList(), _ov.PanelColumn == 0 ? _ov.PanelTop : TopFor(ar), ar, tracks && _ov.PanelColumn == 0 ? _ov.PanelRow : -1);
                RenderColumn(_rows1, _subEntries.Select(e => e.Label).ToList(), _ov.PanelColumn == 1 ? _ov.PanelTop : TopFor(sr), sr, tracks && _ov.PanelColumn == 1 ? _ov.PanelRow : -1);
            }
            else if (_panelKind == 2)
            {
                RenderColumn(_rowsV, _versions.Select(v => PlayerText.VersionLabel(v.Label)).ToList(), _ov.VersionTop, CurrentVersion(),
                    _ov.Focus == OverlayFocus.Versions ? _ov.VersionRow : -1);
            }
        }

        // ---------- refresh ----------

        void LogLine(string text)
        {
            try
            {
                File.AppendAllText(System.IO.Path.Combine(_svc.DataDir, "player.log"),
                    DateTime.Now.ToString("o") + " engine=" + _player.Name + " " + text + "\n");
            }
            catch (Exception) { }
        }

        void Refresh()
        {
            if (_stopped || _ctl == null) return;
            var st = _ctl.Status;
            if (st == PlayerStatus.Opening && _lastStatus != PlayerStatus.Opening) OnSourceStart();
            _lastStatus = st;
            if (st == PlayerStatus.Failed)
            {
                if (!_failedShown)
                {
                    _failedShown = true;
                    _ov.ShowError(_ctl.NextStream != null, _ctl.OtherEngine != null);
                    LogLine("error=" + _ctl.ErrorCode + " host=" + _host);
                }
            }
            else if (_failedShown)
            {
                _failedShown = false;
                _ov.ClearError();
            }
            if ((st == PlayerStatus.Playing || st == PlayerStatus.Paused) && !_tracksRead) ReadTracks();
            UpdateNextCard(st);
            if (_ctl.Current != null && !ReferenceEquals(_ctl.Current, _subsFor)) FetchExternal();
            _ov.SetVersions(_versions.Count, CurrentVersion());
            _ov.Update(st);
            Render(st);
        }

        void Render(PlayerStatus st)
        {
            long now = Environment.TickCount;

            // overlay fade and subtitle lift
            if (_ov.Visible != _uiVisible)
            {
                _uiVisible = _ov.Visible;
                _fade?.Complete();
                float to = _uiVisible ? Theme.Opaque : 0f;
                _fade = new Tween(Theme.PlayerFadeMs, a => Tween.To(a, _ui, "Opacity", to), () => _ui.Opacity = to);
            }
            var sb = Theme.PlayerSubtitle;
            _sub.PositionY = _uiVisible ? sb[1] - Theme.PlayerSubtitleShift : sb[1];
            string stext = _display.Text(_ctl.PositionMs, now);
            if (_sub.Text != stext) _sub.Text = stext;

            // bar
            var tr = Theme.PlayerTrack;
            long d = _ctl.DurationMs, pos = _ctl.PositionMs;
            int fw = d > 0 ? (int)(tr[2] * Math.Min(1.0, Math.Max(0.0, (double)pos / d))) : 0;
            _fill.Size = new Size(fw, tr[3]);
            bool barFocus = _ov.Focus == OverlayFocus.Bar;
            int dd = barFocus ? Theme.PlayerDotFocused : Theme.PlayerDot;
            _dot.Size = new Size(dd, dd);
            _dot.CornerRadius = dd / 2f;
            _dot.Position = new Position(tr[0] + fw - dd / 2, Theme.PlayerDotCenterY - dd / 2);
            _remaining.Text = PlayerText.Remaining(pos, d);
            if (_ov.BubbleVisible(_ctl.Seeking))
            {
                int bx = Math.Max(tr[0], Math.Min(tr[0] + tr[2] - Theme.PlayerBubbleW, tr[0] + fw - Theme.PlayerBubbleW / 2));
                _bubble.Position = new Position(bx, tr[1] - Theme.PlayerBubbleGap - Theme.PlayerBubbleH);
                _bubbleText.Text = PlayerText.Time(pos);
                _bubble.Show();
            }
            else _bubble.Hide();

            // back arrow and controls
            if (_ov.Focus == OverlayFocus.BackArrow) _ringBack.Show(); else _ringBack.Hide();
            for (int i = 0; i < _ctlPills.Length; i++)
            {
                if (_ov.Focus == OverlayFocus.Controls && i == _ov.ControlIndex) _ctlPills[i].Show(); else _ctlPills[i].Hide();
            }
            bool paused = st == PlayerStatus.Paused || st == PlayerStatus.Ended || st == PlayerStatus.Failed;
            if (_playIcon != null && paused != _lastPaused)
            {
                _lastPaused = paused;
                _playIcon.ResourceUrl = _svc.ImagePath("res/ui/" + (paused ? "play" : "pause") + ".png");
            }

            // spinner
            bool spin = (st == PlayerStatus.Opening || st == PlayerStatus.Buffering) && st != PlayerStatus.Failed;
            if (spin != _spinOn) { _spinOn = spin; if (spin) { _spinner.Show(); StartSpin(); } else { _spinner.Hide(); StopSpin(); } }

            if (_panelKind != 0) RenderPanel();
            RenderError(st);

            string msg = now < _noteUntil ? _note : st == PlayerStatus.Ended ? "The end" : "";
            if (_msg.Text != msg) _msg.Text = msg;

            if (_debugOn)
            {
                _debug.Text = _player.Name + " | " + st + " | buf " + _ctl.BufferingPercent + "% | err " + (_ctl.ErrorCode ?? "-") + " | " + _host
                    + " | " + (pos / 1000) + "/" + (d / 1000) + " s | sub " + SubMode();
            }
        }

        void RenderError(PlayerStatus st)
        {
            if (_ov.Focus != OverlayFocus.Error || st != PlayerStatus.Failed) { _card.Hide(); return; }
            _errDetail.Text = "Error " + (_ctl.ErrorCode ?? "Unknown") + " · engine " + _player.Name;
            _errNext.Text = _ctl.NextStream != null ? "Next version: " + PlayerText.VersionLabel(_ctl.NextStream.Label) : "";
            var acts = _ov.ErrorActions;
            int n = acts.Count, total = n * Theme.PlayerErrorBtnW + (n - 1) * Theme.PlayerErrorBtnGap;
            int x = (Theme.PlayerErrorCard[2] - total) / 2;
            for (int i = 0; i < _errBtn.Length; i++)
            {
                if (i >= n) { _errBtn[i].Hide(); continue; }
                bool f = i == _ov.ErrorIndex;
                _errBtn[i].Position = new Position(x + i * (Theme.PlayerErrorBtnW + Theme.PlayerErrorBtnGap), Theme.PlayerErrorBtnY);
                _errBtn[i].BackgroundColor = UiKit.Rgb(f ? Theme.TextPrimary : Theme.PlayerErrorBtnFill);
                _errBtnText[i].TextColor = UiKit.Rgb(f ? Theme.Background : Theme.TextPrimary);
                _errBtnText[i].Text = acts[i] == ErrorAction.Retry ? "Retry" : acts[i] == ErrorAction.NextVersion ? "Next version" : "Switch engine";
                _errBtn[i].Show();
            }
            _card.Show();
        }

        /// <summary>One turn per PlayerSpinnerMs, looping, about Z (Orientation key frames: a single 360 degree step is the identity).</summary>
        void StartSpin()
        {
            if (_spin != null) return;
            try
            {
                var a = new Animation(Theme.PlayerSpinnerMs);
                var kf = new KeyFrames();
                const int steps = 4;
                for (int i = 0; i <= steps; i++) kf.Add(i / (float)steps, new Rotation(new Radian(new Degree(360f * i / steps)), Vector3.ZAxis));
                a.AnimateBetween(_spinner, "orientation", kf, Animation.Interpolation.Linear, new AlphaFunction(AlphaFunction.BuiltinFunctions.Linear));
                a.Looping = true;
                a.Play();
                _spin = a;
            }
            catch (Exception) { }
        }

        void StopSpin()
        {
            try { _spin?.Stop(); } catch (Exception) { }
            _spin = null;
        }

        /// <summary>Called by the stack when the screen is popped: stop and release the engine.</summary>
        public override void Hide()
        {
            base.Hide();
            if (_stopped) return;
            _stopped = true;
            _uiTick.Stop();
            StopSpin();
            StopWatch(false);
            _ctl.Stop();
            _ctl.Detach();
            _player.Dispose();
        }
    }
}
