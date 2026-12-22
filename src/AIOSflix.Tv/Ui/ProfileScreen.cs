using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AIOSflix.Core.Auth;
using AIOSflix.Core.Data;
using AIOSflix.Core.Focus;
using AIOSflix.Core.Playback;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;

namespace AIOSflix.Tv.Ui
{
    /// <summary>
    /// "Choose a Profile": vertical avatar column (focused one enlarged with a white ring and its name to the right),
    /// scrolled to keep the focus visible, and the featured title of the focused profile on the right.
    /// Data from IDataSource (live or demo); an empty list falls back to the signed-in config + "Add profile".
    /// </summary>
    public class ProfileScreen : Screen
    {
        public override string SpecId => "S-PICKER";

        /// <summary>X-PICKER-TO-HOME: the picker fades out over the Home it opens (PickerFadeOut).</summary>
        public override bool CrossFadeTo(Screen next) { return next is HomeScreen; }

        sealed class Feature { public string Title, Genres, Image; }

        readonly AppServices _svc;
        readonly VerticalList _focus = new VerticalList(0);
        readonly List<View> _frames = new List<View>();   // white ring = frame, avatar inset by the ring width
        readonly List<View> _images = new List<View>();
        readonly Dictionary<int, OpenedProfile> _opened = new Dictionary<int, OpenedProfile>();
        readonly Dictionary<int, Feature> _features = new Dictionary<int, Feature>();
        readonly TextLabel _name, _status, _featTitle, _featGenres, _featTag, _featWatch;
        readonly ImageView _backdrop;
        readonly Tizen.NUI.Timer _debounce;
        IReadOnlyList<ProfileTile> _tiles = new List<ProfileTile>();
        bool _busy, _needSignIn;
        int _pending = -1;
        readonly List<Tween> _tweens = new List<Tween>();

        public ProfileScreen(AppServices svc)
        {
            _svc = svc;
            Root = new View { BackgroundColor = UiKit.Rgb(Theme.PickerBg), Size = new Size(1920, 1080) };
            var bd = Theme.PickerBackdrop;
            _backdrop = new ImageView { Position = new Position(bd[0], bd[1]), Size = new Size(bd[2], bd[3]) };
            _backdrop.Hide();
            Root.Add(_backdrop);
            // Left fade: opaque PickerFadeColour left of PickerFadeStartX, then strips of falling alpha to PickerFadeEndX (no gradient asset in API 8 views).
            var fl = Theme.PickerFadeLeft;
            Root.Add(new View { BackgroundColor = UiKit.Rgb(Theme.PickerFadeColour), Position = new Position(0, 0), Size = new Size(fl[0], fl[3]) });
            for (int i = 0; i < Theme.PickerGradientStrips; i++)
            {
                var c = Fade(1f - (i + 0.5f) / Theme.PickerGradientStrips);
                Root.Add(new View { BackgroundColor = c, Position = new Position(fl[0] + i * Theme.PickerGradientStripW, fl[1]), Size = new Size(Theme.PickerGradientStripW, fl[3]) });
            }
            // Bottom fade: strips of rising alpha from PickerBottomFadeStartY to PickerBottomFadeEndY, opaque below.
            var fb = Theme.PickerFadeBottom;
            for (int i = 0; i < Theme.PickerBottomStrips; i++)
            {
                var c = Fade((i + 0.5f) / Theme.PickerBottomStrips);
                Root.Add(new View { BackgroundColor = c, Position = new Position(fb[0], Theme.PickerBottomFadeStartY + i * Theme.PickerBottomStripH), Size = new Size(fb[2], Theme.PickerBottomStripH) });
            }
            Root.Add(new View { BackgroundColor = UiKit.Rgb(Theme.PickerFadeColour), Position = new Position(fb[0], Theme.PickerBottomFadeEndY), Size = new Size(fb[2], fb[1] + fb[3] - Theme.PickerBottomFadeEndY) });
            var wm = Theme.PickerWordmark;
            Root.Add(new ImageView { ResourceUrl = _svc.ImagePath("res/ui/wordmark.png"), Position = new Position(wm[0], wm[1]), Size = new Size(wm[2], wm[3]) });
            var hd = Theme.PickerHeading;   // centred on the box, label wider than the text
            Root.Add(UiKit.PxLabel("Choose a Profile", Theme.PickerHeadingSize, Theme.PickerHeadingText, hd[0] + hd[2] / 2 - 200, hd[1] + hd[3] / 2 - 20, 400, 40, UiKit.Weight.Medium, true));
            _name = UiKit.PxLabel("", Theme.PickerNameSize, Theme.PickerNameText, Theme.PickerName[0], 0, 600, 70, false, true);
            _name.VerticalAlignment = VerticalAlignment.Center;
            Root.Add(_name);
            _featTag = RightLabel("SERIES", Theme.PickerFeatureTagSize, Theme.PickerGenresText, Theme.PickerFeatureTag, Theme.PickerFeatureRight, false);
            _featTitle = RightLabel("", Theme.PickerFeatureTitleSize, Theme.PickerTitleText, Theme.PickerFeatureTitle, Theme.PickerFeatureRight, true);
            _featGenres = RightLabel("", Theme.PickerGenresSize, Theme.PickerGenresText, Theme.PickerFeatureGenres, Theme.PickerFeatureRight, false);
            _featWatch = RightLabel("Watch Now", Theme.PickerWatchSize, Theme.PickerWatchText, Theme.PickerFeatureWatch, Theme.PickerFeatureRight - 3, true);
            Root.Add(_featTag);
            Root.Add(_featTitle);
            Root.Add(_featGenres);
            Root.Add(_featWatch);
            var st = Theme.PickerStatus;
            _status = UiKit.Label("", 18, Theme.TextSecondary, st[0], st[1], st[2], st[3]);
            Root.Add(_status);

            _debounce = new Tizen.NUI.Timer(450); // waits for focus to rest before fetching a profile's featured title
            _debounce.Tick += (s, e) => { LoadFeature(_pending); return false; };
            Load();
        }

