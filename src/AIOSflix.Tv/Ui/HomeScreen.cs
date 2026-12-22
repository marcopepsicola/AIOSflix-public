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
        // Capture name = spec id of what has focus; the Shows / Movies pages are one spec id for any focus.
        public override string SpecId => _p.Kind == PageKind.Shows ? "S-SHOWS-PAGE" : _p.Kind == PageKind.Movies ? "S-MOVIES-PAGE"
            : _p.Nav.InTopBar ? "S-TOPBAR" : _p.InBb ? "S-HOME-BILLBOARD"
            : _p.N > 0 && ReferenceEquals(_p.Cats[_p.Nav.Row], _p.Top10) ? "S-HOME-TOP10" : "S-HOME-ROW";

        /// <summary>Everything one page (Home, Shows, Movies) owns; the screen shows one of them (_p). Async loads capture their Page.</summary>
        sealed class Page
        {
            public PageKind Kind;
            public int Tab; // 0 Home, 1 Shows, 2 Movies
            public PagePlan Plan;
            public IReadOnlyList<CatalogDef> Cats;
            public CatalogDef Top10; // the catalog the page plan makes the Top 10 (numeral) row, or null
            public int N;
            public IReadOnlyList<MetaPreview>[] Metas;
            public IReadOnlyList<ResumeItem>[] Items; // per row: the watch-state items of a Continue Watching / Next Up row, else null
            public IReadOnlyList<float>[] Prog;
            public string[] Err;
            public RowLoader Loader;
            public int[] Col;
            public RowsOfRows Nav;
            public int BbRow; // the row whose first title the billboard shows
            public bool InBb, BbShown, Moved; // billboard has focus / is on screen (row 0 then peeks below it) / a key was pressed
            public int BbBtn; // 0 Play, 1 More Info
            public bool IsB; // Shows / Movies billboard is in its B layout
            public readonly HashSet<string> Enriched = new HashSet<string>(); // "row:index" already asked for
            public bool Revealed;
        }

        readonly AppServices _svc;
        readonly OpenedProfile _op;
        readonly IReadOnlyList<CatalogDef> _catalogs;
        readonly TopBar _topBar; // one bar for the three pages
        readonly Page[] _pages = new Page[3];
        Page _p; // the page on screen
        readonly RowView[] _v = new RowView[Theme.RowViews]; // above, current, below-peek
        readonly List<Tween> _tweens = new List<Tween>();
        readonly string[] _tabs = new string[Theme.TopTabNames.Length];
        readonly TextLabel[] _tabLabels = new TextLabel[Theme.TopTabNames.Length];
        readonly View _pill;
        readonly ImageView _search;
        readonly Billboard _bb;
        readonly PageSkeleton _skel;
        readonly TextLabel _noCat;
        bool _skelOn;
        Tizen.NUI.Timer _cutTimer, _abTimer; // tab switch cut / Shows-Movies billboard A to B (timers, not Tweens: CompleteAll on a key would fire them early)
        Page _cutTarget;
        readonly bool _fourth;
        IReadOnlyList<ResumeItem> _resume, _nextUp; // replaced by OnResume when the watch state changed
        readonly SynchronizationContext _ui = SynchronizationContext.Current;
        bool _fell;

        public HomeScreen(AppServices svc, OpenedProfile op, string profileName, int avatarIndex, IReadOnlyList<CatalogDef> catalogs,
            IReadOnlyList<ResumeItem> resume = null, IReadOnlyList<ResumeItem> nextUp = null)
        {
            _svc = svc;
            _op = op;
            _catalogs = catalogs;
            _resume = resume ?? new ResumeItem[0];
            _nextUp = nextUp ?? new ResumeItem[0];
            string fourth = HomeText.FourthTabLabel(catalogs);
            _fourth = fourth != null;
            _topBar = new TopBar(Theme.TopTabNames.Length);
            _topBar.HideableVisible = _fourth;
            _pages[0] = BuildPage(PageKind.Home, 0);
            _p = _pages[0];
            for (int i = 0; i < _tabs.Length; i++) _tabs[i] = Theme.TopTabNames[i];
            _tabs[3] = fourth ?? "";

            Root = new View { BackgroundColor = UiKit.Rgb(Theme.Background), Size = new Size(1920, 1080) };
            for (int i = 0; i < _v.Length; i++) { _v[i] = new RowView(svc); Root.Add(_v[i].Root); }
            _noCat = UiKit.PxLabel("No catalogs", Theme.SynopsisSize, Theme.TextSecondary, Theme.RowTitleX, Theme.RowTitleY, Theme.RowTitleW, Theme.FocusedCard[1] - Theme.RowTitleY);
            Root.Add(_noCat);
            if (_p.N > 0) _noCat.Hide();
            _bb = new Billboard(svc);
            Root.Add(_bb.Root);
            _bb.Root.Hide();
            _skel = new PageSkeleton();
            Root.Add(_skel.Root);
            BindAbove(_v[0], -1);
            Bind(_v[1], 0, true, 0);
            Bind(_v[2], 1, false, Theme.RowPitch);

            // top bar, drawn last (no background) so rows slide under it
            var av = Theme.TopAvatar;
            var avatar = new ImageView { Position = new Position(av[0], av[1]), Size = new Size(av[2], av[3]), CornerRadius = Theme.TopAvatarRadius };
            UiKit.ShowImage(avatar, svc.Images, svc.Avatar(avatarIndex), av[2], av[3], FittingModeType.ScaleToFill, ImagePriority.Normal, Theme.Opaque);
            var cr = Theme.TopCaret;
            _search = new ImageView { ResourceUrl = svc.ImagePath("res/ui/search.png") };
            _pill = new View();
            _barView = new View { Size = new Size(1920, 1080) };
            Root.Add(_barView);
            _barView.Add(avatar);
            _barView.Add(new ImageView { ResourceUrl = svc.ImagePath("res/ui/caret.png"), Position = new Position(cr[0], cr[1]), Size = new Size(cr[2], cr[3]) });
            _barView.Add(_search);
            _barView.Add(_pill);
            for (int i = 0; i < _tabLabels.Length; i++)
            {
                _tabLabels[i] = UiKit.PxLabel(_tabs[i], Theme.TopTabSizeRest, Theme.TopTabTextRest, 0, 0, 0, 0, UiKit.Weight.Medium);
                _tabLabels[i].VerticalAlignment = VerticalAlignment.Center;
                if (i == 3 && !_fourth) _tabLabels[i].Hide();
                _barView.Add(_tabLabels[i]);
            }
            var mk = Theme.TopMark;
            _barView.Add(new ImageView { ResourceUrl = svc.ImagePath("res/ui/mark.png"), Position = new Position(mk[0], mk[1]), Size = new Size(mk[2], mk[3]) });
            UpdateBar();

            LoadAhead(_p);
            svc.WatchFellBack += () => { _fell = true; if (_ui != null) _ui.Post(_ => Announce(), null); else Announce(); };
            for (int i = 0; i < _p.N; i++) if (_p.Items[i] != null) Enrich(_p, i);
            BbRefresh(_p);
            StartFirstRowWatch();
        }

        /// <summary>One page: its plan from the catalogs, its own rows, loader and focus model (all pages share the one top bar).</summary>
        Page BuildPage(PageKind kind, int tab)
        {
            bool home = kind == PageKind.Home;
            var plan = PageMap.Build(kind, _catalogs, home && _resume.Count > 0, home && _nextUp.Count > 0, null);
            var all = new List<CatalogDef>();
            var lists = new List<IReadOnlyList<ResumeItem>>(); // parallel to all: the watch-state items of a row, null for catalogs
            foreach (var r in plan.Rows)
            {
                if (r.Role == RowRole.ContinueWatching) { all.Add(new CatalogDef("movie", "resume", r.Title, null)); lists.Add(_resume); }
                else if (r.Role == RowRole.NextUp) { all.Add(new CatalogDef("series", "nextup", r.Title, null)); lists.Add(_nextUp); }
                else { all.Add(r.Catalog); lists.Add(null); }
            }
            var p = new Page { Kind = kind, Tab = tab, Plan = plan, Cats = all, Top10 = plan.Rows.FirstOrDefault(r => r.Role == RowRole.Top10)?.Catalog };
            p.N = Math.Min(all.Count, Theme.MaxRows);
            p.Loader = new RowLoader(p.N);
            p.Metas = new IReadOnlyList<MetaPreview>[p.N];
            p.Items = new IReadOnlyList<ResumeItem>[p.N];
            p.Prog = new IReadOnlyList<float>[p.N];
            for (int i = 0; i < p.N; i++)
            {
                var src = lists[i];
                if (src == null) continue;
                p.Items[i] = src;
                p.Loader.MarkStatic(i, src.Count);
                p.Metas[i] = src.Select(x => new MetaPreview(x.MetaId, x.Type, x.Name, x.Image, null, x.Image, null, null, null, null, null, null)).ToList();
                p.Prog[i] = src.Select(x => x.DurationMs > 0 ? Math.Min(1f, Math.Max(0f, x.PositionMs / (float)x.DurationMs)) : -1f).ToList();
            }
            p.Err = new string[p.N];
            p.Col = new int[p.N];
            var lens0 = new int[p.N];
            for (int i = 0; i < p.N; i++) lens0[i] = p.Metas[i] == null ? 0 : p.Metas[i].Count;
            p.Nav = new RowsOfRows(lens0, _topBar);
            int bb = -1;
            if (plan.BillboardSource != null)
                for (int i = 0; i < plan.Rows.Count; i++) if (ReferenceEquals(plan.Rows[i].Catalog, plan.BillboardSource)) { bb = i; break; }
            p.BbRow = bb >= 0 && bb < p.N ? bb : 0;
            return p;
        }

        /// <summary>The page of a tab (0 Home, 1 Shows, 2 Movies); Shows and Movies are built on first use.</summary>
        Page PageFor(int tab)
        {
            return _pages[tab] ?? (_pages[tab] = BuildPage(tab == 1 ? PageKind.Shows : PageKind.Movies, tab));
        }

        const int EnrichAhead = 3; // metas fetched beyond the posters on screen
        TextLabel _offlineLabel;

        /// <summary>Posters (and text) of a watch-state row come from the metas, only for the visible items plus a look-ahead; a failed meta keeps the entry as it is.</summary>
        async void Enrich(Page p, int row)
        {
            var src = p.Items[row];
            int from = Math.Min(p.Col[row], src.Count), to = Math.Min(src.Count, from + Theme.PosterViews + EnrichAhead);
            var todo = new List<int>();
            for (int i = from; i < to; i++) if (p.Enriched.Add(row + ":" + i)) todo.Add(i);
            if (todo.Count == 0) return;
            try
            {
                var got = await Task.WhenAll(todo.Select(async i =>
                {
                    try { return (await _svc.Data.GetMetaAsync(_op, src[i].Type, src[i].MetaId, CancellationToken.None)).Preview; }
                    catch (Exception) { return null; }
                }));
                if (row >= p.N || !ReferenceEquals(p.Items[row], src)) return; // the watch row was replaced while the metas came in
                var metas = p.Metas[row].ToList();
                for (int k = 0; k < got.Length; k++)
                    if (got[k] != null) metas[todo[k]] = got[k] with { Name = src[todo[k]].Name ?? got[k].Name };
                p.Metas[row] = metas;
                Refresh(p, row);
            }
            catch (Exception) { }
        }

        /// <summary>One line while the cached rows are what is on screen because the server could not be reached.</summary>
        void UpdateOffline()
        {
            var cached = _svc.Data as CachedDataSource;
            bool off = cached != null && cached.IsOffline;
            if (_offlineLabel == null)
            {
                if (!off) return;
                _offlineLabel = UiKit.PxLabel("", Theme.SynopsisSize, Theme.TextSecondary, Theme.RowTitleX, 1030, 900, 40);
                Root.Add(_offlineLabel);
            }
            _offlineLabel.Text = off ? "offline: showing saved rows" : "";
        }

        void Announce()
        {
            if (!_fell) return;
            _fell = false;
            Toast("Progress saved on this TV only");
        }

        bool _entered;
        readonly View _barView; // the whole top bar: avatar, caret, search, pill, tabs, mark

        public override void Show()
        {
            base.Show();
            if (!_entered)
            {
                // X-PICKER-TO-HOME: the picker fades out above (ScreenStack.Push cross-fade); here the top bar, the billboard image and its art fade in on their own timings
                _entered = true;
                _barView.Opacity = 0;
                _tweens.Add(new Tween(a => Tween.To(a, _barView, "Opacity", Theme.Opaque, Theme.PickerToHomeTopBarFadeDelayMs, Theme.PickerToHomeTopBarFadeMs, Theme.PickerToHomeTopBarFadeCurve),
                    () => _barView.Opacity = Theme.Opaque));
                _bb.EnterFade(_tweens);
            }
            Announce();
        }

        // ---- T9: watch rows refreshed on return, cold start signal ----

        const int WatchRowLimit = 12; // as ProfileScreen reads them
        bool _refreshing;
        Tizen.NUI.Timer _startTimer;

        /// <summary>Back from another screen (the player): Continue Watching and Next Up are read again the way the picker reads them; a failed read leaves the rows as they are.</summary>
        public override async void OnResume()
        {
            if (_refreshing) return;
            _refreshing = true;
            try
            {
                var watch = _svc.WatchFor(_op);
                var resume = await watch.ResumeAsync(_op, WatchRowLimit, CancellationToken.None);
                var nextUp = await watch.NextUpAsync(_op, WatchRowLimit, CancellationToken.None);
                if (resume.SequenceEqual(_resume) && nextUp.SequenceEqual(_nextUp)) return;
                ApplyWatch(_pages[0], resume, nextUp);
            }
            catch (Exception) { }
            finally { _refreshing = false; }
        }

        static bool SameRow(CatalogDef a, CatalogDef b)
        {
            return ReferenceEquals(a, b) || (a.Extra == null && b.Extra == null && a.Id == b.Id && a.Type == b.Type && (a.Id == "resume" || a.Id == "nextup"));
        }

        /// <summary>
        /// The Home page gets the new watch rows in place (same Page object, so loads in flight still land): catalog rows keep their data, column and loader state,
        /// a watch row that appears or empties is added or dropped. Focus stays on the same row (catalog / role), not the same index; a focused row that emptied
        /// gives it to the row that took its place; with the billboard focused, the row under it stays row 0.
        /// </summary>
        void ApplyWatch(Page p, IReadOnlyList<ResumeItem> resume, IReadOnlyList<ResumeItem> nextUp)
        {
            _resume = resume;
            _nextUp = nextUp;
            var np = BuildPage(PageKind.Home, 0);
            int n = np.N;
            var src = new int[n]; // old index of each new row, -1 = a row that did not exist
            for (int j = 0; j < n; j++)
            {
                src[j] = -1;
                for (int i = 0; i < p.N; i++) if (SameRow(np.Cats[j], p.Cats[i])) { src[j] = i; break; }
            }
            int old = p.Nav.Row, focus = 0;
            if (n > 0 && !p.InBb)
            {
                bool found = false;
                for (int j = 0; j < n && !found; j++) if (src[j] == old) { focus = j; found = true; }
                for (int j = 0; j < n && !found; j++) if (src[j] > old) { focus = j; found = true; } // the row that took the emptied row's place
                if (!found) focus = n - 1;
            }
            var lens = new int[n];
            for (int j = 0; j < n; j++)
            {
                int i = src[j];
                if (np.Items[j] == null && i >= 0)
                {
                    np.Metas[j] = p.Metas[i]; np.Prog[j] = p.Prog[i]; np.Err[j] = p.Err[i]; np.Col[j] = p.Col[i];
                    np.Loader.CopyRow(j, p.Loader, i);
                }
                else if (i >= 0) np.Col[j] = Math.Min(p.Col[i], Math.Max(0, np.Metas[j].Count - 1));
                lens[j] = np.Metas[j] == null ? 0 : np.Metas[j].Count;
            }
            p.Nav.Remap(lens, src, focus);
            p.Plan = np.Plan; p.Cats = np.Cats; p.Top10 = np.Top10; p.N = n;
            p.Metas = np.Metas; p.Items = np.Items; p.Prog = np.Prog; p.Err = np.Err; p.Loader = np.Loader; p.Col = np.Col; p.BbRow = np.BbRow;
            p.Enriched.Clear();
            if (p == _p && !_skelOn)
            {
                CompleteAll();
                if (n == 0) _noCat.Show(); else _noCat.Hide();
                int r = p.Nav.Row;
                BindAbove(_v[0], r - 1);
                Bind(_v[1], r, true, 0);
                Bind(_v[2], r + 1, false, Theme.RowPitch);
                if (p.BbShown && BbReady(p)) BbPlace(p);
                else if (p.BbShown) { p.BbShown = false; p.InBb = false; _bb.Root.Hide(); }
            }
            for (int j = 0; j < n; j++) if (p.Items[j] != null) Enrich(p, j);
            LoadAhead(p);
        }

        /// <summary>Cold start (the first HomeScreen of the process): waits until row 0's visible posters have settled, then tells AppServices once; gives up after a minute.</summary>
        void StartFirstRowWatch()
        {
            int ticks = 0;
            _startTimer = new Tizen.NUI.Timer(100);
            _startTimer.Tick += (s, e) =>
            {
                var p0 = _pages[0];
                bool done = p0.N == 0 || p0.Err[0] != null;
                foreach (var v in _v) if (v.Row == 0 && v.PostersSettled()) done = true;
                if (!done && ++ticks < 600) return true;
                if (done) _svc.SignalHomeFirstRowReady();
                return false;
            };
            _startTimer.Start();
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

        /// <summary>Resting bar: grey pill under the shown page's tab. Bar focused: everything scales up and the focused tab gets the white pill, dark text.</summary>
        void UpdateBar()
        {
            bool f = _p.Nav.InTopBar;
            int sel = f ? _topBar.Index : _p.Tab; // resting: the pill sits under the shown page's tab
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
            var fill = UiKit.Rgb(f ? Theme.PillWhite : Theme.PillGrey);
            if (anim)
            {
                // PillFillIn / PillFillOut: grey <-> white in one short step
                int fd = f ? Theme.HomeToTopbarPillFillInDelayMs : Theme.HomeToTopbarPillFillOutDelayMs, fm = f ? Theme.HomeToTopbarPillFillInMs : Theme.HomeToTopbarPillFillOutMs;
                setups.Add(a => Tween.To(a, _pill, fill, fd, fm, Theme.ShortFlipCurve));
                finals.Add(() => _pill.BackgroundColor = fill);
            }
            else _pill.BackgroundColor = fill;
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

        /// <summary>The billboard shows the first title of the page's billboard row (R34), so it exists once that row has data.</summary>
        static bool BbReady(Page p) { return p.N > 0 && p.Metas[p.BbRow] != null && p.Metas[p.BbRow].Count > 0; }

        static MetaPreview BbMeta(Page p) { return p.Metas[p.BbRow][0]; }

        static BbLayout BbLayoutOf(Page p)
        {
            if (p.Kind == PageKind.Shows) return p.IsB ? BbLayout.ShowsB : BbLayout.ShowsA;
            if (p.Kind == PageKind.Movies) return p.IsB ? BbLayout.MoviesB : BbLayout.MoviesA;
            return BbLayout.Home;
        }

        /// <summary>Billboard on screen with the current layout; row 0 drops to its peek layout under it and the row below is hidden.</summary>
        void BbPlace(Page p)
        {
            _bb.Bind(BbMeta(p));
            _bb.Root.Show();
            _v[1].Root.PositionY = Theme.RowPitch;
            _v[1].Layout(false);
            _v[2].Root.Hide();
        }

        /// <summary>Shows the billboard with focus on Play. A Shows / Movies billboard still in A goes to B at once.</summary>
        void BbEnter()
        {
            var p = _p;
            p.InBb = true;
            p.BbShown = true;
            if (p.Kind != PageKind.Home && !p.IsB)
            {
                StopAB();
                p.IsB = true;
                p.BbBtn = 0;
                _bb.SetLayout(BbLayoutOf(p));
            }
            BbPlace(p);
            _bb.SetFocus(p.BbBtn);
        }

        /// <summary>Down from the billboard: back to the rows, row 0 focused again.</summary>
        void BbLeave()
        {
            var p = _p;
            p.InBb = false;
            p.BbShown = false;
            StopAB();
            _bb.SetFocus(-1);
            // X-BILLBOARD-TO-ROWS: the page scrolls up one RowPitch (billboard out, row 0 in), the billboard fades, the first card fades in
            Bind(_v[1], 0, true, Theme.RowPitch);
            var bbRoot = _bb.Root;
            var bbBack = _bb.BackLayer;
            var row0 = _v[1];
            var below = _v[2];
            _tweens.Add(new Tween(a =>
            {
                Tween.To(a, row0.Root, "PositionY", 0, Theme.BillboardToRowsPageScrollDelayMs, Theme.BillboardToRowsPageScrollMs, Theme.BillboardToRowsPageScrollCurve);
                Tween.To(a, bbRoot, "PositionY", -Theme.RowPitch, Theme.BillboardToRowsPageScrollDelayMs, Theme.BillboardToRowsPageScrollMs, Theme.BillboardToRowsPageScrollCurve);
                Tween.To(a, bbRoot, "Opacity", 0, Theme.BillboardToRowsBillboardFadeDelayMs, Theme.BillboardToRowsBillboardFadeMs, Theme.BillboardToRowsBillboardFadeCurve);
                // BillboardImageOff: the image goes dark in one short step; only the art (pills, text) ghosts out with BillboardFade
                Tween.To(a, bbBack, "Opacity", 0, Theme.BillboardToRowsBillboardImageOffDelayMs, Theme.BillboardToRowsBillboardImageOffMs, Theme.ShortFlipCurve);
            }, () =>
            {
                row0.Root.PositionY = 0;
                bbRoot.Hide();
                bbRoot.PositionY = 0;
                bbRoot.Opacity = Theme.Opaque;
                bbBack.Opacity = Theme.Opaque;
                Bind(below, 1, false, Theme.RowPitch);
            }));
            row0.FadeCardIn(_tweens, Theme.BillboardToRowsCardFadeDelayMs, Theme.BillboardToRowsCardFadeMs, Theme.BillboardToRowsCardFadeCurve);
            row0.FadeMetaIn(_tweens, Theme.BillboardToRowsCardMetaFadeDelayMs, Theme.BillboardToRowsCardMetaFadeMs, Theme.BillboardToRowsCardMetaFadeCurve);
            row0.FadeSynopsisIn(_tweens, Theme.BillboardToRowsCardSynopsisFadeDelayMs, Theme.BillboardToRowsCardSynopsisFadeMs, Theme.BillboardToRowsCardSynopsisFadeCurve);
        }

        /// <summary>The billboard row got data (p is the shown page): feed the billboard; on Home, before any key, it takes the focus (first focus stop).</summary>
        void BbRefresh(Page p)
        {
            if (!BbReady(p)) return;
            if (p.BbShown) _bb.Bind(BbMeta(p));
            else if (p.Kind == PageKind.Home && !p.Moved && !p.Nav.InTopBar && p.Nav.Row == 0 && _tweens.Count == 0) { p.BbBtn = 0; BbEnter(); }
        }

        bool BbKey(KeyAction action)
        {
            var p = _p;
            if (action == KeyAction.Select)
            {
                if (p.BbBtn == 0) PlayAt(p, p.BbRow, 0);
                // More Info: no-op until 1.5 (detail page)
                return true;
            }
            Direction d;
            if (!KeyMap.TryDirection(action, out d)) return false;
            CompleteAll();
            p.Moved = true;
            switch (d)
            {
                case Direction.Left:
                case Direction.Right:
                    int b = d == Direction.Left ? 0 : 1;
                    if (b == p.BbBtn) return false;
                    p.BbBtn = b;
                    _bb.SetFocus(b);
                    return true;
                case Direction.Down:
                    BbLeave();
                    return true;
                default:
                    p.InBb = false;
                    _bb.SetFocus(-1);
                    p.Nav.Move(Direction.Up);
                    UpdateBar();
                    return true;
            }
        }

        // ---- tab switch (X-TAB-SWITCH) ----

        /// <summary>No catalogs, or row 0 and the billboard row have data (or an error).</summary>
        static bool Ready(Page p)
        {
            if (p.N == 0) return true;
            return (p.Metas[0] != null || p.Err[0] != null) && (p.Metas[p.BbRow] != null || p.Err[p.BbRow] != null);
        }

        /// <summary>The bar landed on a tab: 0/1/2 of another page (re)start the cut and load that page; its own tab and the 4th/5th never swap.</summary>
        void TabLanded(int tab)
        {
            if (tab > 2 || PageFor(tab) == _p) { StopCut(); return; }
            var t = PageFor(tab);
            StopCut();
            _cutTarget = t;
            var tm = new Tizen.NUI.Timer(Theme.TabSwitchPageSwapAfterPillStartMs);
            tm.Tick += (s, e) =>
            {
                if (_cutTimer != tm) return false;
                _cutTimer = null;
                Cut(t);
                return false;
            };
            _cutTimer = tm;
            tm.Start();
            LoadAhead(t);
        }

        void StopCut()
        {
            if (_cutTimer != null) _cutTimer.Stop();
            _cutTimer = null;
            _cutTarget = null;
        }

        void StopAB()
        {
            if (_abTimer != null) _abTimer.Stop();
            _abTimer = null;
        }

        /// <summary>The page swap: everything of the old page leaves at once, the target shows now if it has data, else the skeleton until a Refresh makes it Ready.</summary>
        void Cut(Page target)
        {
            StopCut();
            StopAB();
            CompleteAll();
            HideSkeleton();
            foreach (var v in _v) v.Root.Hide();
            _bb.Root.Hide();
            _noCat.Hide();
            _p = target;
            target.Nav.EnterTopBar();
            if (Ready(target)) Reveal(); else { _skelOn = true; _skel.Root.Show(); }
        }

        void HideSkeleton()
        {
            _skelOn = false;
            _skel.Root.Hide();
        }

        /// <summary>Shows _p from its saved state (rows, focus, billboard); the billboard and the visible rows pop in (X-TAB-SWITCH).</summary>
        void Reveal()
        {
            var p = _p;
            HideSkeleton();
            if (p.N == 0) _noCat.Show(); else _noCat.Hide();
            if (!p.Revealed && p.Kind != PageKind.Home && BbReady(p)) p.BbShown = true; // first reveal: billboard in A, focus stays in the bar
            p.Revealed = true;
            _bb.SetTint(p.Kind == PageKind.Home ? Theme.BillboardBgTop : Theme.ShowsAmbientTop);
            _bb.SetLayout(BbLayoutOf(p));
            int r = p.Nav.Row;
            BindAbove(_v[0], r - 1);
            Bind(_v[1], r, true, 0);
            Bind(_v[2], r + 1, false, Theme.RowPitch);
            _bb.SetFocus(p.InBb ? p.BbBtn : -1);
            if (p.BbShown) BbPlace(p);
            else _bb.ShowAll();
            if (p.BbShown) _bb.PopIn(_tweens, 0);
            var pop = new List<RowView>();
            if (_v[1].Row >= 0) pop.Add(_v[1]);
            if (_v[2].Row >= 0 && !p.BbShown) pop.Add(_v[2]);
            int rowsAt = Theme.TabSwitchBackdropToImageMs + Theme.TabSwitchImageToRowsMs;
            foreach (var v in pop)
            {
                var rv = v;
                rv.Root.Opacity = 0;
                _tweens.Add(new Tween(a => Tween.To(a, rv.Root, "Opacity", Theme.Opaque, rowsAt, Theme.TabSwitchPopMs, Theme.TabSwitchPillSlideCurve), () => rv.Root.Opacity = Theme.Opaque));
            }
            LoadAhead(p);
            if (p.BbShown && p.Kind != PageKind.Home && !p.IsB) StartAB(p);
        }

        /// <summary>One-shot PageBbAToBDelayMs after a reveal that shows the billboard in A: it slides to B.</summary>
        void StartAB(Page p)
        {
            StopAB();
            var tm = new Tizen.NUI.Timer(Theme.PageBbAToBDelayMs);
            tm.Tick += (s, e) =>
            {
                if (_abTimer != tm) return false;
                _abTimer = null;
                if (p != _p || !p.BbShown || p.IsB) return false;
                p.IsB = true;
                _bb.ToB(_tweens, BbLayoutOf(p));
                return false;
            };
            _abTimer = tm;
            tm.Start();
        }

        // ---- data ----

        string Status(Page p, int row)
        {
            if (p.Metas[row] != null) return p.Metas[row].Count == 0 ? "Nothing in this catalog." : "";
            return p.Err[row] ?? "Loading...";
        }

        /// <summary>On every focus change: first pages of the rows near the focused row, and the next page of the focused row when it nears its end.</summary>
        void LoadAhead(Page p)
        {
            if (p.N == 0) return;
            int row = p.Nav.Row;
            for (int i = Math.Max(0, row - RowLoader.RowsAhead); i <= Math.Min(p.N - 1, row + RowLoader.RowsAhead); i++)
                if (p.Loader.ShouldLoadFirst(i, row)) Fetch(p, i);
            if (p.Loader.ShouldLoadNext(row, p.Nav.Column)) Fetch(p, row);
            if (p.Loader.ShouldLoadFirst(p.BbRow, p.BbRow)) Fetch(p, p.BbRow); // the billboard row, wherever the focus is
            if (p == _p) Prefetch(p);
        }

        const int PrefetchAhead = 4; // own choice: posters fetched beyond the ones bound in the focused row

        /// <summary>
        /// Queues, at the lowest priority, the art the next key presses will need: the focused row's posters past the ones bound, the card image and
        /// title art one column either side, the next row's card, the row after's peek posters. The queue is rebuilt each time (CancelQueued first).
        /// </summary>
        void Prefetch(Page p)
        {
            if (p.N == 0) return;
            _svc.Images.CancelQueued(ImagePriority.Prefetch);
            int r = p.Nav.Row, c = p.Nav.Column;
            var m = p.Metas[r];
            if (m != null)
            {
                for (int i = c + Theme.PosterViews + 1; i <= c + Theme.PosterViews + PrefetchAhead; i++) PrefetchPoster(m, i);
                PrefetchCard(m, c + 1);
                PrefetchCard(m, c - 1);
            }
            if (r + 1 < p.N && p.Metas[r + 1] != null) PrefetchCard(p.Metas[r + 1], p.Col[r + 1]);
            if (r + 2 < p.N && p.Metas[r + 2] != null)
                for (int i = p.Col[r + 2]; i < p.Col[r + 2] + Theme.PosterViews; i++) PrefetchPoster(p.Metas[r + 2], i);
        }

        void PrefetchPoster(IReadOnlyList<MetaPreview> list, int i)
        {
            if (i >= 0 && i < list.Count) PrefetchUrl(list[i].Poster);
        }

        void PrefetchCard(IReadOnlyList<MetaPreview> list, int i)
        {
            if (i < 0 || i >= list.Count) return;
            PrefetchUrl(string.IsNullOrEmpty(list[i].Background) ? list[i].Poster : list[i].Background);
            PrefetchUrl(list[i].Logo);
        }

        void PrefetchUrl(string url)
        {
            if (!string.IsNullOrEmpty(url) && (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
                _svc.Images.Request(url, ImagePriority.Prefetch, null);
        }

        async void Fetch(Page p, int row)
        {
            if (row < 0 || row >= p.N || p.Loader.IsLoading(row)) return;
            var cat = p.Cats[row];
            int skip = p.Loader.Begin(row);
            p.Err[row] = null;
            try
            {
                var got = await _svc.Data.GetMetasAsync(_op, cat, skip, CancellationToken.None);
                row = RowOf(p, cat); // a watch row may have appeared or gone meanwhile: the row moved
                if (row < 0) return;
                bool top = ReferenceEquals(p.Cats[row], p.Top10);
                var have = p.Metas[row];
                IReadOnlyList<MetaPreview> all = top ? got.Take(Theme.Top10Max).ToList()
                    : have == null || skip == 0 ? got : have.Concat(got).ToList();
                p.Metas[row] = all;
                p.Loader.Complete(row, got.Count, all.Count, !top); // Top 10 never pages
            }
            catch (Exception ex)
            {
                row = RowOf(p, cat);
                if (row < 0) return;
                p.Err[row] = AppServices.Message(ex);
                p.Loader.Fail(row);
            }
            Refresh(p, row);
        }

        static int RowOf(Page p, CatalogDef c)
        {
            for (int i = 0; i < p.N; i++) if (ReferenceEquals(p.Cats[i], c)) return i;
            return -1;
        }

        /// <summary>A row's data arrived (or failed): lengths for the focus model; the views are touched only when p is the shown page (a waiting skeleton checks Ready), with a rebind if a view shows that row.</summary>
        void Refresh(Page p, int row)
        {
            if (p != _p) { p.Nav.SetRowLength(row, p.Metas[row] == null ? 0 : p.Metas[row].Count); return; }
            if (_skelOn)
            {
                p.Nav.SetRowLength(row, p.Metas[row] == null ? 0 : p.Metas[row].Count);
                if (Ready(p)) Reveal();
                return;
            }
            CompleteAll();
            p.Nav.SetRowLength(row, p.Metas[row] == null ? 0 : p.Metas[row].Count);
            foreach (var v in _v)
                if (v.Row == row)
                {
                    v.Metas = p.Metas[row];
                    v.Progress = p.Prog[row];
                    v.StatusText = Status(p, row);
                    v.Layout(v.Focused);
                }
            if (row == p.BbRow) BbRefresh(p);
            UpdateOffline();
            Prefetch(p);
        }

        // ---- row views ----

        void Bind(RowView v, int row, bool focused, int y)
        {
            var p = _p;
            v.Root.PositionY = y;
            if (row < 0 || row >= p.N)
            {
                v.Row = -1;
                v.Metas = null;
                v.Progress = null;
                v.Root.Hide();
                return;
            }
            v.Row = row;
            v.Top10 = ReferenceEquals(p.Cats[row], p.Top10);
            v.Title = p.Cats[row].Name;
            v.Metas = p.Metas[row];
            v.Progress = p.Prog[row];
            v.StatusText = Status(p, row);
            v.Col = p.Col[row];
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
            var p = _p;
            var cur = _v[1];
            p.Col[p.Nav.Row] = p.Nav.Column;
            cur.Col = p.Nav.Column;
            if (p.Items[p.Nav.Row] != null) Enrich(p, p.Nav.Row);
            cur.Step(right, _tweens);
            LoadAhead(p);
        }

        void MoveRow(bool down)
        {
            int row = _p.Nav.Row;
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
                below.FadeMetaIn(_tweens, Theme.RowToRowMetaFadeDelayMs, Theme.RowToRowMetaFadeMs, Theme.RowToRowMetaFadeCurve);
                below.FadeSynopsisIn(_tweens, Theme.RowToRowSynopsisFadeDelayMs, Theme.RowToRowSynopsisFadeMs, Theme.RowToRowSynopsisFadeCurve);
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
                above.FadeMetaIn(_tweens, Theme.RowToRowMetaFadeDelayMs, Theme.RowToRowMetaFadeMs, Theme.RowToRowMetaFadeCurve);
                above.FadeSynopsisIn(_tweens, Theme.RowToRowSynopsisFadeDelayMs, Theme.RowToRowSynopsisFadeMs, Theme.RowToRowSynopsisFadeCurve);
            }
            LoadAhead(_p);
        }

        bool _opening;

        /// <summary>Select on a card: a watch-state card resumes its item; a movie plays from its saved position; a series plays its
        /// resume / next-up episode, else the first episode.</summary>
        void PlayFocused() { PlayAt(_p, _p.Nav.Row, _p.Nav.Column); }

        async void PlayAt(Page p, int row, int col)
        {
            if (_opening || p.N == 0) return;
            var list = p.Metas[row];
            if (list == null || col >= list.Count) return;
            var m = list[col];
            if (m.Type != "movie" && m.Type != "series") return;
            var hint = p.Items[row] != null ? p.Items[row][col]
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
                _svc.Images.CancelQueued(ImagePriority.Prefetch); // the player needs the network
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
            if (_skelOn && action == KeyAction.Select) return true; // the skeleton is waiting: Down/Select are ignored
            var p = _p;
            if (p.InBb) return BbKey(action);
            if (action == KeyAction.Select && !p.Nav.InTopBar) { PlayFocused(); return true; }
            Direction d;
            if (!KeyMap.TryDirection(action, out d)) return false;
            if (_skelOn && d != Direction.Left && d != Direction.Right && !(d == Direction.Down && _cutTimer != null)) return true;
            CompleteAll();
            if (p.Nav.InTopBar && d == Direction.Down && _cutTimer != null) { Cut(_cutTarget); p = _p; if (_skelOn) return true; } // Down while the cut is pending: cut now
            p.Moved = true;
            bool wasBar = p.Nav.InTopBar;
            if (!wasBar && d == Direction.Up && p.Nav.Row == 0 && BbReady(p)) { p.BbBtn = 0; BbEnter(); return true; } // first row -> billboard
            if (!p.Nav.Move(d)) return false;
            if (wasBar && d == Direction.Down && BbReady(p)) { BbEnter(); UpdateBar(); return true; } // bar -> billboard
            if (wasBar || p.Nav.InTopBar)
            {
                UpdateBar();
                if (wasBar && (d == Direction.Left || d == Direction.Right)) TabLanded(_topBar.Index);
            }
            else if (d == Direction.Left || d == Direction.Right) MoveColumn(d == Direction.Right);
            else MoveRow(d == Direction.Down);
            return true;
        }
    }
}
