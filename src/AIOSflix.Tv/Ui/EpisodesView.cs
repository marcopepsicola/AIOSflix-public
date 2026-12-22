using System;
using System.Collections.Generic;
using AIOSflix.Core.Data;
using AIOSflix.Core.Focus;
using AIOSflix.Core.Playback;
using AIOSflix.Core.Title;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;

namespace AIOSflix.Tv.Ui
{
    /// <summary>
    /// Episodes &amp; More (S-DETAIL-EPISODES), a layer DetailScreen swaps in over the title page: small logo, meta line and one row per season on the
    /// left; the episodes of all seasons as one list on the right (a season change jumps to that season's first episode, moving down the list
    /// moves the season highlight on). The list scrolls by rebinding a fixed pool of row views (Theme.EpsRows), no view is made while scrolling.
    /// Left / Right switch between the season column and the list. Select on an episode plays it from its local resume point. Opens in steps
    /// (X-DETAIL-TO-EPISODES forward, no slide), closes with a fade (Back).
    /// </summary>
    internal sealed class EpisodesView
    {
        sealed class Row
        {
            public View Root, RingOuter, RingInner, BarTrack, Bar;
            public ImageView Thumb;
            public TextLabel Label, Title, Syn, Run;
            public int Bound = -1; // the episode index this row shows
        }

        readonly AppServices _svc;
        readonly OpenedProfile _op;
        MetaPreview _m; // SetTitle replaces it
        readonly PlayLauncher _play;
        readonly Action<string> _toast;

        public View Layer { get; } = new View();
        readonly View _leftGrp = new View(), _panelGrp = new View(), _listGrp = new View();
        readonly ImageView _logo = new ImageView();
        readonly TextLabel _name, _meta;
        readonly Row[] _rows = new Row[Theme.EpsRows];
        readonly List<View> _seasonViews = new List<View>();
        readonly List<View> _seasonFills = new List<View>();
        readonly List<View> _seasonRings = new List<View>();
        readonly List<Tween> _tweens = new List<Tween>();

        TitleInfo _info;
        readonly List<Video> _eps = new List<Video>();
        readonly List<int> _seasonStart = new List<int>(); // first episode index of each season
        readonly List<int> _seasonOf = new List<int>();    // season index of each episode
        VerticalList _epFocus = new VerticalList(0), _seasonFocus = new VerticalList(0);
        bool _inList = true;
        int _top;          // first episode shown in the list
        int _seasonTop;    // first season row shown in the column

        /// <summary>True from Open until Back starts the fade (DetailScreen.SpecId and OnBack read it).</summary>
        public bool Showing { get; private set; }

        public EpisodesView(AppServices svc, OpenedProfile op, MetaPreview m, PlayLauncher play, Action<string> toast)
        {
            _svc = svc; _op = op; _m = m; _play = play; _toast = toast;
            Layer.Size = new Size(1920, 1080);
            Layer.BackgroundColor = UiKit.Rgb(Theme.EpsBg);
            _leftGrp.Size = new Size(1920, 1080); _panelGrp.Size = new Size(1920, 1080); _listGrp.Size = new Size(1920, 1080);

            var t = Theme.EpsTitleArt;
            _logo.Position = new Position(t[0], t[1]);
            _logo.Size = new Size(t[2], t[3]);
            _name = UiKit.PxLabel(m.Name ?? "", Theme.EpsTitleSize, Theme.TextPrimary, t[0], t[1], 546, t[3], UiKit.Weight.Bold);
            _name.VerticalAlignment = VerticalAlignment.Bottom;
            _name.Ellipsis = true;
            var mt = Theme.EpsMeta;
            _meta = UiKit.PxLabel("", Theme.EpsMetaSize, Theme.EpsMetaText, mt[0], mt[1] - Theme.LabelCapInset, 546, mt[3] + 12, UiKit.Weight.Medium);
            _leftGrp.Add(_logo);
            _leftGrp.Add(_name);
            _leftGrp.Add(_meta);

            for (int i = 0; i < _rows.Length; i++) { _rows[i] = MakeRow(i); _listGrp.Add(_rows[i].Root); }
            Layer.Add(_leftGrp);
            Layer.Add(_panelGrp);
            Layer.Add(_listGrp);
            Layer.Hide();
        }

