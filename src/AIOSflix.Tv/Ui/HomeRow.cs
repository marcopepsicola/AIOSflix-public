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
            Root.Add(_logo);
            _title = UiKit.PxLabel("", Theme.CardTitleSize, Theme.TextPrimary, artX, artBottom - Theme.CardTitleH, Theme.CardTitleW, Theme.CardTitleH, false, true);
            _title.VerticalAlignment = VerticalAlignment.Bottom;
            _title.Ellipsis = true;
            Root.Add(_title);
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

        /// <summary>progress 0..1 draws the red bar along the card bottom; negative hides it.</summary>
        public void Bind(AppServices svc, MetaPreview m, float progress = -1f)
        {
            if (progress < 0f) { _barTrack.Hide(); _bar.Hide(); }
            else { _barTrack.Show(); _bar.Show(); _bar.Size = new Size((int)(_w * progress), Theme.ProgressBarH); }
            UiKit.SetImage(_img, svc.ImagePath(string.IsNullOrEmpty(m.Background) ? m.Poster : m.Background), _w, _h);
            if (string.IsNullOrEmpty(m.Logo)) { _title.Text = m.Name ?? ""; _title.Show(); _logo.Hide(); }
            else { UiKit.SetFitImage(_logo, svc.ImagePath(m.Logo), Theme.TitleArtW, Theme.TitleArtH); _logo.Show(); _title.Hide(); }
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

    /// <summary>Meta line and synopsis of the focused item. Two of these crossfade.</summary>
    internal sealed class TextLayer
    {
        public readonly View Root = new View();
        readonly TextLabel _meta, _syn;

        public TextLayer()
        {
            var s = Theme.Synopsis;
            _meta = UiKit.PxLabel("", Theme.MetaSize, Theme.TextPrimary, s[0], Theme.MetaY, s[2], s[1] - Theme.MetaY);
            _syn = UiKit.PxLabel("", Theme.SynopsisSize, Theme.SynopsisText, s[0], s[1], s[2], s[3]);
            _syn.MultiLine = true;
            _syn.LineWrapMode = LineWrapMode.Word;
            _syn.Ellipsis = true;
            Root.Add(_meta);
            Root.Add(_syn);
        }

        public void Bind(MetaPreview m)
        {
            _meta.Text = HomeText.MetaLine(m);
            _syn.Text = m.Description ?? "";
        }
    }

    /// <summary>
    /// Billboard (S-HOME-BILLBOARD): backdrop in a rounded frame, title art (Logo) else the title as styled text, meta line,
    /// synopsis, Play and More Info pills. It covers y 0..BillboardH over the rows; the screen binds one item and the focused pill.
    /// </summary>
    internal sealed class Billboard
    {
        public readonly View Root;
        readonly AppServices _svc;
        readonly ImageView _back, _logo;
        readonly TextLabel _name, _meta, _syn;
        readonly View[] _ring = new View[2];

        public Billboard(AppServices svc)
        {
            _svc = svc;
            Root = new View { BackgroundColor = UiKit.Rgb(Theme.BillboardBgBottom), Size = new Size(1920, Theme.BillboardH) };
            int th = Theme.BillboardTintH / Theme.BillboardTintStrips;
            int top = Theme.BillboardBgTop;
            for (int i = 0; i < Theme.BillboardTintStrips; i++)
                Root.Add(new View
                {
                    BackgroundColor = new Color(((top >> 16) & 0xFF) / 255f, ((top >> 8) & 0xFF) / 255f, (top & 0xFF) / 255f, (Theme.BillboardTintStrips - i) / (float)Theme.BillboardTintStrips),
                    Position = new Position(0, i * th), Size = new Size(1920, th),
                });
            var f = Theme.BillboardFrame;
            Root.Add(new View { BackgroundColor = UiKit.Rgb(Theme.BillboardFrameBorder), Position = new Position(f[0], f[1]), Size = new Size(f[2], f[3]), CornerRadius = Theme.BillboardRadius });
            _back = new ImageView { Position = new Position(f[0] + 1, f[1] + 1), Size = new Size(f[2] - 2, f[3] - 2), CornerRadius = Theme.BillboardRadius - 1 };
            Root.Add(_back);
            int sw = Theme.BillboardShadeW / Theme.BillboardShadeStrips;
            for (int i = 0; i < Theme.BillboardShadeStrips; i++)
                Root.Add(new View
                {
                    BackgroundColor = new Color(0f, 0f, 0f, Theme.BillboardShadeMax * (Theme.BillboardShadeStrips - i) / Theme.BillboardShadeStrips),
                    Position = new Position(f[0] + 1 + i * sw, f[1] + Theme.BillboardRadius), Size = new Size(sw, f[3] - 2 * Theme.BillboardRadius),
                });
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
            Root.Add(_logo);
            Root.Add(_name);
            Root.Add(_meta);
            Root.Add(_syn);
            Pill(0, Theme.BillboardPlay, Theme.BillboardPlayFill);
            Pill(1, Theme.BillboardMore, Theme.BillboardMoreFill);
            var pi = Theme.BillboardPlayIcon;
            Label("\u25B6", 24, Theme.BillboardPlayText, pi[0], Theme.BillboardPlay);
            Label("Play", Theme.BillboardButtonSize, Theme.BillboardPlayText, Theme.BillboardPlayLabel[0], Theme.BillboardPlay);
            Label("More Info", Theme.BillboardButtonSize, Theme.BillboardMoreText, Theme.BillboardMoreLabel[0], Theme.BillboardMore);
            SetFocus(-1);
        }

        void Pill(int i, int[] box, int fill)
        {
            int r = Theme.BillboardFocusRing;
            _ring[i] = new View { BackgroundColor = Color.White, Position = new Position(box[0] - r, box[1] - r), Size = new Size(box[2] + 2 * r, box[3] + 2 * r), CornerRadius = Theme.BillboardButtonRadius + r };
            Root.Add(_ring[i]);
            Root.Add(new View { BackgroundColor = UiKit.Rgb(fill), Position = new Position(box[0], box[1]), Size = new Size(box[2], box[3]), CornerRadius = Theme.BillboardButtonRadius });
        }

        void Label(string text, int size, int color, int x, int[] pill)
        {
            var l = UiKit.PxLabel(text, size, color, x, pill[1], pill[2], pill[3]);
            l.VerticalAlignment = VerticalAlignment.Center;
            Root.Add(l);
        }

        /// <summary>0 = Play, 1 = More Info get the white ring; -1 none.</summary>
        public void SetFocus(int pill)
        {
            for (int i = 0; i < _ring.Length; i++)
                if (i == pill) _ring[i].Show(); else _ring[i].Hide();
        }

        public void Bind(MetaPreview m)
        {
            var f = Theme.BillboardFrame;
            UiKit.SetImage(_back, _svc.ImagePath(string.IsNullOrEmpty(m.Background) ? m.Poster : m.Background), f[2] - 2, f[3] - 2);
            if (string.IsNullOrEmpty(m.Logo)) { _name.Text = m.Name ?? ""; _name.Show(); _logo.Hide(); }
            else { SetLogo(_svc.ImagePath(m.Logo)); _logo.Show(); _name.Hide(); }
            _meta.Text = HomeText.MetaLine(m);
            _syn.Text = m.Description ?? "";
        }

        /// <summary>Title art keeps its aspect inside the title box (UiKit.SetImage would crop it to fill).</summary>
        void SetLogo(string url)
        {
            if (_logo.Name == url) return;
            _logo.Name = url;
            var t = Theme.BillboardTitle;
            var map = new PropertyMap();
            map.Add(Visual.Property.Type, new PropertyValue((int)Visual.Type.Image));
            map.Add(ImageVisualProperty.URL, new PropertyValue(url));
            map.Add(ImageVisualProperty.DesiredWidth, new PropertyValue(t[2]));
            map.Add(ImageVisualProperty.DesiredHeight, new PropertyValue(t[3]));
            map.Add(ImageVisualProperty.FittingMode, new PropertyValue((int)FittingModeType.ShrinkToFit));
            map.Add(ImageVisualProperty.SynchronousLoading, new PropertyValue(false));
            _logo.Image = map;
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
        readonly TextLayer[] _texts = { new TextLayer(), new TextLayer() };
        readonly Fader _cardFade, _textFade;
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
            Root.Add(_texts[0].Root);
            Root.Add(_texts[1].Root);
            _cardFade = new Fader(_cards[0].Root, _cards[1].Root);
            _textFade = new Fader(_texts[0].Root, _texts[1].Root);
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
            UiKit.SetImage(v, _svc.ImagePath(Metas[item].Poster), Theme.PosterW, Theme.PosterH);
            var b = _bars[v];
            float pr = Prog(item);
            if (pr < 0f) { b[0].Hide(); b[1].Hide(); }
            else { b[0].Show(); b[1].Show(); b[1].Size = new Size((int)(Theme.PosterW * pr), Theme.ProgressBarH); }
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
                p.Opacity = focused ? Theme.Opaque : Theme.PeekOpacity;
                p.Position = new Position(focused ? BaseX(k) : (Top10 ? Top10CardX : Theme.PeekPosterX) + k * PosterPitch, focused ? Theme.PosterY : Theme.PeekPosterY);
                BindPoster(k, (focused ? Col + 1 : Col) + k);
                _numOf[p].PositionY = (focused ? Theme.PosterY : Theme.PeekPosterY) - Theme.PosterY + Theme.NumeralTop - Theme.NumeralCapInset;
                _numOf[p].PositionX = NumX(_numOf[p], p.PositionX);
            }
            ColourNumerals();
            BindFocusNumeral();
            _focusNum.PositionY = Theme.NumeralTop - Theme.NumeralCapInset;
            _frame.PositionX = Theme.FocusedCard[0] + (Top10 ? Theme.Top10CardShift : 0);
            _texts[0].Root.PositionX = _texts[1].Root.PositionX = Top10 ? Theme.Top10CardShift - 1 : 0; // S-HOME-TOP10: text at card x + 7 (row: + 8)
            if (!focused)
            {
                _frame.Hide();
                _textFade.ClearAll();
                return;
            }
            _frame.Show();
            bool has = Col < Count;
            if (has)
            {
                var m = Metas[Col];
                _cardFade.Set(i => _cards[i].Bind(_svc, m, Prog(Col)));
                _textFade.Set(i => _texts[i].Bind(m));
                _status.Hide();
            }
            else
            {
                _cardFade.ClearAll();
                _textFade.ClearAll();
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

        /// <summary>Same, for the meta line + synopsis layer.</summary>
        public void FadeTextIn(List<Tween> tweens, int delayMs, int durMs, float[] curve)
        {
            if (Col < Count) _textFade.FadeFront(tweens, delayMs, durMs, curve);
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
            // meta line and synopsis are one layer: it fades with the meta timings (synopsis differs by < 10 ms; spec has them apart)
            _textFade.Cross(i => _texts[i].Bind(m), tweens,
                Theme.RowFocusMoveMetaFadeDelayMs, Theme.RowFocusMoveMetaFadeMs, Theme.RowFocusMoveMetaFadeCurve);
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
