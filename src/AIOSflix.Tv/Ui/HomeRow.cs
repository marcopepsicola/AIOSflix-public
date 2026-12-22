using System;
using System.Collections.Generic;
using AIOSflix.Core.Data;
using AIOSflix.Core.Home;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;

namespace AIOSflix.Tv.Ui
{
    /// <summary>
    /// One NUI animation plus the state it ends in. Complete() (a key arriving mid-move) stops it and applies the final
    /// state at once; reaching the end applies the same state. The final action runs exactly once.
    /// </summary>
    internal sealed class Tween
    {
        readonly Animation _a;
        readonly Action _final;
        public bool Done { get; private set; }

        public Tween(int ms, Action<Animation> setup, Action final)
        {
            _final = final;
            _a = new Animation(ms);
            setup(_a);
            _a.Finished += (s, e) => { if (Done) return; Done = true; _final(); };
            _a.Play();
        }

        /// <summary>Total duration comes from the To(delay, dur) calls (max of delay + dur), so the caller gives no ms.</summary>
        public Tween(Action<Animation> setup, Action final) : this(1, setup, final) { }

        /// <summary>Ease-out move of one view property ("PositionX", "PositionY", "Opacity"; C# names, see Theme.Alpha) to a value.</summary>
        public static void To(Animation a, View v, string property, float value)
        {
            a.AnimateTo(v, property, value, new AlphaFunction(AlphaFunction.BuiltinFunctions.EaseOut));
        }

        /// <summary>Measured move: starts delayMs after the animation starts, takes durMs, follows the bezier curve {x1,y1,x2,y2}.
        /// Raises the animation's duration to delayMs + durMs when that is longer.</summary>
        public static void To(Animation a, View v, string property, float value, int delayMs, int durMs, float[] curve)
        {
            a.AnimateTo(v, property, value, delayMs, delayMs + durMs, Theme.Alpha(curve));
            if (delayMs + durMs > a.Duration) a.Duration = delayMs + durMs;
        }

        /// <summary>Measured colour change of a view's BackgroundColor (same start / duration / curve rules as the float To).</summary>
        public static void To(Animation a, View v, Color value, int delayMs, int durMs, float[] curve)
        {
            a.AnimateTo(v, "BackgroundColor", value, delayMs, delayMs + durMs, Theme.Alpha(curve));
            if (delayMs + durMs > a.Duration) a.Duration = delayMs + durMs;
        }

        public void Complete()
        {
            if (Done) return;
            Done = true;
            _a.Stop(Animation.EndActions.StopFinal);
            _final();
        }
    }

    /// <summary>Two stacked views; the new content goes on the hidden one and fades in over the old one (no reload of either).</summary>
    internal sealed class Fader
    {
        readonly View[] _r;
        int _front;

        public Fader(View a, View b) { _r = new[] { a, b }; ClearAll(); }

        /// <summary>Index of the view the next Cross binds and fades in (read before Cross).</summary>
        public int Back { get { return 1 - _front; } }

        public void ClearAll() { _r[0].Opacity = 0; _r[1].Opacity = 0; }

        /// <summary>Binds the front view and shows it at once.</summary>
        public void Set(Action<int> bind)
        {
            bind(_front);
            _r[_front].Opacity = Theme.Opaque;
            _r[1 - _front].Opacity = 0;
        }

        /// <summary>The front view (already bound) fades in from nothing: a row that just became the focused one.</summary>
        public void FadeFront(List<Tween> tweens, int delayMs, int durMs, float[] curve)
        {
            var v = _r[_front];
            v.Opacity = 0;
            tweens.Add(new Tween(a => Tween.To(a, v, "Opacity", Theme.Opaque, delayMs, durMs, curve), () => v.Opacity = Theme.Opaque));
        }

        public void Cross(Action<int> bind, List<Tween> tweens, int delayMs, int durMs, float[] curve)
        {
            int f = _front, b = 1 - _front;
            bind(b);
            _r[b].Opacity = 0;
            _r[b].RaiseToTop();
            tweens.Add(new Tween(a => Tween.To(a, _r[b], "Opacity", Theme.Opaque, delayMs, durMs, curve),
                () => { _r[b].Opacity = Theme.Opaque; _r[f].Opacity = 0; _front = b; }));
        }
    }

    /// <summary>Card content: landscape image, bottom fade, title art (Logo) else the item name, badge pills. Two of these crossfade.</summary>
    internal sealed class CardLayer
    {
        public readonly View Root;
        readonly ImageView _img;
        readonly TextLabel _title;
        readonly ImageView _logo;
        readonly View _art = new View(); // title art (logo or name): own opacity, the image helper owns the logo's
        readonly View[] _pill = new View[HomeBadges.MaxPills], _glyphTile = new View[HomeBadges.MaxPills];
        readonly TextLabel[] _pillText = new TextLabel[HomeBadges.MaxPills], _glyph = new TextLabel[HomeBadges.MaxPills];
        readonly View _barTrack, _bar;
        readonly int _w = Theme.FocusedCard[2] - 2 * Theme.CardBorder, _h = Theme.FocusedCard[3] - 2 * Theme.CardBorder;

