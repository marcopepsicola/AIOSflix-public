using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AIOSflix.Core.Data;
using AIOSflix.Core.Focus;
using AIOSflix.Core.Playback;
using AIOSflix.Core.Title;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;

namespace AIOSflix.Tv.Ui
{
    /// <summary>
    /// Title page (S-DETAIL), opened from Home with More Info or Select on a card: still backdrop with left shade, title art (or the name),
    /// meta line, synopsis, cast, the three rating icons and the buttons Play (always), Episodes &amp; More (series, swaps in EpisodesView),
    /// More Like This (swaps in SimilarView, S-DETAIL-SIMILAR; a poster there replaces this title in the same screen, Back walks the titles seen). Shows the preview at once, then the meta fills in; Play picks the episode / resume point like
    /// the Home cards. Focus: the buttons are a vertical list; Up from Play goes to the rating icons (Left/Right, Select toggles the
    /// rating), Down comes back. Back pops to Home as it was (from the episodes view it returns here, S-DETAIL-EPISODES); on return from the player
    /// the Play label is chosen again. The title page parts sit in one container (_detail) so the episodes layer can replace them.
    /// </summary>
    public sealed class DetailScreen : Screen
    {
        public override string SpecId => _eps != null && _eps.Showing ? "S-DETAIL-EPISODES" : _similar != null && _similar.Showing ? "S-DETAIL-SIMILAR" : "S-DETAIL";

        static readonly string[] IconNames = { "thumb_down", "thumb_up", "thumbs_love" };
        static readonly TitleRating[] IconRatings = { TitleRating.NotForMe, TitleRating.Like, TitleRating.Love };
        const int KindPlay = 0, KindEpisodes = 1, KindMore = 2;

        readonly AppServices _svc;
        readonly OpenedProfile _op;
        MetaPreview _m; // the title shown; replaced by Load (a poster picked in More Like This)
        readonly IReadOnlyList<CatalogDef> _catalogs;
        readonly CatalogDef _source; // the catalog the title was opened from (More Like This falls back to its page), or null
        readonly List<MetaPreview> _history = new List<MetaPreview>(); // titles left by a pick, newest last (Back returns to them)
        readonly PlayLauncher _play;
        IReadOnlyList<ResumeItem> _watch;
        MetaDetail _meta;
        Video _ep;
        long _startMs;
        bool _ready; // the episode / start are chosen (Play uses them)

        readonly View _detail = new View(), _backLayer = new View(), _content = new View();
        readonly EpisodesView _eps;
        readonly SimilarView _similar;
        readonly ImageView _back = new ImageView(), _logo = new ImageView();
        readonly View _tag;
        readonly TextLabel _name, _meta1, _syn, _cast, _playLabelGlyph, _toast;
        readonly int[] _kind;
        readonly View[] _fill;
        readonly TextLabel[] _label;
        readonly View[] _glyphBox;
        readonly List<View>[] _glyph;
        readonly ImageView[] _icons = new ImageView[3];
        readonly View _ringOuter, _ringInner;
        readonly VerticalList _focus;
        bool _inIcons;
        int _icon = 1;
        bool _entered;
        readonly List<Tween> _tweens = new List<Tween>();

