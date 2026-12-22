using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AIOSflix.Core.Data;
using AIOSflix.Core.Focus;
using AIOSflix.Core.Home;
using AIOSflix.Core.Playback;
using AIOSflix.Tv.Player;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;

namespace AIOSflix.Tv.Ui
{
    /// <summary>
    /// Home: billboard (first title of the first row; first focus stop once that row has data), top bar (avatar, search, tabs,
    /// mark) and one row per catalog (first 10). Only 3 row views exist (above, current,
    /// below-peek) and are recycled on Up/Down; metas per row are cached as data only. Left/Right slide the posters and
    /// crossfade the card; Up/Down slide the rows. A key during an animation completes it first (nothing is dropped).
    /// "Continue Watching" and "Next Up" (T5) come first when non-empty: rows made from the watch state, with a red progress
    /// bar under each poster; Select on them resumes. Their posters are filled in from the metas afterwards.
    /// </summary>
    public sealed class HomeScreen : Screen
    {
        public override string SpecId => "home";

        readonly AppServices _svc;
        readonly OpenedProfile _op;
        readonly IReadOnlyList<CatalogDef> _cats;
        readonly int _n;
        readonly RowsOfRows _nav;
        readonly IReadOnlyList<MetaPreview>[] _metas;
        readonly string[] _err;
        readonly bool[] _loading;
        readonly int[] _col;
        readonly RowView[] _v = new RowView[Theme.RowViews]; // above, current, below-peek
        readonly List<Tween> _tweens = new List<Tween>();
        readonly string[] _tabs = new string[Theme.TopTabNames.Length];
        readonly TextLabel[] _tabLabels = new TextLabel[Theme.TopTabNames.Length];
        readonly View _pill;
        readonly ImageView _search;
        readonly Billboard _bb;
        readonly bool _fourth;
        readonly IReadOnlyList<ResumeItem>[] _items; // per row: the watch-state items of a Continue Watching / Next Up row, else null
        readonly IReadOnlyList<float>[] _prog;
        readonly IReadOnlyList<ResumeItem> _resume, _nextUp;
        readonly SynchronizationContext _ui = SynchronizationContext.Current;
        bool _fell;
        bool _inBb, _bbShown, _moved; // billboard has focus / is on screen (row 0 then peeks below it) / a key was pressed
        int _bbBtn; // 0 Play, 1 More Info