        public CardLayer()
        {
            Root = new View { Size = new Size(_w, _h) };
            _img = new ImageView { Size = new Size(_w, _h) };
            Root.Add(_img);
            int sh = Theme.CardFadeH / Theme.CardFadeStrips;
            for (int i = 0; i < Theme.CardFadeStrips; i++)
                Root.Add(new View
                {
                    BackgroundColor = new Color(0f, 0f, 0f, Theme.CardFadeMax * (i + 1) / Theme.CardFadeStrips),
                    Position = new Position(0, _h - Theme.CardFadeH + i * sh),
                    Size = new Size(_w, sh),
                });
            int artX = Theme.TitleArtInsetX - Theme.CardBorder, artBottom = _h - (Theme.TitleArtBottomInset - Theme.CardBorder); // spec: S-HOME-ROW title art anchor
            _logo = new ImageView { Position = new Position(artX, artBottom - Theme.TitleArtH), Size = new Size(Theme.TitleArtW, Theme.TitleArtH) };
            _art.Size = new Size(_w, _h);
            Root.Add(_art);
            _art.Add(_logo);
            _title = UiKit.PxLabel("", Theme.CardTitleSize, Theme.TextPrimary, artX, artBottom - Theme.CardTitleH, Theme.CardTitleW, Theme.CardTitleH, false, true);
            _title.VerticalAlignment = VerticalAlignment.Bottom;
            _title.Ellipsis = true;
            _art.Add(_title);
            for (int i = 0; i < _pill.Length; i++)
            {
                _pill[i] = new View { BackgroundColor = new Color(0f, 0f, 0f, Theme.BadgePillAlpha), CornerRadius = Theme.BadgeRadius };
                _glyphTile[i] = new View
                {
                    BackgroundColor = UiKit.Rgb(Theme.Accent), CornerRadius = Theme.BadgeIconRadius,
                    Position = new Position(Theme.BadgePadX, (Theme.BadgeH - Theme.BadgeIconSize) / 2), Size = new Size(Theme.BadgeIconSize, Theme.BadgeIconSize),
                };
                _glyph[i] = UiKit.PxLabel("\u201C", Theme.BadgeTextSize, Theme.BadgeText, 0, 0, Theme.BadgeIconSize, Theme.BadgeIconSize, true, true); // quote pill icon
                _pillText[i] = UiKit.PxLabel("", Theme.BadgeTextSize, Theme.BadgeText, Theme.BadgePadX + Theme.BadgeIconSize + Theme.BadgeIconGap, 0, 0, Theme.BadgeH, false, true);
                _pillText[i].VerticalAlignment = VerticalAlignment.Center;
                _glyphTile[i].Add(_glyph[i]);
                _pill[i].Add(_glyphTile[i]);
                _pill[i].Add(_pillText[i]);
                _pill[i].Hide();
                Root.Add(_pill[i]);
            }
            _barTrack = new View { BackgroundColor = UiKit.Rgb(Theme.ProgressTrack), Position = new Position(0, _h - Theme.ProgressBarH), Size = new Size(_w, Theme.ProgressBarH) };
            _bar = new View { BackgroundColor = UiKit.Rgb(Theme.Accent), Position = new Position(0, _h - Theme.ProgressBarH), Size = new Size(0, Theme.ProgressBarH) };
            Root.Add(_barTrack);
            Root.Add(_bar);
        }

        /// <summary>The title art (logo or name) fades in on its own after Bind (X-ROW-FOCUS-MOVE TitleArtFade, over the card's own fade).</summary>
        public void FadeArt(List<Tween> tweens, int delayMs, int durMs, float[] curve)
        {
            var v = _art;
            v.Opacity = 0;
            tweens.Add(new Tween(a => Tween.To(a, v, "Opacity", Theme.Opaque, delayMs, durMs, curve), () => v.Opacity = Theme.Opaque));
        }

        /// <summary>progress 0..1 draws the red bar along the card bottom; negative hides it.</summary>
        public void Bind(AppServices svc, MetaPreview m, float progress = -1f)
        {
            if (progress < 0f) { _barTrack.Hide(); _bar.Hide(); }
            else { _barTrack.Show(); _bar.Show(); _bar.Size = new Size((int)(_w * progress), Theme.ProgressBarH); }
            UiKit.ShowImage(_img, svc.Images, svc.ImagePath(string.IsNullOrEmpty(m.Background) ? m.Poster : m.Background), _w, _h, FittingModeType.ScaleToFill, ImagePriority.High, Theme.Opaque);
            if (string.IsNullOrEmpty(m.Logo))
            {
                UiKit.ShowImage(_logo, svc.Images, null, Theme.TitleArtW, Theme.TitleArtH, FittingModeType.ShrinkToFit, ImagePriority.High, Theme.Opaque); // drops a pending logo of the item before
                _title.Text = m.Name ?? ""; _title.Show(); _logo.Hide();
            }
            else
            {
                UiKit.ShowImage(_logo, svc.Images, svc.ImagePath(m.Logo), Theme.TitleArtW, Theme.TitleArtH, FittingModeType.ShrinkToFit, ImagePriority.High, Theme.Opaque,
                    () => { _title.Text = m.Name ?? ""; _title.Show(); _logo.Hide(); }); // logo failed: the name instead
                _logo.Show(); _title.Hide();
            }
            BindPills(m);
        }

        /// <summary>Pills (HomeBadges.Pills) lie bottom-right, in order left to right, the last one at the right inset (S-HOME-ROW Badges).</summary>
        void BindPills(MetaPreview m)
        {
            var pills = HomeBadges.Pills(m);
            for (int i = pills.Count; i < _pill.Length; i++) _pill[i].Hide();
            int right = _w - Theme.BadgeRightInset, top = _h - Theme.BadgeBottomInset - Theme.BadgeH;
            for (int k = pills.Count - 1; k >= 0; k--)
            {
                int tw = pills[k].Text.Length * Theme.BadgeCharW;
                int w = 2 * Theme.BadgePadX + Theme.BadgeIconSize + Theme.BadgeIconGap + tw;
                right -= w;
                _pill[k].Position = new Position(right, top);
                _pill[k].Size = new Size(w, Theme.BadgeH);
                _pillText[k].Size = new Size(tw, Theme.BadgeH);
                _pillText[k].Text = pills[k].Text;
                if (pills[k].IsQuote) _glyph[k].Show(); else _glyph[k].Hide();
                _pill[k].Show();
                right -= Theme.BadgeGap;
            }
        }
    }

    /// <summary>The meta line (meta = true) or the synopsis of the focused item. Two of each crossfade, each kind on its own timings.</summary>
    internal sealed class TextLayer
    {
        public readonly View Root = new View();
        readonly TextLabel _label;
        readonly bool _meta;