        public DetailScreen(AppServices svc, OpenedProfile op, MetaPreview m, PlayLauncher play, IReadOnlyList<ResumeItem> watchItems, IReadOnlyList<CatalogDef> catalogs, CatalogDef source)
        {
            _svc = svc; _op = op; _m = m; _play = play; _catalogs = catalogs; _source = source;
            _watch = watchItems ?? new ResumeItem[0];
            Root = new View { BackgroundColor = UiKit.Rgb(Theme.DetailBgLeft), Size = new Size(1920, 1080) };

            // backdrop layer: still image + left shade strips (fades in as one layer)
            var bd = Theme.DetailBackdrop;
            _backLayer.Size = new Size(bd[2], bd[3]);
            _back.Position = new Position(bd[0], bd[1]);
            _back.Size = new Size(bd[2], bd[3]);
            _backLayer.Add(_back);
            int sw = Theme.DetailShadeW / Theme.DetailShadeStrips;
            for (int i = 0; i < Theme.DetailShadeStrips; i++)
            {
                int c = Theme.DetailBgLeft;
                _backLayer.Add(new View
                {
                    BackgroundColor = new Color(((c >> 16) & 0xFF) / 255f, ((c >> 8) & 0xFF) / 255f, (c & 0xFF) / 255f, (float)(Theme.DetailShadeStrips - i) / Theme.DetailShadeStrips),
                    Position = new Position(i * sw, 0), Size = new Size(sw, bd[3]),
                });
            }
            _detail.Size = new Size(1920, 1080);
            Root.Add(_detail);
            _detail.Add(_backLayer);

            // content layer: tag, title, meta, synopsis, cast, rating icons (they appear together)
            _content.Size = new Size(1920, 1080);
            var tg = Theme.DetailSeriesTag;
            _tag = new View { Position = new Position(tg[0], tg[1]), Size = new Size(tg[2], tg[3]) };
            int mk = Theme.PageTagMarkSize;
            _tag.Add(new ImageView { ResourceUrl = svc.ImagePath("res/ui/mark.png"), Position = new Position(0, (tg[3] - mk) / 2), Size = new Size(mk, mk) });
            var tagText = UiKit.PxLabel("SERIES", Theme.PageTagTextSize, Theme.PageTagText, mk + Theme.PageTagGap, 0, tg[2] - mk - Theme.PageTagGap, tg[3], UiKit.Weight.Medium);
            tagText.VerticalAlignment = VerticalAlignment.Center;
            _tag.Add(tagText);
            if (m.Type != "series") _tag.Hide();
            _content.Add(_tag);
            var t = Theme.DetailTitleArt;
            _logo.Position = new Position(t[0], t[1]);
            _logo.Size = new Size(t[2], t[3]);
            _name = UiKit.PxLabel(m.Name ?? "", Theme.DetailTitleSize, Theme.TextPrimary, t[0], t[1], Theme.DetailSynopsis[2], t[3], false, true);
            _name.VerticalAlignment = VerticalAlignment.Bottom;
            _name.Ellipsis = true;
            _content.Add(_logo);
            _content.Add(_name);
            var mt = Theme.DetailMeta;
            _meta1 = UiKit.PxLabel("", Theme.DetailMetaSize, Theme.DetailMetaText, mt[0], mt[1] - Theme.LabelCapInset, 900, mt[3] + 12, UiKit.Weight.Medium);
            _content.Add(_meta1);
            var sy = Theme.DetailSynopsis;
            _syn = UiKit.PxLabel("", Theme.DetailSynopsisSize, Theme.DetailSynopsisText, sy[0], sy[1] - Theme.LabelCapInset, sy[2] + 6, 3 * Theme.DetailSynopsisLine);
            _syn.MultiLine = true;
            _syn.LineWrapMode = LineWrapMode.Word;
            _syn.Ellipsis = true;
            _content.Add(_syn);
            var ca = Theme.DetailCast;
            _cast = UiKit.PxLabel("", Theme.DetailCastSize, Theme.DetailCastText, ca[0], ca[1] - Theme.LabelCapInset, ca[2], ca[3] + 12);
            _cast.Ellipsis = true;
            _content.Add(_cast);
            var boxes = new[] { Theme.DetailIconDislike, Theme.DetailIconLike, Theme.DetailIconLove };
            int ro = Theme.DetailIconRingD, ri = Theme.DetailIconRingInnerD;
            _ringOuter = new View { BackgroundColor = Color.White, Size = new Size(ro, ro), CornerRadius = ro / 2f };
            _ringInner = new View { BackgroundColor = UiKit.Rgb(Theme.DetailBgLeft), Size = new Size(ri, ri), CornerRadius = ri / 2f };
            _content.Add(_ringOuter);
            _content.Add(_ringInner);
            for (int i = 0; i < 3; i++)
            {
                _icons[i] = new ImageView { Position = new Position(boxes[i][0], boxes[i][1]), Size = new Size(boxes[i][2], boxes[i][3]) };
                _content.Add(_icons[i]);
            }
            _detail.Add(_content);

            // buttons: a vertical list (Play, Episodes & More for a series, More Like This)
            bool series = m.Type == "series";
            _kind = series ? new[] { KindPlay, KindEpisodes, KindMore } : new[] { KindPlay, KindMore };
            int n = _kind.Length;
            _focus = new VerticalList(n);
            _fill = new View[n]; _label = new TextLabel[n]; _glyphBox = new View[n]; _glyph = new List<View>[n];
            int px = Theme.DetailPlayPill[0], py = Theme.DetailPlayPill[1];
            for (int i = 0; i < n; i++)
            {
                int y = py + i * Theme.DetailButtonPitch;
                _fill[i] = new View
                {
                    BackgroundColor = UiKit.Rgb(_kind[i] == KindEpisodes ? Theme.DetailEpisodesFill : Theme.DetailPlayFill),
                    Position = new Position(px, y), Size = new Size(Theme.DetailButtonW, Theme.DetailButtonH), CornerRadius = Theme.DetailButtonRadius,
                };
                _detail.Add(_fill[i]);
                string text = _kind[i] == KindPlay ? "Play" : _kind[i] == KindEpisodes ? "Episodes & More" : "More Like This";
                _label[i] = UiKit.PxLabel(text, Theme.DetailButtonSize, Theme.DetailButtonText, Theme.DetailButtonLabelX, y, px + Theme.DetailButtonW - Theme.DetailButtonLabelX - 20, Theme.DetailButtonH, UiKit.Weight.Medium);
                _label[i].VerticalAlignment = VerticalAlignment.Center;
                _detail.Add(_label[i]);
                if (_kind[i] == KindPlay)
                {
                    _playLabelGlyph = UiKit.PxLabel("\u25B6", Theme.DetailPlayIconSize, Theme.DetailPlayText, Theme.DetailPlayIcon[0], y, 40, Theme.DetailButtonH, UiKit.Weight.Medium);
                    _playLabelGlyph.VerticalAlignment = VerticalAlignment.Center;
                    _detail.Add(_playLabelGlyph);
                }
                else
                {
                    var ib = _kind[i] == KindEpisodes ? Theme.DetailEpisodesIcon : Theme.DetailMoreIcon;
                    _glyph[i] = new List<View>();
                    _glyphBox[i] = new View { Position = new Position(ib[0], y + (Theme.DetailEpisodesIcon[1] - Theme.DetailEpisodesPill[1])), Size = new Size(ib[2], ib[3]) };
                    if (_kind[i] == KindEpisodes) StackGlyph(_glyphBox[i], _glyph[i], ib[2], ib[3]);
                    else GridGlyph(_glyphBox[i], _glyph[i], ib[2], ib[3]);
                    _detail.Add(_glyphBox[i]);
                }
            }
            _eps = new EpisodesView(svc, op, m, play, Toast);
            Root.Add(_eps.Layer);
            _similar = new SimilarView(svc, op, PickSimilar);
            Root.Add(_similar.Layer);
            _toast = new TextLabel { TextColor = Color.White, PointSize = 26, Position = new Position(160, 980), Size = new Size(1600, 50), HorizontalAlignment = HorizontalAlignment.Center };
            Root.Add(_toast);

            ShowTitle();

            _backLayer.Opacity = 0;
            _content.Opacity = 0;
            for (int i = 0; i < n; i++) if (_glyphBox[i] != null) _glyphBox[i].Opacity = 0;
            _fill[0].Opacity = Theme.DetailPlayFadeFrom;
            Redraw();
            LoadAsync();
        }