        public HomeScreen(AppServices svc, OpenedProfile op, string profileName, int avatarIndex, IReadOnlyList<CatalogDef> catalogs,
            IReadOnlyList<ResumeItem> resume = null, IReadOnlyList<ResumeItem> nextUp = null)
        {
            _svc = svc;
            _op = op;
            _resume = resume ?? new ResumeItem[0];
            _nextUp = nextUp ?? new ResumeItem[0];
            var all = new List<CatalogDef>();
            var lists = new List<IReadOnlyList<ResumeItem>>(); // parallel to all: the watch-state items of a row, null for catalogs
            if (_resume.Count > 0) { all.Add(new CatalogDef("movie", "resume", "Continue Watching", null)); lists.Add(_resume); }
            if (_nextUp.Count > 0) { all.Add(new CatalogDef("series", "nextup", "Next Up", null)); lists.Add(_nextUp); }
            foreach (var c in catalogs) { all.Add(c); lists.Add(null); }
            _cats = all;
            _n = Math.Min(all.Count, Theme.MaxRows);
            _metas = new IReadOnlyList<MetaPreview>[_n];
            _items = new IReadOnlyList<ResumeItem>[_n];
            _prog = new IReadOnlyList<float>[_n];
            for (int i = 0; i < _n; i++)
            {
                var src = lists[i];
                if (src == null) continue;
                _items[i] = src;
                _metas[i] = src.Select(x => new MetaPreview(x.MetaId, x.Type, x.Name, x.Image, null, x.Image, null, null, null, null, null, null)).ToList();
                _prog[i] = src.Select(x => x.DurationMs > 0 ? Math.Min(1f, Math.Max(0f, x.PositionMs / (float)x.DurationMs)) : -1f).ToList();
            }
            _err = new string[_n];
            _loading = new bool[_n];
            _col = new int[_n];
            string fourth = HomeText.FourthTabLabel(catalogs);
            _fourth = fourth != null;
            var lens0 = new int[_n];
            for (int i = 0; i < _n; i++) lens0[i] = _metas[i] == null ? 0 : _metas[i].Count;
            _nav = new RowsOfRows(lens0, new TopBar(Theme.TopTabNames.Length));
            _nav.TopBar.HideableVisible = _fourth;
            for (int i = 0; i < _tabs.Length; i++) _tabs[i] = Theme.TopTabNames[i];
            _tabs[3] = fourth ?? "";

            Root = new View { BackgroundColor = UiKit.Rgb(Theme.Background), Size = new Size(1920, 1080) };
            for (int i = 0; i < _v.Length; i++) { _v[i] = new RowView(svc); Root.Add(_v[i].Root); }
            if (_n == 0)
                Root.Add(UiKit.PxLabel("No catalogs", Theme.SynopsisSize, Theme.TextSecondary, Theme.RowTitleX, Theme.RowTitleY, Theme.RowTitleW, Theme.FocusedCard[1] - Theme.RowTitleY));
            _bb = new Billboard(svc);
            Root.Add(_bb.Root);
            _bb.Root.Hide();
            BindAbove(_v[0], -1);
            Bind(_v[1], 0, true, 0);
            Bind(_v[2], 1, false, Theme.RowPitch);

            // top bar, drawn last (no background) so rows slide under it
            var av = Theme.TopAvatar;
            var avatar = new ImageView { Position = new Position(av[0], av[1]), Size = new Size(av[2], av[3]), CornerRadius = Theme.TopAvatarRadius };
            UiKit.SetImage(avatar, svc.Avatar(avatarIndex), av[2], av[3]);
            var cr = Theme.TopCaret;
            _search = new ImageView { ResourceUrl = svc.ImagePath("res/ui/search.png") };
            _pill = new View();
            Root.Add(avatar);
            Root.Add(new ImageView { ResourceUrl = svc.ImagePath("res/ui/caret.png"), Position = new Position(cr[0], cr[1]), Size = new Size(cr[2], cr[3]) });
            Root.Add(_search);
            Root.Add(_pill);
            for (int i = 0; i < _tabLabels.Length; i++)
            {
                _tabLabels[i] = UiKit.PxLabel(_tabs[i], Theme.TopTabSizeRest, Theme.TopTabTextRest, 0, 0, 0, 0);
                _tabLabels[i].VerticalAlignment = VerticalAlignment.Center;
                if (i == 3 && !_fourth) _tabLabels[i].Hide();
                Root.Add(_tabLabels[i]);
            }
            var mk = Theme.TopMark;
            Root.Add(new ImageView { ResourceUrl = svc.ImagePath("res/ui/mark.png"), Position = new Position(mk[0], mk[1]), Size = new Size(mk[2], mk[3]) });
            UpdateBar();

            Fetch(0);
            Fetch(1);
            svc.WatchFellBack += () => { _fell = true; if (_ui != null) _ui.Post(_ => Announce(), null); else Announce(); };
            for (int i = 0; i < _n; i++) if (_items[i] != null) Enrich(i);
            BbRefresh();
        }

        /// <summary>Posters (and text) of a watch-state row come from the metas; a failed meta keeps the entry as it is.</summary>
        async void Enrich(int row)
        {
            var src = _items[row];
            var metas = _metas[row].ToList();
            try
            {
                var got = await Task.WhenAll(src.Select(async x =>
                {
                    try { return (await _svc.Data.GetMetaAsync(_op, x.Type, x.MetaId, CancellationToken.None)).Preview; }
                    catch (Exception) { return null; }
                }));
                for (int i = 0; i < got.Length; i++)
                    if (got[i] != null) metas[i] = got[i] with { Name = src[i].Name ?? got[i].Name };
                _metas[row] = metas;
                Refresh(row);
            }
            catch (Exception) { }
        }