        Row MakeRow(int slot)
        {
            var th = Theme.EpsThumb1;
            int w = th[2], h = th[3], x = th[0], ring = Theme.EpsRingThick;
            var r = new Row();
            r.Root = new View { Position = new Position(0, th[1] + slot * Theme.EpsPitch), Size = new Size(1920, h) };
            // focus ring: white disc with a dark disc inside (a plain white box would shine through a thumb that has no image yet)
            r.RingOuter = new View { BackgroundColor = Color.White, Position = new Position(x - ring, -ring), Size = new Size(w + 2 * ring, h + 2 * ring), CornerRadius = Theme.EpsRingRadius };
            r.RingInner = new View { BackgroundColor = UiKit.Rgb(Theme.EpsBg), Position = new Position(x, 0), Size = new Size(w, h), CornerRadius = Theme.EpsThumbRadius };
            r.Thumb = new ImageView { Position = new Position(x, 0), Size = new Size(w, h), CornerRadius = Theme.EpsThumbRadius };
            r.BarTrack = new View { BackgroundColor = UiKit.Rgb(Theme.ProgressTrack), Position = new Position(x + Theme.EpsBarInset, h - Theme.ProgressBarH), Size = new Size(w - 2 * Theme.EpsBarInset, Theme.ProgressBarH) };
            r.Bar = new View { BackgroundColor = UiKit.Rgb(Theme.Accent), Position = new Position(x + Theme.EpsBarInset, h - Theme.ProgressBarH), Size = new Size(0, Theme.ProgressBarH) };
            int top = th[1], inset = Theme.LabelCapInset;
            var lb = Theme.EpsLabel1; var ti = Theme.EpsTitle1; var sy = Theme.EpsSyn1; var ru = Theme.EpsRun1;
            r.Label = UiKit.PxLabel("", Theme.EpsLabelSize, Theme.EpsLabelText, lb[0], lb[1] - top - inset, w - 48, lb[3] + 14, UiKit.Weight.Medium);
            r.Title = UiKit.PxLabel("", Theme.EpsTitleSize, Theme.EpsTitleText, sy[0], ti[1] - top - inset, 1855 - sy[0], ti[3] + 14, UiKit.Weight.Bold);
            r.Title.Ellipsis = true;
            r.Syn = UiKit.PxLabel("", Theme.EpsSynSize, Theme.EpsSynText, sy[0], sy[1] - top - inset, 1855 - sy[0], 3 * Theme.EpsSynLine);
            r.Syn.MultiLine = true;
            r.Syn.LineWrapMode = LineWrapMode.Word;
            r.Syn.Ellipsis = true;
            r.Run = UiKit.PxLabel("", Theme.EpsRunSize, Theme.EpsRunText, ru[0], ru[1] - top - inset, 300, ru[3] + 12);
            r.Root.Add(r.RingOuter); r.Root.Add(r.RingInner); r.Root.Add(r.Thumb); r.Root.Add(r.BarTrack); r.Root.Add(r.Bar);
            r.Root.Add(r.Label); r.Root.Add(r.Title); r.Root.Add(r.Syn); r.Root.Add(r.Run);
            return r;
        }

        /// <summary>Shows the layer for a title: its seasons from info, the focus on the first episode of the first season; the parts appear in the X-DETAIL-TO-EPISODES steps.</summary>
        public void Open(TitleInfo info)
        {
            Complete();
            _info = info;
            _eps.Clear(); _seasonStart.Clear(); _seasonOf.Clear();
            for (int s = 0; s < info.Seasons.Count; s++)
            {
                _seasonStart.Add(_eps.Count);
                foreach (var v in info.Seasons[s].Episodes) { _eps.Add(v); _seasonOf.Add(s); }
            }
            _epFocus = new VerticalList(_eps.Count);
            _seasonFocus = new VerticalList(info.Seasons.Count);
            _inList = true; _top = 0; _seasonTop = 0;
            foreach (var r in _rows) r.Bound = -1;

            _meta.Text = info.MetaLine ?? "";
            var t = Theme.EpsTitleArt;
            if (string.IsNullOrEmpty(_m.Logo))
            {
                UiKit.ShowImage(_logo, _svc.Images, null, t[2], t[3], FittingModeType.ShrinkToFit, ImagePriority.High, Theme.Opaque);
                _logo.Hide(); _name.Show();
            }
            else
            {
                _logo.Show(); _name.Hide();
                UiKit.ShowImage(_logo, _svc.Images, _svc.ImagePath(_m.Logo), t[2], t[3], FittingModeType.ShrinkToFit, ImagePriority.High, Theme.Opaque,
                    () => { _name.Show(); _logo.Hide(); });
            }
            BuildSeasons(info);
            Redraw();

            Showing = true;
            Layer.Opacity = Theme.Opaque;
            Layer.Show();
            Step(_leftGrp, Theme.DetailToEpisodesLogoAppearDelayMs);
            Step(_panelGrp, Theme.DetailToEpisodesPanelAppearDelayMs);
            Step(_listGrp, Theme.DetailToEpisodesListRowsAppearDelayMs);
        }