        /// <summary>Preview data of the current title at once (backdrop, logo or name, meta, Play label); the meta fills in afterwards (LoadAsync).</summary>
        void ShowTitle()
        {
            var bd = Theme.DetailBackdrop;
            var t = Theme.DetailTitleArt;
            if (_m.Type == "series") _tag.Show(); else _tag.Hide();
            _name.Text = _m.Name ?? "";
            UiKit.ShowImage(_back, _svc.Images, _svc.ImagePath(string.IsNullOrEmpty(_m.Background) ? _m.Poster : _m.Background), bd[2], bd[3], FittingModeType.ScaleToFill, ImagePriority.High, Theme.Opaque);
            if (string.IsNullOrEmpty(_m.Logo))
            {
                UiKit.ShowImage(_logo, _svc.Images, null, t[2], t[3], FittingModeType.ShrinkToFit, ImagePriority.High, Theme.Opaque);
                _logo.Hide(); _name.Show();
            }
            else
            {
                UiKit.ShowImage(_logo, _svc.Images, _svc.ImagePath(_m.Logo), t[2], t[3], FittingModeType.ShrinkToFit, ImagePriority.High, Theme.Opaque,
                    () => { _name.Show(); _logo.Hide(); }); // logo failed: the title as text
                _logo.Show(); _name.Hide();
            }
            Apply(TitleBuilder.Build(new MetaDetail(_m, new Video[0]), _m.Type));
            _label[0].Text = TitleText.PlayLabel(_m.Type, null, 0);
        }