        static Color Fade(float alpha)
        {
            int k = Theme.PickerFadeColour;
            return new Color(((k >> 16) & 0xFF) / 255f, ((k >> 8) & 0xFF) / 255f, (k & 0xFF) / 255f, alpha);
        }

        /// <summary>Right-aligned label whose text ends at x = right, vertically centred on the spec box (widened leftwards so long text fits).</summary>
        static TextLabel RightLabel(string text, float px, int color, int[] box, int right, bool bold)
        {
            int w = 600, h = 80;
            var t = UiKit.PxLabel(text, px, color, right - w, box[1] + box[3] / 2 - h / 2, w, h, false, bold);
            t.HorizontalAlignment = HorizontalAlignment.End;
            t.VerticalAlignment = VerticalAlignment.Center;
            return t;
        }

        void SetStatus(string text, bool error)
        {
            _status.Text = text ?? "";
            _status.TextColor = UiKit.Rgb(error ? Theme.ErrorText : Theme.TextSecondary);
        }

        async void Load()
        {
            _busy = true;
            _needSignIn = false;
            SetStatus("Loading profiles...", false);
            try
            {
                var list = await _svc.Data.GetProfilesAsync(CancellationToken.None);
                _tiles = ProfileListBuilder.Build(list, _svc.Store.Get(StoreKeys.Uuid));
                SetStatus("", false);
            }
            catch (Exception ex)
            {
                _tiles = new List<ProfileTile>();
                _needSignIn = !_svc.Demo;
                SetStatus(AppServices.Message(ex) + (_needSignIn ? " Press OK to sign in again." : ""), true);
            }
            _busy = false;
            Rebuild();
        }

        void Rebuild()
        {
            foreach (var f in _frames) { Root.Remove(f); f.Dispose(); }
            _frames.Clear();
            _images.Clear();
            _opened.Clear();
            _features.Clear();
            for (int i = 0; i < _tiles.Count; i++)
            {
                var frame = new View();
                View img;
                if (_tiles[i].Kind == TileKind.AddProfile)
                {
                    img = new View { BackgroundColor = UiKit.Rgb(Theme.KeyFill) };
                    var plus = UiKit.Label("+", 40, Theme.TextPrimary, 0, 0, 10, 10, true);
                    plus.WidthResizePolicy = ResizePolicyType.FillToParent;   // follows the tile when it is enlarged
                    plus.HeightResizePolicy = ResizePolicyType.FillToParent;
                    img.Add(plus);
                }
                else img = new ImageView { ResourceUrl = _svc.Avatar(i) };
                frame.Add(img);
                Root.Add(frame);
                _frames.Add(frame);
                _images.Add(img);
            }
            _focus.SetCount(_tiles.Count);
            Layout(false);
            RequestFeature();
        }