        void Announce()
        {
            if (!_fell) return;
            _fell = false;
            Toast("Progress saved on this TV only");
        }

        bool _entered;

        public override void Show()
        {
            base.Show();
            if (!_entered)
            {
                // X-PICKER-TO-HOME: the Home fades in (BillboardImageFade timings; the screen stack hides the picker at once, so its fade-out is not shown)
                _entered = true;
                Root.Opacity = 0;
                _tweens.Add(new Tween(a => Tween.To(a, Root, "Opacity", Theme.Opaque, Theme.PickerToHomeBillboardImageFadeDelayMs, Theme.PickerToHomeBillboardImageFadeMs, Theme.PickerToHomeBillboardImageFadeCurve),
                    () => Root.Opacity = Theme.Opaque));
            }
            Announce();
        }

        // ---- top bar ----

        int Slot(int tab) { return tab == Theme.TopTabNames.Length - 1 && !_fourth ? tab - 1 : tab; }

        /// <summary>Text width of a tab: the spec box; the 4th tab's label varies, "My AIOSflix" is wider than "My Netflix".</summary>
        int TextW(int tab, bool focus)
        {
            if (tab == 3) return Math.Max((focus ? Theme.TopTabFocus : Theme.TopTabRest)[3][2], _tabs[3].Length * (focus ? Theme.TopTabCharWFocus : Theme.TopTabCharWRest));
            int w = (focus ? Theme.TopTabFocus : Theme.TopTabRest)[tab][2];
            return tab == 4 ? w * Theme.TopTabMyWidePct / 100 : w;
        }

        /// <summary>Text start x of a tab; the 5th is pushed right when a long 4th label would touch it.</summary>
        int TextX(int tab, bool focus)
        {
            int x = (focus ? Theme.TopTabFocus : Theme.TopTabRest)[Slot(tab)][0];
            if (tab == 4 && _fourth) x = Math.Max(x, TextX(3, focus) + TextW(3, focus) + (focus ? Theme.TopTabGapFocus : Theme.TopTabGapRest));
            return x;
        }