        public TextLayer(bool meta)
        {
            _meta = meta;
            var s = Theme.Synopsis;
            if (meta) _label = UiKit.PxLabel("", Theme.MetaSize, Theme.TextPrimary, s[0], Theme.MetaY, s[2], s[1] - Theme.MetaY, UiKit.Weight.Medium);
            else
            {
                _label = UiKit.PxLabel("", Theme.SynopsisSize, Theme.SynopsisText, s[0], s[1], s[2], s[3]);
                _label.MultiLine = true;
                _label.LineWrapMode = LineWrapMode.Word;
                _label.Ellipsis = true;
            }
            Root.Add(_label);
        }

        public void Bind(MetaPreview m)
        {
            _label.Text = _meta ? HomeText.MetaLine(m) : (m.Description ?? "");
        }
    }

    /// <summary>Billboard layouts: Home (S-HOME-BILLBOARD) and the Shows/Movies page states A (title, meta only) and B (synopsis and buttons too), S-SHOWS-PAGE / S-MOVIES-PAGE.</summary>
    public enum BbLayout { Home, ShowsA, ShowsB, MoviesA, MoviesB }

    /// <summary>
    /// Billboard (S-HOME-BILLBOARD): backdrop in a rounded frame, title art (Logo) else the title as styled text, meta line,
    /// synopsis, Play and More Info pills. It covers y 0..BillboardH over the rows; the screen binds one item and the focused pill.
    /// Two layers: the backdrop (tint, frame, image, shade) and the art (tag, title, meta, synopsis, buttons, badge); SetLayout places the art per page state.
    /// </summary>
    internal sealed class Billboard
    {
        public readonly View Root;
        public View BackLayer { get { return _backLayer; } } // backdrop layer: tint, frame, image, shade
        readonly AppServices _svc;
        readonly View _backLayer = new View { Size = new Size(1920, Theme.BillboardH) }, _artLayer = new View { Size = new Size(1920, Theme.BillboardH) };
        readonly View _extra = new View { Size = new Size(1920, Theme.BillboardH) }; // synopsis, buttons: hidden in the A layouts, faded in by ToB
        readonly List<View> _tint = new List<View>();
        readonly ImageView _back, _logo;
        readonly TextLabel _name, _meta, _syn;
        readonly View[] _ring = new View[2], _fill = new View[2];
        readonly TextLabel _playIcon, _playLabel, _moreLabel;
        readonly View _tag;
        readonly View _badge, _badgeTile;
        readonly TextLabel _badgeGlyph, _badgeText;
        BbLayout _layout = BbLayout.Home;
        int[] _logoBox = Theme.BillboardTitle;
        bool _isSeries, _badgeQuote;
        string _badgeLabel;

        public Billboard(AppServices svc)
        {
            _svc = svc;
            Root = new View { BackgroundColor = UiKit.Rgb(Theme.BillboardBgBottom), Size = new Size(1920, Theme.BillboardH) };
            Root.Add(_backLayer);
            Root.Add(_artLayer);
            int th = Theme.BillboardTintH / Theme.BillboardTintStrips;
            for (int i = 0; i < Theme.BillboardTintStrips; i++)
            {
                var strip = new View { Position = new Position(0, i * th), Size = new Size(1920, th) };
                _tint.Add(strip);
                _backLayer.Add(strip);
            }
            SetTint(Theme.BillboardBgTop);
            var f = Theme.BillboardFrame;
            _backLayer.Add(new View { BackgroundColor = UiKit.Rgb(Theme.BillboardFrameBorder), Position = new Position(f[0], f[1]), Size = new Size(f[2], f[3]), CornerRadius = Theme.BillboardRadius });
            _back = new ImageView { Position = new Position(f[0] + 1, f[1] + 1), Size = new Size(f[2] - 2, f[3] - 2), CornerRadius = Theme.BillboardRadius - 1 };
            _backLayer.Add(_back);
            int sw = Theme.BillboardShadeW / Theme.BillboardShadeStrips;
            for (int i = 0; i < Theme.BillboardShadeStrips; i++)
                _backLayer.Add(new View
                {
                    BackgroundColor = new Color(0f, 0f, 0f, Theme.BillboardShadeMax * (Theme.BillboardShadeStrips - i) / Theme.BillboardShadeStrips),
                    Position = new Position(f[0] + 1 + i * sw, f[1] + Theme.BillboardRadius), Size = new Size(sw, f[3] - 2 * Theme.BillboardRadius),
                });
            _tag = new View();
            int mk = Theme.PageTagMarkSize;
            _tag.Add(new ImageView { ResourceUrl = svc.ImagePath("res/ui/mark.png"), Position = new Position(0, (Theme.PageBbTagA[3] - mk) / 2), Size = new Size(mk, mk) });
            var tagText = UiKit.PxLabel("SERIES", Theme.PageTagTextSize, Theme.PageTagText, mk + Theme.PageTagGap, 0, Theme.PageBbTagA[2] - mk - Theme.PageTagGap, Theme.PageBbTagA[3], UiKit.Weight.Medium);
            tagText.VerticalAlignment = VerticalAlignment.Center;
            _tag.Add(tagText);
            _tag.Hide();
            var t = Theme.BillboardTitle;
            _logo = new ImageView { Position = new Position(t[0], t[1]), Size = new Size(t[2], t[3]) };
            _name = UiKit.PxLabel("", Theme.BillboardTitleSize, Theme.TextPrimary, t[0], t[1], Theme.BillboardSynopsis[2] + 100, t[3], false, true);
            _name.VerticalAlignment = VerticalAlignment.Bottom;
            _name.Ellipsis = true;
            var m = Theme.BillboardMeta;
            _meta = UiKit.PxLabel("", Theme.BillboardMetaSize, Theme.BillboardMetaText, m[0], m[1] - Theme.LabelCapInset, 900, m[3] + 12, false, true);
            var sy = Theme.BillboardSynopsis;
            _syn = UiKit.PxLabel("", Theme.BillboardSynopsisSize, Theme.BillboardSynopsisText, sy[0], sy[1] - Theme.LabelCapInset, sy[2] + 6, 3 * Theme.BillboardSynopsisLine);
            _syn.MultiLine = true;
            _syn.LineWrapMode = LineWrapMode.Word;
            _syn.Ellipsis = true;
            _artLayer.Add(_tag);
            _artLayer.Add(_logo);
            _artLayer.Add(_name);
            _artLayer.Add(_meta);
            _artLayer.Add(_extra);
            _extra.Add(_syn);
            Pill(0, Theme.BillboardPlay, Theme.BillboardPlayFill);
            Pill(1, Theme.BillboardMore, Theme.BillboardMoreFill);
            _playIcon = Label("\u25B6", 24, Theme.BillboardPlayText, Theme.BillboardPlayIcon[0], Theme.BillboardPlay);
            _playLabel = Label("Play", Theme.BillboardButtonSize, Theme.BillboardPlayText, Theme.BillboardPlayLabel[0], Theme.BillboardPlay);
            _moreLabel = Label("More Info", Theme.BillboardButtonSize, Theme.BillboardMoreText, Theme.BillboardMoreLabel[0], Theme.BillboardMore);
            _badge = new View { BackgroundColor = new Color(0f, 0f, 0f, Theme.BadgePillAlpha), CornerRadius = Theme.MoviesBadgeRadius, Position = new Position(0, Theme.MoviesBadge[1]), Size = new Size(0, Theme.MoviesBadge[3]) };
            int bh = Theme.MoviesBadge[3];
            _badgeTile = new View
            {
                BackgroundColor = UiKit.Rgb(Theme.MoviesBadgeIcon), CornerRadius = Theme.BadgeIconRadius,
                Position = new Position(Theme.BadgePadX, (bh - Theme.PageBadgeIconSize) / 2), Size = new Size(Theme.PageBadgeIconSize, Theme.PageBadgeIconSize),
            };
            _badgeGlyph = UiKit.PxLabel("\u201C", Theme.PageBadgeTextSize, Theme.BadgeText, 0, 0, Theme.PageBadgeIconSize, Theme.PageBadgeIconSize, true, true);
            _badgeText = UiKit.PxLabel("", Theme.PageBadgeTextSize, Theme.BadgeText, Theme.BadgePadX + Theme.PageBadgeIconSize + Theme.BadgeIconGap, 0, 0, bh, false, true);
            _badgeText.VerticalAlignment = VerticalAlignment.Center;
            _badgeText.Ellipsis = true;
            _badgeTile.Add(_badgeGlyph);
            _badge.Add(_badgeTile);
            _badge.Add(_badgeText);
            _badge.Hide();
            _artLayer.Add(_badge);
            SetFocus(-1);
            SetLayout(BbLayout.Home);
        }