        void CompleteAll()
        {
            var list = _tweens.ToArray();
            _tweens.Clear();
            foreach (var t in list) t.Complete();
        }

        /// <summary>Places the column for the current focus. animate: the avatars and the name move to their places instead of jumping
        /// (no picker focus spec in video; borrows X-ROW-TO-ROW.RowScroll), a key mid-move completes it (C0003).</summary>
        void Layout(bool animate)
        {
            CompleteAll();
            var setups = new List<Action<Animation>>();
            var finals = new List<Action>();
            // x / y / size of v: set now, or animated and set exactly at the end
            Action<View, int, int, int, int> place = (v, px, py, pw, ph) =>
            {
                if (!animate) { v.Position = new Position(px, py); v.Size = new Size(pw, ph); return; }
                setups.Add(a =>
                {
                    Tween.To(a, v, "PositionX", px, Theme.RowToRowRowScrollDelayMs, Theme.RowToRowRowScrollMs, Theme.RowToRowRowScrollCurve);
                    Tween.To(a, v, "PositionY", py, Theme.RowToRowRowScrollDelayMs, Theme.RowToRowRowScrollMs, Theme.RowToRowRowScrollCurve);
                    Tween.To(a, v, "SizeWidth", pw, Theme.RowToRowRowScrollDelayMs, Theme.RowToRowRowScrollMs, Theme.RowToRowRowScrollCurve);
                    Tween.To(a, v, "SizeHeight", ph, Theme.RowToRowRowScrollDelayMs, Theme.RowToRowRowScrollMs, Theme.RowToRowRowScrollCurve);
                });
                finals.Add(() => { v.Position = new Position(px, py); v.Size = new Size(pw, ph); });
            };
            int n = _frames.Count;
            if (n == 0) { _name.Text = ""; ShowFeature(null); return; }
            var tops = new int[n];
            var sizes = new int[n];
            int y = Theme.PickerFirstY;
            for (int i = 0; i < n; i++)
            {
                bool f = i == _focus.Index;
                sizes[i] = f ? Theme.PickerFocusedAvatar[2] : Theme.PickerAvatarSize;
                tops[i] = y;
                y += sizes[i] + (f ? Theme.PickerFocusGap : Theme.PickerPitch - Theme.PickerAvatarSize);
            }
            int scroll = Math.Max(0, tops[_focus.Index] + sizes[_focus.Index] - Theme.PickerViewportBottom);
            for (int i = 0; i < n; i++)
            {
                bool f = i == _focus.Index;
                int s = sizes[i];
                int x = f ? Theme.PickerFocusedAvatar[0] : Theme.PickerAvatarX;
                int b = f ? Theme.PickerBorder : 0;
                int r = f ? Theme.PickerFocusedRadius : Theme.PickerRadius;
                _frames[i].CornerRadius = r;
                _images[i].CornerRadius = f ? r - b : r;
                int top = tops[i] - scroll;
                if (top < Theme.PickerFirstY - 10) _frames[i].Hide(); else _frames[i].Show();
                place(_frames[i], x, top, s, s);
                _frames[i].BackgroundColor = f ? Color.White : Color.Transparent;
                place(_images[i], b, b, s - 2 * b, s - 2 * b);
                if (f)
                {
                    int ny = top + s / 2 - 35;
                    _name.PositionX = Theme.PickerName[0];
                    if (animate)
                    {
                        setups.Add(a => Tween.To(a, _name, "PositionY", ny, Theme.RowToRowRowScrollDelayMs, Theme.RowToRowRowScrollMs, Theme.RowToRowRowScrollCurve));
                        finals.Add(() => _name.PositionY = ny);
                    }
                    else _name.PositionY = ny;
                }
            }
            if (setups.Count > 0) _tweens.Add(new Tween(a => { foreach (var st in setups) st(a); }, () => { foreach (var fi in finals) fi(); }));
            _name.Text = _tiles[_focus.Index].Name;
            Feature cached;
            ShowFeature(_features.TryGetValue(_focus.Index, out cached) ? cached : null);
        }