        /// <summary>DetailScreen shows another title: the name here follows (Open sets the rest).</summary>
        public void SetTitle(MetaPreview m) { _m = m; _name.Text = m.Name ?? ""; }

        void Step(View v, int delayMs)
        {
            v.Opacity = 0;
            _tweens.Add(new Tween(a => Tween.To(a, v, "Opacity", Theme.Opaque, delayMs, Theme.DetailToEpisodesStepMs, Theme.DetailToEpisodesStepCurve),
                () => v.Opacity = Theme.Opaque));
        }

        /// <summary>Back: the content fades to black (X-DETAIL-TO-EPISODES BackDetailFadeOut), then done runs (the title page comes back).</summary>
        public void Close(Action done)
        {
            Complete();
            Showing = false;
            var l = Layer;
            _tweens.Add(new Tween(a => Tween.To(a, l, "Opacity", 0f, Theme.DetailToEpisodesBackFadeDelayMs, Theme.DetailToEpisodesBackFadeMs, Theme.DetailToEpisodesBackFadeCurve),
                () => { l.Hide(); l.Opacity = Theme.Opaque; done(); }));
        }

        /// <summary>Running steps and the fade end at once (a key never waits for them, C0003).</summary>
        public void Complete()
        {
            var list = _tweens.ToArray();
            _tweens.Clear();
            foreach (var t in list) t.Complete();
        }

        /// <summary>Back from the player: the watch state changed, so the progress bars are read again.</summary>
        public void Refresh()
        {
            if (!Showing) return;
            foreach (var r in _rows) r.Bound = -1;
            Redraw();
        }

        void BuildSeasons(TitleInfo info)
        {
            foreach (var v in _seasonViews) { _panelGrp.Remove(v); v.Dispose(); }
            _seasonViews.Clear(); _seasonFills.Clear(); _seasonRings.Clear();
            var sr = Theme.EpsSeasonRow; var sl = Theme.EpsSeasonLabel; var sc = Theme.EpsSeasonCount;
            for (int i = 0; i < info.Seasons.Count; i++)
            {
                var s = info.Seasons[i];
                var row = new View { Size = new Size(1920, sr[3] + 2 * Theme.EpsPanelRing) };
                var ring = new View { BackgroundColor = Color.White, Position = new Position(sr[0] - Theme.EpsPanelRing, 0), Size = new Size(sr[2] + 2 * Theme.EpsPanelRing, sr[3] + 2 * Theme.EpsPanelRing), CornerRadius = Theme.EpsSeasonRadius + Theme.EpsPanelRing };
                var fill = new View { BackgroundColor = UiKit.Rgb(Theme.EpsSeasonFill), Position = new Position(sr[0], Theme.EpsPanelRing), Size = new Size(sr[2], sr[3]), CornerRadius = Theme.EpsSeasonRadius };
                int ly = Theme.EpsPanelRing + sl[1] - sr[1] - Theme.LabelCapInset;
                var label = UiKit.PxLabel(s.Label, Theme.EpsSeasonLabelSize, Theme.EpsSeasonText, sl[0], ly, 350, sl[3] + 16, UiKit.Weight.Medium);
                label.Ellipsis = true;
                int n = s.Episodes.Count;
                var count = UiKit.PxLabel(n == 1 ? "1 episode" : n + " episodes", Theme.EpsSeasonCountSize, Theme.EpsSeasonCountText, sc[0] - 80, ly, sc[2] + 80, sc[3] + 16);
                count.HorizontalAlignment = HorizontalAlignment.End;
                row.Add(ring); row.Add(fill); row.Add(label); row.Add(count);
                _panelGrp.Add(row);
                _seasonViews.Add(row); _seasonFills.Add(fill); _seasonRings.Add(ring);
            }
        }

        public bool OnKey(KeyAction action)
        {
            Complete();
            if (action == KeyAction.Select)
            {
                if (_inList) PlayPressed();
                else { _inList = true; Redraw(); }
                return true;
            }
            Direction d;
            if (!KeyMap.TryDirection(action, out d)) return false;
            if (_eps.Count == 0) return true;
            if (_inList)
            {
                if (d == Direction.Left) _inList = false;
                else if (!_epFocus.Move(d)) return true;
            }
            else
            {
                if (d == Direction.Right) _inList = true;
                else if (!_seasonFocus.Move(d)) return true;
                else
                {
                    // a season change jumps the list to that season's first episode, shown at the top
                    int first = _seasonStart[_seasonFocus.Index];
                    _epFocus.Set(first);
                    _top = Math.Min(first, Math.Max(0, _eps.Count - Theme.EpsFocusSlots));
                }
            }
            Redraw();
            return true;
        }