        /// <summary>Resting bar: grey pill under Home. Bar focused: everything scales up and the focused tab gets the white pill, dark text.</summary>
        void UpdateBar()
        {
            bool f = _nav.InTopBar;
            int sel = f ? _nav.TopBar.Index : 0;
            // x moves are animated when focus enters / leaves the bar (X-HOME-TO-TOPBAR) or the pill goes to another tab (X-TAB-SWITCH.PillSlide);
            // everything else (y, heights, colours) changes at once. The constructor's first call has no previous state, so it never animates.
            bool slide = f && _barF && sel != _barSel;
            bool anim = _barInit && f != _barF;
            _barInit = true;
            _barF = f;
            _barSel = sel;
            var setups = new List<Action<Animation>>();
            var finals = new List<Action>();
            // x of v: set now, or animated with (delay, dur, curve) and set exactly at the end (a key mid-move completes it, C0003)
            Action<View, float, int, int, float[]> moveX = (v, x, delay, dur, curve) =>
            {
                if (!anim) { v.PositionX = x; return; }
                setups.Add(a => Tween.To(a, v, "PositionX", x, delay, dur, curve));
                finals.Add(() => v.PositionX = x);
            };
            var pb = f ? Theme.TopPillFocus : Theme.TopPillRest;
            int pad = f ? Theme.TopPillPadFocus : Theme.TopPillPadRest;
            int pillX = TextX(sel, f) - pad, pillW = TextW(sel, f) + 2 * pad;
            _pill.PositionY = pb[1];
            if (slide)
            {
                // PillSlide moves the pill between tabs: left edge and width together
                setups.Add(a => Tween.To(a, _pill, "SizeWidth", pillW, Theme.TabSwitchPillSlideDelayMs, Theme.TabSwitchPillSlideMs, Theme.TabSwitchPillSlideCurve));
                finals.Add(() => _pill.SizeWidth = pillW);
                setups.Add(a => Tween.To(a, _pill, "PositionX", pillX, Theme.TabSwitchPillSlideDelayMs, Theme.TabSwitchPillSlideMs, Theme.TabSwitchPillSlideCurve));
                finals.Add(() => _pill.PositionX = pillX);
            }
            else
            {
                _pill.Size = new Size(pillW, pb[3]);
                // no PillLeftOut in the spec: leaving borrows TabsSpreadOut (it is the same bar shrinking)
                if (f) moveX(_pill, pillX, Theme.HomeToTopbarPillLeftInDelayMs, Theme.HomeToTopbarPillLeftInMs, Theme.HomeToTopbarPillLeftInCurve);
                else moveX(_pill, pillX, Theme.HomeToTopbarTabsSpreadOutDelayMs, Theme.HomeToTopbarTabsSpreadOutMs, Theme.HomeToTopbarTabsSpreadOutCurve);
            }
            _pill.CornerRadius = f ? Theme.TopPillRadiusFocus : Theme.TopPillRadiusRest;
            _pill.BackgroundColor = UiKit.Rgb(f ? Theme.PillWhite : Theme.PillGrey);
            var se = f ? Theme.TopSearchFocus : Theme.TopSearchRest;
            _search.PositionY = se[1];
            _search.Size = new Size(se[2], se[3]);
            if (f) moveX(_search, se[0], Theme.HomeToTopbarSearchIconInDelayMs, Theme.HomeToTopbarSearchIconInMs, Theme.HomeToTopbarSearchIconInCurve);
            else moveX(_search, se[0], Theme.HomeToTopbarSearchIconOutDelayMs, Theme.HomeToTopbarSearchIconOutMs, Theme.HomeToTopbarSearchIconOutCurve);
            for (int i = 0; i < _tabLabels.Length; i++)
            {
                var l = _tabLabels[i];
                l.PixelSize = f ? Theme.TopTabSizeFocus : Theme.TopTabSizeRest;
                l.PositionY = pb[1];
                l.Size = new Size(TextW(i, f) + 24, pb[3]);
                if (f) moveX(l, TextX(i, f), Theme.HomeToTopbarTabsSpreadInDelayMs, Theme.HomeToTopbarTabsSpreadInMs, Theme.HomeToTopbarTabsSpreadInCurve);
                else moveX(l, TextX(i, f), Theme.HomeToTopbarTabsSpreadOutDelayMs, Theme.HomeToTopbarTabsSpreadOutMs, Theme.HomeToTopbarTabsSpreadOutCurve);
                l.TextColor = UiKit.Rgb(!f ? Theme.TopTabTextRest : i == sel ? Theme.TopPillFocusText : Theme.TopTabTextFocus);
            }
            if (setups.Count == 0) return;
            _tweens.Add(new Tween(a => { foreach (var st in setups) st(a); }, () => { foreach (var fi in finals) fi(); }));
        }

        bool _barInit, _barF;
        int _barSel;

        // ---- billboard ----

        /// <summary>The billboard shows the first title of the first row, so it exists once that row has data.</summary>
        bool BbReady { get { return _n > 0 && _metas[0] != null && _metas[0].Count > 0; } }

        /// <summary>Shows the billboard with focus on Play; row 0 drops to its peek layout under it and the row below is hidden.</summary>
        void BbEnter()
        {
            _inBb = true;
            _bbShown = true;
            _bb.Bind(_metas[0][0]);
            _bb.SetFocus(_bbBtn);
            _bb.Root.Show();
            _v[1].Root.PositionY = Theme.RowPitch;
            _v[1].Layout(false);
            _v[2].Root.Hide();
        }