        /// <summary>Episodes glyph: two thin lines above an outlined rectangle (small Views, so they take the text colour).</summary>
        static void StackGlyph(View box, List<View> parts, int w, int h)
        {
            int s = Theme.DetailGlyphLineH;
            Part(box, parts, 6, 0, w - 12, s, 0);
            Part(box, parts, 3, 6, w - 6, s, 0);
            int top = 12;
            Part(box, parts, 0, top, w, s, 0);
            Part(box, parts, 0, h - s, w, s, 0);
            Part(box, parts, 0, top, s, h - top, 0);
            Part(box, parts, w - s, top, s, h - top, 0);
        }

        /// <summary>More Like This glyph: 2x2 grid of small rounded squares.</summary>
        static void GridGlyph(View box, List<View> parts, int w, int h)
        {
            int cw = (w - 6) / 2, ch = (h - 5) / 2;
            Part(box, parts, 0, 0, cw, ch, 2);
            Part(box, parts, w - cw, 0, cw, ch, 2);
            Part(box, parts, 0, h - ch, cw, ch, 2);
            Part(box, parts, w - cw, h - ch, cw, ch, 2);
        }

        static void Part(View box, List<View> parts, int x, int y, int w, int h, int radius)
        {
            var v = new View { Position = new Position(x, y), Size = new Size(w, h), CornerRadius = radius };
            box.Add(v);
            parts.Add(v);
        }

        /// <summary>Shows what a TitleInfo carries: meta line, synopsis (the detail's, else the preview's), cast (hidden when empty).</summary>
        void Apply(TitleInfo info)
        {
            _meta1.Text = info.MetaLine ?? "";
            string d = info.Meta.Preview.Description;
            _syn.Text = string.IsNullOrEmpty(d) ? _m.Description ?? "" : d;
            if (info.Cast.Count > 0) { _cast.Text = "Cast: " + string.Join(", ", info.Cast); _cast.Show(); }
            else _cast.Hide();
        }

        async void LoadAsync()
        {
            var title = _m;
            MetaDetail meta = null;
            try { meta = await _svc.Data.GetMetaAsync(_op, title.Type, title.Id, CancellationToken.None); }
            catch (Exception) { }
            if (!ReferenceEquals(title, _m)) return; // another title was loaded meanwhile
            if (meta == null || meta.Preview == null) meta = new MetaDetail(_m, new Video[0]); // a failed meta keeps the preview
            else Apply(TitleBuilder.Build(meta, _m.Type));
            _meta = meta;
            await ChooseAsync();
        }

        /// <summary>Picks the episode and start for Play (as the Home cards do) and writes the Play label; a failure leaves what is shown.</summary>
        async Task ChooseAsync()
        {
            var title = _m;
            try
            {
                var c = await _play.ChooseAsync(_m, _meta, PlayLauncher.HintFor(_m, _watch));
                if (!ReferenceEquals(title, _m)) return;
                _ep = c.Episode; _startMs = c.StartMs; _meta = c.Meta; _ready = true;
                _label[0].Text = TitleText.PlayLabel(_m.Type, _ep, _startMs);
            }
            catch (Exception) { }
        }