        void Pill(int i, int[] box, int fill)
        {
            int r = Theme.BillboardFocusRing;
            _ring[i] = new View { BackgroundColor = Color.White, Position = new Position(box[0] - r, box[1] - r), Size = new Size(box[2] + 2 * r, box[3] + 2 * r), CornerRadius = Theme.BillboardButtonRadius + r };
            _extra.Add(_ring[i]);
            _fill[i] = new View { BackgroundColor = UiKit.Rgb(fill), Position = new Position(box[0], box[1]), Size = new Size(box[2], box[3]), CornerRadius = Theme.BillboardButtonRadius };
            _extra.Add(_fill[i]);
        }

        TextLabel Label(string text, int size, int color, int x, int[] pill)
        {
            var l = UiKit.PxLabel(text, size, color, x, pill[1], pill[2], pill[3], UiKit.Weight.Medium);
            l.VerticalAlignment = VerticalAlignment.Center;
            _extra.Add(l);
            return l;
        }

        /// <summary>0 = Play, 1 = More Info get the white ring; -1 none.</summary>
        public void SetFocus(int pill)
        {
            for (int i = 0; i < _ring.Length; i++)
                if (i == pill) _ring[i].Show(); else _ring[i].Hide();
        }

        /// <summary>Recolours the top tint strips (Shows page ambient colour, Theme.ShowsAmbientTop); same fade as the Home tint.</summary>
        public void SetTint(int rgb)
        {
            for (int i = 0; i < _tint.Count; i++)
                _tint[i].BackgroundColor = new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, (Theme.BillboardTintStrips - i) / (float)Theme.BillboardTintStrips);
        }

        static int[] Up(int[] b) { return new[] { b[0], b[1] - Theme.ShowsBillboardShiftAB, b[2], b[3] }; }

        /// <summary>Boxes of one layout; tag / syn / play null = not shown. MoviesA tag sits above the logo like the Shows A tag (own derivation, Movies tag is unmeasured); MoviesB has none.</summary>
        static void Boxes(BbLayout l, out int[] tag, out int[] logo, out int[] meta, out int[] syn, out int[] play, out int[] more)
        {
            tag = null; syn = null; play = null; more = null;
            switch (l)
            {
                case BbLayout.ShowsA: tag = Theme.PageBbTagA; logo = Theme.ShowsLogoA; meta = Theme.ShowsMetaA; break;
                case BbLayout.ShowsB:
                    tag = Theme.ShowsTagB; logo = Theme.ShowsLogoB; meta = Theme.ShowsMetaB;
                    syn = Theme.ShowsSynopsisB; play = Theme.ShowsPlayB; more = Theme.ShowsMoreB; break;
                case BbLayout.MoviesA:
                    tag = new[] { Theme.PageBbTagA[0], Theme.MoviesLogo[1] - (Theme.ShowsLogoA[1] - Theme.PageBbTagA[1]), Theme.PageBbTagA[2], Theme.PageBbTagA[3] };
                    logo = Theme.MoviesLogo; meta = Theme.MoviesMeta; break;
                case BbLayout.MoviesB:
                    logo = Up(Theme.MoviesLogo); meta = Up(Theme.MoviesMeta);
                    syn = Theme.ShowsSynopsisB; play = Theme.ShowsPlayB; more = Theme.ShowsMoreB; break;
                default:
                    logo = Theme.BillboardTitle; meta = Theme.BillboardMeta;
                    syn = Theme.BillboardSynopsis; play = Theme.BillboardPlay; more = Theme.BillboardMore; break;
            }
        }