        /// <summary>Down from the billboard: back to the rows, row 0 focused again.</summary>
        void BbLeave()
        {
            _inBb = false;
            _bbShown = false;
            _bb.SetFocus(-1);
            // X-BILLBOARD-TO-ROWS: the page scrolls up one RowPitch (billboard out, row 0 in), the billboard fades, the first card fades in
            Bind(_v[1], 0, true, Theme.RowPitch);
            var bbRoot = _bb.Root;
            var row0 = _v[1];
            var below = _v[2];
            _tweens.Add(new Tween(a =>
            {
                Tween.To(a, row0.Root, "PositionY", 0, Theme.BillboardToRowsPageScrollDelayMs, Theme.BillboardToRowsPageScrollMs, Theme.BillboardToRowsPageScrollCurve);
                Tween.To(a, bbRoot, "PositionY", -Theme.RowPitch, Theme.BillboardToRowsPageScrollDelayMs, Theme.BillboardToRowsPageScrollMs, Theme.BillboardToRowsPageScrollCurve);
                Tween.To(a, bbRoot, "Opacity", 0, Theme.BillboardToRowsBillboardFadeDelayMs, Theme.BillboardToRowsBillboardFadeMs, Theme.BillboardToRowsBillboardFadeCurve);
            }, () =>
            {
                row0.Root.PositionY = 0;
                bbRoot.Hide();
                bbRoot.PositionY = 0;
                bbRoot.Opacity = Theme.Opaque;
                Bind(below, 1, false, Theme.RowPitch);
            }));
            row0.FadeCardIn(_tweens, Theme.BillboardToRowsCardFadeDelayMs, Theme.BillboardToRowsCardFadeMs, Theme.BillboardToRowsCardFadeCurve);
            row0.FadeTextIn(_tweens, Theme.BillboardToRowsCardMetaFadeDelayMs, Theme.BillboardToRowsCardMetaFadeMs, Theme.BillboardToRowsCardMetaFadeCurve);
        }

        /// <summary>Row 0 got data: feed the billboard; before any key the billboard takes the focus (first focus stop).</summary>
        void BbRefresh()
        {
            if (!BbReady) return;
            if (_bbShown) _bb.Bind(_metas[0][0]);
            else if (!_moved && !_nav.InTopBar && _nav.Row == 0 && _tweens.Count == 0) { _bbBtn = 0; BbEnter(); }
        }

        bool BbKey(KeyAction action)
        {
            if (action == KeyAction.Select)
            {
                if (_bbBtn == 0) PlayAt(0, 0);
                // More Info: no-op until 1.5 (detail page)
                return true;
            }
            Direction d;
            if (!KeyMap.TryDirection(action, out d)) return false;
            CompleteAll();
            _moved = true;
            switch (d)
            {
                case Direction.Left:
                case Direction.Right:
                    int b = d == Direction.Left ? 0 : 1;
                    if (b == _bbBtn) return false;
                    _bbBtn = b;
                    _bb.SetFocus(b);
                    return true;
                case Direction.Down:
                    BbLeave();
                    return true;
                default:
                    _inBb = false;
                    _bb.SetFocus(-1);
                    _nav.Move(Direction.Up);
                    UpdateBar();
                    return true;
            }
        }

        // ---- data ----

        string Status(int row)
        {
            if (_metas[row] != null) return _metas[row].Count == 0 ? "Nothing in this catalog." : "";
            return _err[row] ?? "Loading...";
        }

        async void Fetch(int row)
        {
            if (row < 0 || row >= _n || _metas[row] != null || _loading[row]) return;
            _loading[row] = true;
            _err[row] = null;
            try
            {
                var got = await _svc.Data.GetMetasAsync(_op, _cats[row], 0, CancellationToken.None);
                _metas[row] = HomeBadges.IsTop10(_cats[row]) ? got.Take(Theme.Top10Max).ToList() : got;
            }
            catch (Exception ex) { _err[row] = AppServices.Message(ex); }
            _loading[row] = false;
            Refresh(row);
        }

        /// <summary>A row's data arrived (or failed): lengths for the focus model, and a rebind if a view shows that row.</summary>
        void Refresh(int row)
        {
            CompleteAll();
            var lens = new int[_n];
            for (int i = 0; i < _n; i++) lens[i] = _metas[i] == null ? 0 : _metas[i].Count;
            _nav.SetRows(lens);
            foreach (var v in _v)
                if (v.Row == row)
                {
                    v.Metas = _metas[row];
                    v.Progress = _prog[row];
                    v.StatusText = Status(row);
                    v.Layout(v.Focused);
                }
            if (row == 0) BbRefresh();
        }