        /// <summary>Back from the player: the watch state changed, so read it again and re-choose.</summary>
        public override async void OnResume()
        {
            _eps.Refresh();
            try
            {
                var w = _svc.WatchFor(_op);
                var r = await w.ResumeAsync(_op, 12, CancellationToken.None);
                var nx = await w.NextUpAsync(_op, 12, CancellationToken.None);
                _watch = r.Concat(nx).ToList();
                await ChooseAsync();
            }
            catch (Exception) { }
        }

        /// <summary>The entry fades start when the screen goes on stage (X-ROW-TO-DETAIL); Home was hidden at once by the push.</summary>
        public override void Show()
        {
            base.Show();
            if (_entered) return;
            _entered = true;
            var curve = Theme.RowToDetailBackdropFadeCurve;
            _tweens.Add(new Tween(a => Tween.To(a, _backLayer, "Opacity", Theme.Opaque, Theme.RowToDetailBackdropFadeDelayMs, Theme.RowToDetailBackdropFadeMs, curve),
                () => _backLayer.Opacity = Theme.Opaque));
            _tweens.Add(new Tween(a => Tween.To(a, _content, "Opacity", Theme.Opaque, Theme.RowToDetailLogoAppearDelayMs, Theme.RowToDetailLogoAppearMs, curve),
                () => _content.Opacity = Theme.Opaque));
            var fill = _fill[_focus.Index];
            if (!_inIcons)
                _tweens.Add(new Tween(a => Tween.To(a, fill, "Opacity", Theme.Opaque, Theme.RowToDetailPlayButtonFadeDelayMs, Theme.RowToDetailPlayButtonFadeMs, Theme.RowToDetailPlayButtonFadeCurve),
                    () => fill.Opacity = Theme.Opaque));
            else fill.Opacity = Theme.Opaque;
            foreach (var g in _glyphBox)
            {
                if (g == null) continue;
                var gb = g;
                _tweens.Add(new Tween(a => Tween.To(a, gb, "Opacity", Theme.Opaque, Theme.RowToDetailListIconsAppearDelayMs, Theme.RowToDetailListIconsAppearMs, curve),
                    () => gb.Opacity = Theme.Opaque));
            }
        }

        void CompleteAll()
        {
            _eps.Complete();
            var list = _tweens.ToArray();
            _tweens.Clear();
            foreach (var t in list) t.Complete();
        }

        void Toast(string text) { _toast.Text = text ?? ""; }

        int RatedIcon() { return Array.IndexOf(IconRatings, _svc.RatingsFor(_op).Get(_m.Id)); }

        /// <summary>Focus and rating state onto the views: button fill / text colours, icon images (the set rating shows its _on variant), the icon ring.</summary>
        void Redraw()
        {
            for (int i = 0; i < _kind.Length; i++)
            {
                bool f = !_inIcons && _focus.Index == i;
                int color = f ? Theme.DetailPlayText : _kind[i] == KindMore ? Theme.DetailMoreDimText : Theme.DetailButtonText;
                if (f) _fill[i].Show(); else _fill[i].Hide();
                _label[i].TextColor = UiKit.Rgb(color);
                if (_kind[i] == KindPlay) _playLabelGlyph.TextColor = UiKit.Rgb(color);
                else foreach (var p in _glyph[i]) p.BackgroundColor = UiKit.Rgb(color);
            }
            int rated = RatedIcon();
            var boxes = new[] { Theme.DetailIconDislike, Theme.DetailIconLike, Theme.DetailIconLove };
            for (int i = 0; i < 3; i++)
                UiKit.ShowImage(_icons[i], _svc.Images, _svc.ImagePath("res/ui/" + IconNames[i] + (rated == i ? "_on" : "") + ".png"), boxes[i][2], boxes[i][3],
                    FittingModeType.ShrinkToFit, ImagePriority.High, Theme.Opaque);
            if (_inIcons)
            {
                var b = boxes[_icon];
                int cx = b[0] + b[2] / 2, cy = b[1] + b[3] / 2, ro = Theme.DetailIconRingD, ri = Theme.DetailIconRingInnerD;
                _ringOuter.Position = new Position(cx - ro / 2, cy - ro / 2);
                _ringInner.Position = new Position(cx - ri / 2, cy - ri / 2);
                _ringOuter.Show(); _ringInner.Show();
            }
            else { _ringOuter.Hide(); _ringInner.Hide(); }
        }