        /// <summary>Places the art per layout (Home = the S-HOME-BILLBOARD positions); the A layouts hide synopsis and buttons.</summary>
        public void SetLayout(BbLayout l)
        {
            _layout = l;
            int[] tag, logo, meta, syn, play, more;
            Boxes(l, out tag, out logo, out meta, out syn, out play, out more);
            _logoBox = logo;
            _logo.Position = new Position(logo[0], logo[1]); _logo.Size = new Size(logo[2], logo[3]);
            _name.Position = new Position(logo[0], logo[1]); _name.Size = new Size((syn ?? Theme.ShowsSynopsisB)[2] + 100, logo[3]);
            _meta.Position = new Position(meta[0], meta[1] - Theme.LabelCapInset); _meta.Size = new Size(900, meta[3] + 12);
            if (tag != null) { _tag.Position = new Position(tag[0], tag[1]); _tag.Size = new Size(tag[2], tag[3]); }
            if (syn != null) PlaceExtra(syn, play, more);
            if (syn != null) _extra.Show(); else _extra.Hide();
            _extra.Opacity = Theme.Opaque;
            RefreshTagBadge();
        }

        void PlaceExtra(int[] syn, int[] play, int[] more)
        {
            _syn.Position = new Position(syn[0], syn[1] - Theme.LabelCapInset); _syn.Size = new Size(syn[2] + 6, 3 * Theme.BillboardSynopsisLine);
            int r = Theme.BillboardFocusRing;
            int[][] box = { play, more };
            for (int i = 0; i < 2; i++)
            {
                _ring[i].Position = new Position(box[i][0] - r, box[i][1] - r);
                _fill[i].Position = new Position(box[i][0], box[i][1]);
            }
            int dx = play[0] - Theme.BillboardPlay[0], dy = play[1] - Theme.BillboardPlay[1];
            _playIcon.Position = new Position(Theme.BillboardPlayIcon[0] + dx, play[1]);
            _playLabel.Position = new Position(Theme.BillboardPlayLabel[0] + dx, play[1]);
            _moreLabel.Position = new Position(Theme.BillboardMoreLabel[0] + (more[0] - Theme.BillboardMore[0]), more[1]);
        }

        bool PageLayout { get { return _layout != BbLayout.Home; } }

        /// <summary>Series tag (page layouts, series items only) and badge (page layouts, text present only).</summary>
        void RefreshTagBadge()
        {
            int[] tag, logo, meta, syn, play, more;
            Boxes(_layout, out tag, out logo, out meta, out syn, out play, out more);
            if (PageLayout && _isSeries && tag != null) _tag.Show(); else _tag.Hide();
            if (!PageLayout || string.IsNullOrEmpty(_badgeLabel)) { _badge.Hide(); return; }
            int maxText = Theme.ShowsQuote[2] - 2 * Theme.BadgePadX - Theme.PageBadgeIconSize - Theme.BadgeIconGap;
            int tw = Math.Min(_badgeLabel.Length * Theme.PageBadgeCharW, maxText);
            int w = 2 * Theme.BadgePadX + Theme.PageBadgeIconSize + Theme.BadgeIconGap + tw;
            _badge.Position = new Position(Theme.PageBadgeRight - w, Theme.MoviesBadge[1]);
            _badge.Size = new Size(w, Theme.MoviesBadge[3]);
            _badgeText.Size = new Size(tw, Theme.MoviesBadge[3]);
            _badgeText.Text = _badgeLabel;
            if (_badgeQuote) _badgeGlyph.Show(); else _badgeGlyph.Hide();
            _badge.Show();
        }

        /// <summary>A to B: the content (tag, title, meta) slides up by the shift, synopsis and buttons fade in, both PageBbAToBMs; the end state is SetLayout(b).</summary>
        public void ToB(List<Tween> tweens, BbLayout b)
        {
            int[] tag, logo, meta, syn, play, more;
            Boxes(b, out tag, out logo, out meta, out syn, out play, out more);
            if (syn != null) { PlaceExtra(syn, play, more); _extra.Opacity = 0; _extra.Show(); }
            int shift = Theme.ShowsBillboardShiftAB, ms = Theme.PageBbAToBMs;
            var curve = Theme.PageBbAToBCurve;
            View[] slide = { _tag, _logo, _name, _meta };
            tweens.Add(new Tween(a =>
            {
                foreach (var v in slide) Tween.To(a, v, "PositionY", v.PositionY - shift, 0, ms, curve);
                if (syn != null) Tween.To(a, _extra, "Opacity", Theme.Opaque, 0, ms, curve);
            }, () => SetLayout(b)));
        }

        /// <summary>Tab switch pop-in: the backdrop layer appears at delayMs, the art and text layer TabSwitchBackdropToImageMs later (opacity 0 to 1 over TabSwitchPopMs).</summary>
        public void PopIn(List<Tween> tweens, int delayMs)
        {
            _backLayer.Opacity = 0; _artLayer.Opacity = 0;
            tweens.Add(new Tween(a => Tween.To(a, _backLayer, "Opacity", Theme.Opaque, delayMs, Theme.TabSwitchPopMs, Theme.TabSwitchPillSlideCurve), () => _backLayer.Opacity = Theme.Opaque));
            tweens.Add(new Tween(a => Tween.To(a, _artLayer, "Opacity", Theme.Opaque, delayMs + Theme.TabSwitchBackdropToImageMs, Theme.TabSwitchPopMs, Theme.TabSwitchPillSlideCurve), () => _artLayer.Opacity = Theme.Opaque));
        }