        // ---- row views ----

        void Bind(RowView v, int row, bool focused, int y)
        {
            v.Root.PositionY = y;
            if (row < 0 || row >= _n)
            {
                v.Row = -1;
                v.Metas = null;
                v.Progress = null;
                v.Root.Hide();
                return;
            }
            v.Row = row;
            v.Top10 = HomeBadges.IsTop10(_cats[row]);
            v.Title = _cats[row].Name;
            v.Metas = _metas[row];
            v.Progress = _prog[row];
            v.StatusText = Status(row);
            v.Col = _col[row];
            v.Root.Opacity = Theme.Opaque;
            v.Root.Show();
            v.Layout(focused);
        }

        /// <summary>The above view waits in focused layout, invisible, above the screen.</summary>
        void BindAbove(RowView v, int row)
        {
            Bind(v, row, true, -Theme.RowPitch);
            v.Root.Opacity = 0;
            v.Root.Hide();
        }

        void CompleteAll()
        {
            var list = _tweens.ToArray();
            _tweens.Clear();
            foreach (var t in list) t.Complete();
        }

        void MoveColumn(bool right)
        {
            var cur = _v[1];
            _col[_nav.Row] = _nav.Column;
            cur.Col = _nav.Column;
            cur.Step(right, _tweens);
        }

        void MoveRow(bool down)
        {
            int row = _nav.Row;
            RowView above = _v[0], cur = _v[1], below = _v[2];
            if (down)
            {
                _v[0] = cur; _v[1] = below; _v[2] = above;
                Bind(below, row, true, Theme.RowPitch);
                _tweens.Add(new Tween(a => // was Tween(Theme.RowSlideMs, ...) ease-out; now X-ROW-TO-ROW RowScroll
                {
                    Tween.To(a, below.Root, "PositionY", 0, Theme.RowToRowRowScrollDelayMs, Theme.RowToRowRowScrollMs, Theme.RowToRowRowScrollCurve);
                    Tween.To(a, cur.Root, "PositionY", -Theme.RowPitch, Theme.RowToRowRowScrollDelayMs, Theme.RowToRowRowScrollMs, Theme.RowToRowRowScrollCurve);
                    Tween.To(a, cur.Root, "Opacity", 0, Theme.RowToRowRowScrollDelayMs, Theme.RowToRowRowScrollMs, Theme.RowToRowRowScrollCurve);
                }, () =>
                {
                    below.Root.PositionY = 0;
                    BindAbove(cur, cur.Row);
                    Bind(above, row + 1, false, Theme.RowPitch); // freed view becomes the new peek row
                }));
                below.FadeTextIn(_tweens, Theme.RowToRowMetaFadeDelayMs, Theme.RowToRowMetaFadeMs, Theme.RowToRowMetaFadeCurve); // meta + synopsis are one layer: meta timings
            }
            else
            {
                _v[0] = below; _v[1] = above; _v[2] = cur;
                below.Root.Hide();
                Bind(above, row, true, -Theme.RowPitch);
                above.Root.Opacity = 0;
                _tweens.Add(new Tween(a => // was Tween(Theme.RowSlideMs, ...) ease-out; now X-ROW-TO-ROW RowScrollUp
                {
                    Tween.To(a, above.Root, "PositionY", 0, Theme.RowToRowRowScrollUpDelayMs, Theme.RowToRowRowScrollUpMs, Theme.RowToRowRowScrollUpCurve);
                    Tween.To(a, above.Root, "Opacity", Theme.Opaque, Theme.RowToRowRowScrollUpDelayMs, Theme.RowToRowRowScrollUpMs, Theme.RowToRowRowScrollUpCurve);
                    Tween.To(a, cur.Root, "PositionY", Theme.RowPitch, Theme.RowToRowRowScrollUpDelayMs, Theme.RowToRowRowScrollUpMs, Theme.RowToRowRowScrollUpCurve);
                }, () =>
                {
                    above.Root.PositionY = 0;
                    above.Root.Opacity = Theme.Opaque;
                    Bind(cur, cur.Row, false, Theme.RowPitch);
                    BindAbove(below, row - 1); // freed view becomes the new above row
                }));
                above.FadeTextIn(_tweens, Theme.RowToRowMetaFadeDelayMs, Theme.RowToRowMetaFadeMs, Theme.RowToRowMetaFadeCurve);
            }
            Fetch(row);
            Fetch(row + 1);
        }