        /// <summary>Select on a rating icon: sets that rating (the same one again clears it); saved on this TV at once, the server mirror follows best effort.</summary>
        async void Rate(int i)
        {
            var ratings = _svc.RatingsFor(_op);
            var r = ratings.Get(_m.Id) == IconRatings[i] ? TitleRating.None : IconRatings[i];
            var task = ratings.SetAsync(_m.Type, _m.Id, r); // the local save runs before its first await
            Redraw();
            try { await task; } catch (Exception) { }
        }

        async void PlayPressed()
        {
            if (_ready) await _play.PlayAsync(_m, _meta, _ep, _startMs, Toast);
            else await _play.ChooseAndPlayAsync(_m, null, PlayLauncher.HintFor(_m, _watch), Toast);
        }

        /// <summary>Select on More Like This: the title page goes at once and the grid layer opens over it.</summary>
        void OpenSimilar()
        {
            _detail.Hide();
            _similar.Open(_m, _catalogs, _source);
        }

        /// <summary>Select on a poster in More Like This: the title replaces the current one in this screen (the old one goes on the history, Back returns to it).</summary>
        void PickSimilar(MetaPreview m)
        {
            if (m == null || m.Type != _m.Type) { Toast("Can't open this title"); return; } // the buttons are built for the type of the first title
            _history.Add(_m);
            Load(m);
        }

        /// <summary>Shows another title in this screen: per-title state is reset, the page reads like a fresh one (focus on More Like This).</summary>
        void Load(MetaPreview m)
        {
            if (_similar.Showing) { _similar.Close(); _detail.Show(); }
            _eps.SetTitle(m);
            _m = m; _meta = null; _ep = null; _startMs = 0; _ready = false;
            _inIcons = false; _icon = 1;
            _focus.Set(_kind.Length - 1);
            ShowTitle();
            Redraw();
            LoadAsync();
        }

        /// <summary>Select on Episodes &amp; More: the title page goes at once and the episodes layer opens (no slide); a title without episodes says so.</summary>
        void OpenEpisodes()
        {
            var info = TitleBuilder.Build(_meta ?? new MetaDetail(_m, new Video[0]), _m.Type);
            if (info.Seasons.Count == 0) { Toast("No episodes"); return; }
            _detail.Hide();
            _eps.Open(info);
        }

        /// <summary>Back from the episodes view fades it out and shows the title page again (focus stays on Episodes &amp; More); a running fade is finished first.
        /// Back from More Like This closes it; on the title page, a title picked from it gives way to the one before it, else Back leaves the screen.</summary>
        public override bool OnBack()
        {
            CompleteAll();
            if (_similar.Showing) { _similar.Close(); _detail.Show(); return true; }
            if (!_eps.Showing)
            {
                if (_history.Count == 0) return false;
                var prev = _history[_history.Count - 1];
                _history.RemoveAt(_history.Count - 1);
                Load(prev);
                return true;
            }
            _eps.Close(() => _detail.Show());
            return true;
        }

        public override bool OnKey(KeyAction action)
        {
            CompleteAll();
            if (_toast.Text.Length > 0) _toast.Text = "";
            if (_eps.Showing) return _eps.OnKey(action);
            if (_similar.Showing) return _similar.OnKey(action);
            if (action == KeyAction.Select)
            {
                if (_inIcons) Rate(_icon);
                else if (_kind[_focus.Index] == KindPlay) PlayPressed();
                else if (_kind[_focus.Index] == KindEpisodes) OpenEpisodes();
                else OpenSimilar();
                return true;
            }
            Direction d;
            if (!KeyMap.TryDirection(action, out d)) return false;
            if (_inIcons)
            {
                if (d == Direction.Left && _icon > 0) _icon--;
                else if (d == Direction.Right && _icon < 2) _icon++;
                else if (d == Direction.Down) _inIcons = false;
                else return true;
            }
            else if (d == Direction.Up && _focus.Index == 0)
            {
                _inIcons = true;
                int r = RatedIcon();
                _icon = r >= 0 ? r : 1; // the current rating's icon, else Like
            }
            else if (!_focus.Move(d)) return true;
            Redraw();
            return true;
        }
    }
}