        /// <summary>X-PICKER-TO-HOME: the backdrop (BillboardImageFade) and the art with the title logo (BillboardLogoFade) fade in on their own timings.</summary>
        public void EnterFade(List<Tween> tweens)
        {
            _backLayer.Opacity = 0; _artLayer.Opacity = 0;
            tweens.Add(new Tween(a => Tween.To(a, _backLayer, "Opacity", Theme.Opaque, Theme.PickerToHomeBillboardImageFadeDelayMs, Theme.PickerToHomeBillboardImageFadeMs, Theme.PickerToHomeBillboardImageFadeCurve),
                () => _backLayer.Opacity = Theme.Opaque));
            tweens.Add(new Tween(a => Tween.To(a, _artLayer, "Opacity", Theme.Opaque, Theme.PickerToHomeBillboardLogoFadeDelayMs, Theme.PickerToHomeBillboardLogoFadeMs, Theme.PickerToHomeBillboardLogoFadeCurve),
                () => _artLayer.Opacity = Theme.Opaque));
        }

        /// <summary>Both layers opaque at once.</summary>
        public void ShowAll()
        {
            _backLayer.Opacity = Theme.Opaque; _artLayer.Opacity = Theme.Opaque;
        }

        public void Bind(MetaPreview m)
        {
            var f = Theme.BillboardFrame;
            var t = _logoBox; // title art keeps its aspect inside the title box (ShrinkToFit; ScaleToFill would crop it)
            UiKit.ShowImage(_back, _svc.Images, _svc.ImagePath(string.IsNullOrEmpty(m.Background) ? m.Poster : m.Background), f[2] - 2, f[3] - 2, FittingModeType.ScaleToFill, ImagePriority.High, Theme.Opaque);
            if (string.IsNullOrEmpty(m.Logo))
            {
                UiKit.ShowImage(_logo, _svc.Images, null, t[2], t[3], FittingModeType.ShrinkToFit, ImagePriority.High, Theme.Opaque); // drops a pending logo of the item before
                _name.Text = m.Name ?? ""; _name.Show(); _logo.Hide();
            }
            else
            {
                UiKit.ShowImage(_logo, _svc.Images, _svc.ImagePath(m.Logo), t[2], t[3], FittingModeType.ShrinkToFit, ImagePriority.High, Theme.Opaque,
                    () => { _name.Text = m.Name ?? ""; _name.Show(); _logo.Hide(); }); // logo failed: the title as text
                _logo.Show(); _name.Hide();
            }
            _meta.Text = HomeText.MetaLine(m);
            _syn.Text = m.Description ?? "";
            _isSeries = m.Type == "series";
            _badgeQuote = !string.IsNullOrEmpty(m.Quote);
            _badgeLabel = _badgeQuote ? m.Quote : HomeBadges.RankText(m);
            RefreshTagBadge();
        }
    }

    /// <summary>
    /// One recycled row view: title, 6 poster views, and (focused only) the card, meta line and synopsis.
    /// Its Root sits at y = 0 (current), +RowPitch (below peek) or -RowPitch (above). Data is bound by the screen.
    /// </summary>
    internal sealed class RowView
    {
        const int Pitch = Theme.PosterW + Theme.PosterGap;
        const int Top10CardX = 64 + Theme.Top10CardShift; // Theme.FocusedCard[0] + shift
        readonly AppServices _svc;
        readonly TextLabel _title, _status;
        readonly List<ImageView> _posters = new List<ImageView>();
        readonly Dictionary<ImageView, View[]> _bars = new Dictionary<ImageView, View[]>(); // track + red bar, children of their poster
        readonly View _frame;
        readonly Dictionary<ImageView, TextLabel> _numOf = new Dictionary<ImageView, TextLabel>(); // Top 10: numeral behind each poster
        readonly TextLabel _focusNum;
        readonly CardLayer[] _cards = { new CardLayer(), new CardLayer() };
        readonly TextLayer[] _metas = { new TextLayer(true), new TextLayer(true) }, _syns = { new TextLayer(false), new TextLayer(false) };
        readonly Fader _cardFade, _metaFade, _synFade;
        public readonly View Root;

        public int Row = -1;
        public int Col;
        public string Title = "";
        public string StatusText = "";
        public IReadOnlyList<MetaPreview> Metas;
        /// <summary>Per item 0..1 watch progress (red bar), parallel to Metas; null = no bars in this row.</summary>
        public IReadOnlyList<float> Progress;
        public bool Focused;
        /// <summary>Top 10 layout (S-HOME-TOP10): card and posters shifted right, an outlined numeral behind each poster.</summary>
        public bool Top10;

        public RowView(AppServices svc)
        {
            _svc = svc;
            Root = new View { Size = new Size(1920, 1080) };
            _title = UiKit.PxLabel("", Theme.RowTitleSize, Theme.TextPrimary, Theme.RowTitleX, Theme.RowTitleY,
                Theme.RowTitleW, Theme.FocusedCard[1] - Theme.RowTitleY, false, true);
            Root.Add(_title);
            _focusNum = NewNumeral();
            Root.Add(_focusNum);
            var nums = new List<TextLabel>();
            for (int k = 0; k < Theme.PosterViews; k++) { var n = NewNumeral(); nums.Add(n); Root.Add(n); } // all numerals first: every poster covers them
            for (int k = 0; k < Theme.PosterViews; k++)
            {
                var p = new ImageView { Size = new Size(Theme.PosterW, Theme.PosterH), Position = new Position(0, Theme.PosterY), CornerRadius = Theme.PosterRadius };
                var track = new View { BackgroundColor = UiKit.Rgb(Theme.ProgressTrack), Position = new Position(0, Theme.PosterH - Theme.ProgressBarH), Size = new Size(Theme.PosterW, Theme.ProgressBarH) };
                var bar = new View { BackgroundColor = UiKit.Rgb(Theme.Accent), Position = new Position(0, Theme.PosterH - Theme.ProgressBarH), Size = new Size(0, Theme.ProgressBarH) };
                track.Hide(); bar.Hide();
                p.Add(track); p.Add(bar);
                _bars[p] = new[] { track, bar };
                _numOf[p] = nums[k];
                _posters.Add(p);
                Root.Add(p);
            }
            var fc = Theme.FocusedCard;
            _frame = new View { BackgroundColor = Color.White, Position = new Position(fc[0], fc[1]), Size = new Size(fc[2], fc[3]), CornerRadius = Theme.CardRadius };
            var box = new View { BackgroundColor = Color.Black, Position = new Position(Theme.CardBorder, Theme.CardBorder), Size = new Size(fc[2] - 2 * Theme.CardBorder, fc[3] - 2 * Theme.CardBorder), CornerRadius = Theme.CardImageRadius };
            _frame.Add(box);
            box.Add(_cards[0].Root);
            box.Add(_cards[1].Root);
            _status = UiKit.PxLabel("", Theme.SynopsisSize, Theme.TextSecondary, Theme.CardTitleInset, Theme.CardTitleInset,
                fc[2] - 2 * Theme.CardBorder - 2 * Theme.CardTitleInset, fc[3] - 2 * Theme.CardBorder - 2 * Theme.CardTitleInset);
            _status.MultiLine = true;
            box.Add(_status);
            Root.Add(_frame);
            Root.Add(_metas[0].Root);
            Root.Add(_metas[1].Root);
            Root.Add(_syns[0].Root);
            Root.Add(_syns[1].Root);
            _cardFade = new Fader(_cards[0].Root, _cards[1].Root);
            _metaFade = new Fader(_metas[0].Root, _metas[1].Root);
            _synFade = new Fader(_syns[0].Root, _syns[1].Root);
        }

        int Count { get { return Metas == null ? 0 : Metas.Count; } }
        float Prog(int item) { return Progress != null && item >= 0 && item < Progress.Count ? Progress[item] : -1f; }
        int PosterPitch { get { return Top10 ? Theme.Top10PosterPitch : Pitch; } }
        int BaseX(int k) { return (Top10 ? Theme.Top10PosterFirstX : Theme.PosterFirstX) + k * PosterPitch; }

        static TextLabel NewNumeral()
        {
            var t = UiKit.PxLabel("", Theme.NumeralSize, Theme.NumeralFill, 0, Theme.NumeralTop - Theme.NumeralCapInset, 400, 360, false, true);
            t.Hide();
            return t;
        }

        void SetOutline(TextLabel t, int color)
        {
            var o = new PropertyMap();
            o.Add("color", new PropertyValue(UiKit.Rgb(color)));
            o.Add("width", new PropertyValue((float)Theme.NumeralOutlineW));
            t.Outline = o;
        }

        /// <summary>Numeral x for a poster at x (the text "10" starts further left: it is not in the video, own choice).</summary>
        float NumX(TextLabel n, float posterX) { return posterX - Theme.NumeralLeftOfPoster - (n.Text.Length > 1 ? Theme.NumeralTenExtra : 0); }

        void SetX(ImageView p, float x) { p.PositionX = x; _numOf[p].PositionX = NumX(_numOf[p], x); }

        void ColourNumerals()
        {
            for (int k = 0; k < _posters.Count; k++) SetOutline(_numOf[_posters[k]], Focused && k >= Theme.NumeralNear ? Theme.NumeralOutlineFar : Theme.NumeralOutline);
        }

        void BindFocusNumeral()
        {
            bool show = Top10 && Focused && Col < Count;
            if (!show) { _focusNum.Hide(); return; }
            _focusNum.Text = (Col + 1).ToString();
            SetOutline(_focusNum, Theme.NumeralOutline);
            _focusNum.PositionX = Top10CardX - Theme.NumeralLeftOfCard - (_focusNum.Text.Length > 1 ? Theme.NumeralTenExtra : 0);
            _focusNum.Show();
        }

        void BindPoster(int slot, int item)
        {
            var v = _posters[slot];
            var num = _numOf[v];
            if (item < 0 || item >= Count) { v.Hide(); num.Hide(); return; }
            v.Show();
            if (Top10 && item < Theme.Top10Max) { num.Text = (item + 1).ToString(); num.Show(); } else num.Hide();
            UiKit.ShowImage(v, _svc.Images, _svc.ImagePath(Metas[item].Poster), Theme.PosterW, Theme.PosterH, FittingModeType.ScaleToFill, ImagePriority.Normal,
                Focused ? Theme.Opaque : Theme.PeekOpacity); // the helper owns the poster's opacity
            var b = _bars[v];
            float pr = Prog(item);
            if (pr < 0f) { b[0].Hide(); b[1].Hide(); }
            else { b[0].Show(); b[1].Show(); b[1].Size = new Size((int)(Theme.PosterW * pr), Theme.ProgressBarH); }
        }

        /// <summary>True when the row has its metas and every poster shown on screen has settled (loaded or failed).</summary>
        public bool PostersSettled()
        {
            if (Row < 0 || Metas == null) return false;
            foreach (var p in _posters)
                if (p.Visibility && p.PositionX < 1920 && !UiKit.Settled(p)) return false;
            return true;
        }

        /// <summary>Lays the row out as focused (card, bold white title, posters after the card) or as peek (dim title and posters).</summary>
        public void Layout(bool focused)
        {
            Focused = focused;
            _title.Text = Title ?? "";
            _title.TextColor = UiKit.Rgb(focused ? Theme.TextPrimary : Theme.NextRowTitleColor);
            for (int k = 0; k < Theme.PosterViews; k++)
            {
                var p = _posters[k];
                p.Position = new Position(focused ? BaseX(k) : (Top10 ? Top10CardX : Theme.PeekPosterX) + k * PosterPitch, focused ? Theme.PosterY : Theme.PeekPosterY);
                BindPoster(k, (focused ? Col + 1 : Col) + k);
                _numOf[p].PositionY = (focused ? Theme.PosterY : Theme.PeekPosterY) - Theme.PosterY + Theme.NumeralTop - Theme.NumeralCapInset;
                _numOf[p].PositionX = NumX(_numOf[p], p.PositionX);
            }
            ColourNumerals();
            BindFocusNumeral();
            _focusNum.PositionY = Theme.NumeralTop - Theme.NumeralCapInset;
            _frame.PositionX = Theme.FocusedCard[0] + (Top10 ? Theme.Top10CardShift : 0);
            _metas[0].Root.PositionX = _metas[1].Root.PositionX = _syns[0].Root.PositionX = _syns[1].Root.PositionX = Top10 ? Theme.Top10CardShift - 1 : 0; // S-HOME-TOP10: text at card x + 7 (row: + 8)
            if (!focused)
            {
                _frame.Hide();
                _metaFade.ClearAll();
                _synFade.ClearAll();
                return;
            }
            _frame.Show();
            bool has = Col < Count;
            if (has)
            {
                var m = Metas[Col];
                _cardFade.Set(i => _cards[i].Bind(_svc, m, Prog(Col)));
                _metaFade.Set(i => _metas[i].Bind(m));
                _synFade.Set(i => _syns[i].Bind(m));
                _status.Hide();
            }
            else
            {
                _cardFade.ClearAll();
                _metaFade.ClearAll();
                _synFade.ClearAll();
                _status.Text = StatusText ?? "";
                _status.Show();
                _status.RaiseToTop();
            }
        }

        /// <summary>This row just became the focused one (Layout(true) done): its card image fades in.</summary>
        public void FadeCardIn(List<Tween> tweens, int delayMs, int durMs, float[] curve)
        {
            if (Col < Count) _cardFade.FadeFront(tweens, delayMs, durMs, curve);
        }

        /// <summary>Same, for the meta line layer.</summary>
        public void FadeMetaIn(List<Tween> tweens, int delayMs, int durMs, float[] curve)
        {
            if (Col < Count) _metaFade.FadeFront(tweens, delayMs, durMs, curve);
        }

        /// <summary>Same, for the synopsis layer.</summary>
        public void FadeSynopsisIn(List<Tween> tweens, int delayMs, int durMs, float[] curve)
        {
            if (Col < Count) _synFade.FadeFront(tweens, delayMs, durMs, curve);
        }

        /// <summary>
        /// Moves the focus one column (the caller already moved its focus model and set Col): the card image and the text
        /// crossfade, the posters slide one pitch, with the X-ROW-FOCUS-MOVE timings and curves (Theme Motion).
        /// </summary>
        public void Step(bool right, List<Tween> tweens)
        {
            var m = Metas[Col];
            BindFocusNumeral();
            _cardFade.Cross(i => _cards[i].Bind(_svc, m, Prog(Col)), tweens,
                Theme.RowFocusMoveCardFadeDelayMs, Theme.RowFocusMoveCardFadeMs, Theme.RowFocusMoveCardFadeCurve);
            // title art: its own fade on the new card layer (TitleArtFade), inside the card's crossfade
            _cards[_cardFade.Back].FadeArt(tweens, Theme.RowFocusMoveTitleArtFadeDelayMs, Theme.RowFocusMoveTitleArtFadeMs, Theme.RowFocusMoveTitleArtFadeCurve);
            // meta line: fades and slides in from the right (MetaSlide); synopsis: its own fade
            var meta = _metas[_metaFade.Back].Root;
            float mx = meta.PositionX;
            _metaFade.Cross(i => _metas[i].Bind(m), tweens,
                Theme.RowFocusMoveMetaFadeDelayMs, Theme.RowFocusMoveMetaFadeMs, Theme.RowFocusMoveMetaFadeCurve);
            meta.PositionX = mx + Theme.RowFocusMoveMetaSlideDx;
            tweens.Add(new Tween(a => Tween.To(a, meta, "PositionX", mx, Theme.RowFocusMoveMetaSlideDelayMs, Theme.RowFocusMoveMetaSlideMs, Theme.RowFocusMoveMetaSlideCurve),
                () => meta.PositionX = mx));
            _synFade.Cross(i => _syns[i].Bind(m), tweens,
                Theme.RowFocusMoveSynopsisFadeDelayMs, Theme.RowFocusMoveSynopsisFadeMs, Theme.RowFocusMoveSynopsisFadeCurve);
            if (!right)
            {
                // the poster leaving on the right is reused for the item the focus just left; it slides in from under the card
                var v = _posters[Theme.PosterViews - 1];
                _posters.RemoveAt(Theme.PosterViews - 1);
                _posters.Insert(0, v);
                BindPoster(0, Col + 1);
                SetX(v, BaseX(0) - PosterPitch);
            }
            var ps = _posters.ToArray();
            tweens.Add(new Tween(a =>
            {
                for (int k = 0; k < ps.Length; k++)
                {
                    float x = right ? BaseX(k) - PosterPitch : BaseX(k);
                    Tween.To(a, ps[k], "PositionX", x, Theme.RowFocusMoveStripSlideDelayMs, Theme.RowFocusMoveStripSlideMs, Theme.RowFocusMoveStripSlideCurve);
                    Tween.To(a, _numOf[ps[k]], "PositionX", NumX(_numOf[ps[k]], x), Theme.RowFocusMoveStripSlideDelayMs, Theme.RowFocusMoveStripSlideMs, Theme.RowFocusMoveStripSlideCurve);
                }
            }, () =>
            {
                if (right)
                {
                    var first = _posters[0];
                    _posters.RemoveAt(0);
                    _posters.Add(first);
                    BindPoster(Theme.PosterViews - 1, Col + Theme.PosterViews);
                }
                for (int k = 0; k < _posters.Count; k++) SetX(_posters[k], BaseX(k));
                ColourNumerals();
            }));
        }
    }
}