        bool _opening;

        /// <summary>Select on a card: a watch-state card resumes its item; a movie plays from its saved position; a series plays its
        /// resume / next-up episode, else the first episode.</summary>
        void PlayFocused() { PlayAt(_nav.Row, _nav.Column); }

        async void PlayAt(int row, int col)
        {
            if (_opening || _n == 0) return;
            var list = _metas[row];
            if (list == null || col >= list.Count) return;
            var m = list[col];
            if (m.Type != "movie" && m.Type != "series") return;
            var hint = _items[row] != null ? _items[row][col]
                : _resume.Concat(_nextUp).FirstOrDefault(x => x.MetaId == m.Id && (m.Type == "series" || x.VideoId == m.Id));
            _opening = true;
            try
            {
                MetaDetail meta = null;
                Video ep = null;
                string videoId = m.Id;
                if (m.Type == "series")
                {
                    meta = await _svc.Data.GetMetaAsync(_op, m.Type, m.Id, CancellationToken.None);
                    ep = (hint == null ? null : meta.Videos.FirstOrDefault(v => v.Id == hint.VideoId)) ?? EpisodeOrder.First(meta.Videos);
                    if (ep == null) { Toast("No episodes"); return; }
                    if (hint != null && hint.VideoId != ep.Id) hint = null;
                    videoId = ep.Id;
                }
                var streams = await _svc.Data.GetStreamsAsync(_op, m.Type, videoId, CancellationToken.None);
                var pick = StreamPicker.Pick(streams);
                if (pick.AutoPick == null) { Toast(pick.NoPlayableReason); return; }
                long start = hint == null ? 0 : ResumeRules.ResumePositionMs(hint.PositionMs, hint.DurationMs);
                _svc.WatchFor(_op);
                _svc.Local?.Describe(m.Id, m.Name, m.Poster);
                _svc.Push(new PlayerScreen(_svc, new PlayRequest(_op, m.Type, m.Id, m.Name, meta, ep, pick, start)));
            }
            catch (Exception ex) { Toast(AppServices.Message(ex)); }
            finally { _opening = false; }
        }

        TextLabel _toast;

        void Toast(string text)
        {
            if (_toast == null)
            {
                _toast = new TextLabel { TextColor = Color.White, PointSize = 26, Position = new Position(160, 980), Size = new Size(1600, 50), HorizontalAlignment = HorizontalAlignment.Center };
                Root.Add(_toast);
            }
            _toast.Text = text ?? "";
        }

        public override bool OnKey(KeyAction action)
        {
            if (_toast != null && _toast.Text.Length > 0) _toast.Text = "";
            if (_inBb) return BbKey(action);
            if (action == KeyAction.Select && !_nav.InTopBar) { PlayFocused(); return true; }
            Direction d;
            if (!KeyMap.TryDirection(action, out d)) return false;
            CompleteAll();
            _moved = true;
            bool wasBar = _nav.InTopBar;
            if (!wasBar && d == Direction.Up && _nav.Row == 0 && BbReady) { _bbBtn = 0; BbEnter(); return true; } // first row -> billboard
            if (!_nav.Move(d)) return false;
            if (wasBar && d == Direction.Down && BbReady) { BbEnter(); UpdateBar(); return true; } // bar -> billboard
            if (wasBar || _nav.InTopBar) UpdateBar();
            else if (d == Direction.Left || d == Direction.Right) MoveColumn(d == Direction.Right);
            else MoveRow(d == Direction.Down);
            return true;
        }
    }
}