        async void PlayPressed()
        {
            if (_eps.Count == 0) return;
            var ep = _eps[_epFocus.Index];
            long start = 0;
            _svc.WatchFor(_op);
            var e = _svc.Local?.Find(_m.Id, ep.Id);
            if (e != null) start = ResumeRules.ResumePositionMs(e.PositionMs, e.DurationMs);
            await _play.PlayAsync(_m, _info.Meta, ep, start, _toast);
        }

        /// <summary>Focus state onto the views: the season highlight follows the focused episode, the list scrolls to keep it in the first slots, rows are rebound only when their episode changed.</summary>
        void Redraw()
        {
            int focus = _eps.Count == 0 ? 0 : _epFocus.Index;
            if (_inList && _eps.Count > 0)
            {
                _seasonFocus.Set(_seasonOf[focus]);
                if (focus < _top) _top = focus;
                else if (focus > _top + Theme.EpsFocusSlots - 1) _top = focus - (Theme.EpsFocusSlots - 1);
            }
            int sel = _seasonFocus.Index;
            int maxSeasons = (1080 - Theme.EpsSeasonRow[1]) / Theme.EpsSeasonPitch;
            if (sel < _seasonTop) _seasonTop = sel;
            else if (sel > _seasonTop + maxSeasons - 1) _seasonTop = sel - (maxSeasons - 1);
            for (int i = 0; i < _seasonViews.Count; i++)
            {
                int slot = i - _seasonTop;
                if (slot < 0 || slot >= maxSeasons) { _seasonViews[i].Hide(); continue; }
                _seasonViews[i].Show();
                _seasonViews[i].Position = new Position(0, Theme.EpsSeasonRow[1] - Theme.EpsPanelRing + slot * Theme.EpsSeasonPitch);
                if (i == sel) _seasonFills[i].Show(); else _seasonFills[i].Hide();
                if (i == sel && !_inList) _seasonRings[i].Show(); else _seasonRings[i].Hide();
            }
            for (int s = 0; s < _rows.Length; s++)
            {
                var r = _rows[s];
                int idx = _top + s;
                if (idx >= _eps.Count) { r.Root.Hide(); r.Bound = -1; continue; }
                r.Root.Show();
                if (r.Bound != idx) Bind(r, idx);
                if (_inList && idx == focus) { r.RingOuter.Show(); r.RingInner.Show(); }
                else { r.RingOuter.Hide(); r.RingInner.Hide(); }
            }
        }

        /// <summary>Puts episode idx on a row view: thumbnail (else the show's background, else its poster), "Episode n", title, synopsis, runtime, local progress.</summary>
        void Bind(Row r, int idx)
        {
            r.Bound = idx;
            var v = _eps[idx];
            string url = !string.IsNullOrEmpty(v.Thumbnail) ? v.Thumbnail : !string.IsNullOrEmpty(_m.Background) ? _m.Background : _m.Poster;
            var th = Theme.EpsThumb1;
            UiKit.ShowImage(r.Thumb, _svc.Images, _svc.ImagePath(url), th[2], th[3], FittingModeType.ScaleToFill, ImagePriority.High, Theme.Opaque);
            int n = v.Episode ?? idx + 1;
            r.Label.Text = "Episode " + n;
            r.Title.Text = string.IsNullOrEmpty(v.Title) ? "Episode " + n : v.Title;
            r.Syn.Text = v.Overview ?? "";
            if (v.RuntimeMin.HasValue && v.RuntimeMin.Value > 0) { r.Run.Text = "(" + v.RuntimeMin.Value + "m)"; r.Run.Show(); }
            else r.Run.Hide();
            var e = _svc.Local?.Find(_m.Id, v.Id);
            if (e != null && e.DurationMs > 0 && e.PositionMs > 0)
            {
                float p = Math.Min(1f, (float)e.PositionMs / e.DurationMs);
                r.Bar.Size = new Size((int)((th[2] - 2 * Theme.EpsBarInset) * p), Theme.ProgressBarH);
                r.BarTrack.Show(); r.Bar.Show();
            }
            else { r.BarTrack.Hide(); r.Bar.Hide(); }
        }
    }
}