        void ShowFeature(Feature f)
        {
            _featTitle.Text = f?.Title ?? "";
            _featGenres.Text = f?.Genres ?? "";
            if (f != null) { _featTag.Show(); _featWatch.Show(); } else { _featTag.Hide(); _featWatch.Hide(); }
            if (f?.Image != null)
            {
                _backdrop.Show();
                UiKit.ShowImage(_backdrop, _svc.Images, f.Image, Theme.PickerBackdrop[2], Theme.PickerBackdrop[3], FittingModeType.ScaleToFill, ImagePriority.Normal, Theme.Opaque,
                    () => _backdrop.Hide()); // failed: no grey slab, the picker shows without a backdrop
            }
            else _backdrop.Hide();
        }

        void RequestFeature()
        {
            _debounce.Stop();
            if (_tiles.Count == 0 || _features.ContainsKey(_focus.Index) || _tiles[_focus.Index].Kind == TileKind.AddProfile) return;
            _pending = _focus.Index;
            _debounce.Start();
        }

        /// <summary>First item of the profile's first catalog (the plan's featured title). Failures leave the backdrop empty.</summary>
        async void LoadFeature(int i)
        {
            if (i < 0 || i >= _tiles.Count) return;
            try
            {
                var op = await OpenTile(i);
                var cats = await _svc.Data.GetCatalogsAsync(op, CancellationToken.None);
                if (cats.Count == 0) return;
                var metas = await _svc.Data.GetMetasAsync(op, cats[0], 0, CancellationToken.None);
                var m = metas.FirstOrDefault();
                if (m == null || i >= _tiles.Count) return;
                _features[i] = new Feature
                {
                    Title = m.Name,
                    Genres = m.Genres == null ? "" : string.Join(" \u2022 ", m.Genres.Take(3)),
                    Image = _svc.ImagePath(m.Background),
                };
                if (i == _focus.Index) ShowFeature(_features[i]); // not Layout(): that would cut a running focus move short
            }
            catch (Exception) { }
        }

        async System.Threading.Tasks.Task<OpenedProfile> OpenTile(int i)
        {
            OpenedProfile op;
            if (_opened.TryGetValue(i, out op)) return op;
            var tile = _tiles[i];
            if (tile.Kind == TileKind.SignedInConfig)
            {
                string enc = _svc.Store.Get(StoreKeys.EncryptedPassword);
                if (string.IsNullOrEmpty(enc))
                    throw new AioException(AioErrorKind.NotFound, "This config has no saved profile yet. Use Add profile with its password.");
                op = new OpenedProfile(tile.Profile.Uuid, enc);
            }
            else op = await _svc.Data.OpenAsync(tile.Profile, CancellationToken.None);
            _opened[i] = op;
            return op;
        }

        async void OpenSelected(int i)
        {
            _busy = true;
            SetStatus("Opening...", false);
            try
            {
                var op = await OpenTile(i);
                var cats = await _svc.Data.GetCatalogsAsync(op, CancellationToken.None);
                var watch = _svc.WatchFor(op);
                var resume = await Quiet(watch.ResumeAsync(op, WatchRowLimit, CancellationToken.None));
                var nextUp = await Quiet(watch.NextUpAsync(op, WatchRowLimit, CancellationToken.None));
                SetStatus("", false);
                _svc.Push(new HomeScreen(_svc, op, _tiles[i].Name, i, cats, resume, nextUp));
            }
            catch (Exception ex) { SetStatus(AppServices.Message(ex), true); }
            _busy = false;
        }

        const int WatchRowLimit = 12;

        /// <summary>Continue Watching / Next Up are optional: a failure just leaves the row out.</summary>
        static async System.Threading.Tasks.Task<IReadOnlyList<ResumeItem>> Quiet(System.Threading.Tasks.Task<IReadOnlyList<ResumeItem>> t)
        {
            try { return await t; }
            catch (Exception) { return new ResumeItem[0]; }
        }

        void Reload()
        {
            Load();
        }

        public override bool OnKey(KeyAction action)
        {
            if (_busy) return true;
            if (action == KeyAction.Select)
            {
                if (_needSignIn)
                {
                    _svc.Store.Remove(StoreKeys.Cookie);
                    _svc.Push(new SignInScreen(_svc));
                    return true;
                }
                if (_tiles.Count == 0) return false;
                var tile = _tiles[_focus.Index];
                if (tile.Kind == TileKind.AddProfile) _svc.Push(new AddProfileScreen(_svc, Reload));
                else OpenSelected(_focus.Index);
                return true;
            }
            Direction d;
            if (!KeyMap.TryDirection(action, out d)) return false;
            bool moved = _focus.Move(d);
            if (moved) { Layout(true); RequestFeature(); }
            return moved;
        }
    }
}
