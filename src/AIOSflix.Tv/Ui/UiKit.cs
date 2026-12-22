using System;
using System.Runtime.CompilerServices;
using AIOSflix.Core.Data;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;

namespace AIOSflix.Tv.Ui
{
    /// <summary>Small view helpers shared by screens.</summary>
    internal static class UiKit
    {
        public const string Family = "Inter"; // bundled in res/fonts, registered in App.Build

        public static Color Rgb(int c) { return new Color(((c >> 16) & 0xFF) / 255f, ((c >> 8) & 0xFF) / 255f, (c & 0xFF) / 255f, 1f); }

        public static TextLabel Label(string text, float pointSize, int color, int x, int y, int w, int h, bool center = false)
        {
            var t = new TextLabel
            {
                Text = text, TextColor = Rgb(color), PointSize = pointSize, FontFamily = Family,
                Position = new Position(x, y), Size = new Size(w, h),
            };
            if (center)
            {
                t.HorizontalAlignment = HorizontalAlignment.Center;
                t.VerticalAlignment = VerticalAlignment.Center;
            }
            return t;
        }

        public enum Weight { Regular, Medium, Bold }

        /// <summary>Label sized in text pixels (Theme sizes), not PointSize.</summary>
        public static TextLabel PxLabel(string text, float pixelSize, int color, int x, int y, int w, int h, bool center = false, bool bold = false)
        {
            return PxLabel(text, pixelSize, color, x, y, w, h, bold ? Weight.Bold : Weight.Regular, center);
        }

        /// <summary>Same, with a weight: Medium and Bold set the FontStyle map weight (Inter-Medium.ttf is family Inter, style Medium).</summary>
        public static TextLabel PxLabel(string text, float pixelSize, int color, int x, int y, int w, int h, Weight weight, bool center = false)
        {
            var t = new TextLabel
            {
                Text = text, TextColor = Rgb(color), PixelSize = pixelSize, FontFamily = Family,
                Position = new Position(x, y), Size = new Size(w, h),
            };
            if (weight != Weight.Regular)
            {
                var style = new PropertyMap();
                style.Add("weight", new PropertyValue(weight == Weight.Medium ? "medium" : "bold"));
                t.FontStyle = style;
            }
            if (center)
            {
                t.HorizontalAlignment = HorizontalAlignment.Center;
                t.VerticalAlignment = VerticalAlignment.Center;
            }
            return t;
        }

        sealed class ImgSlot
        {
            public string Key;          // url|w|h|fit of what the view shows or waits for
            public ImageTicket Ticket;  // the download of a remote url, cancelled when the view moves on
            public float Target;        // opacity the view ends at
            public bool Pending;        // waiting for the download or for ResourceReady: the view stays at 0
            public Animation Fade;      // the running fade-in
            public Action Failed;       // the download failed (latest caller's)
        }

        static readonly ConditionalWeakTable<ImageView, ImgSlot> Slots = new ConditionalWeakTable<ImageView, ImgSlot>();

        /// <summary>
        /// The only way an image is set on an ImageView, and the only writer of that view's Opacity. A remote url comes from the file cache as a
        /// local path (a miss shows nothing, never the art of the item the slot showed before, and loads when the file arrives); res/ files and
        /// the avatar apply directly. Decoded at w x h (display size) without blocking; never ImageView.DesiredWidth/Height (DivideByZero on API 8,
        /// C0001). Map: SamplingMode BoxThenLinear (the default Box may decode up to 2x per side of the target: wasted memory and decode time),
        /// LoadPolicy Attached (decode when the view is on the stage, not while it waits off screen), ReleasePolicy Destroyed (a recycled slot keeps
        /// its pixels until its view dies: no re-decode when a row comes back). The pending image waits at Opacity 0 and fades in over
        /// Theme.ImageFadeInMs when ResourceReady fires (no fade when it is ready at once). Null url clears the image; fill images keep the grey
        /// KeyFill background as placeholder. Same key again keeps what is there and only updates the target opacity and failed.
        /// </summary>
        public static void ShowImage(ImageView v, ImageFileCache cache, string url, int w, int h, FittingModeType fit, ImagePriority pri, float opacity, Action failed = null)
        {
            if (fit == FittingModeType.ScaleToFill) v.BackgroundColor = Rgb(Theme.KeyFill);
            ImgSlot s;
            if (!Slots.TryGetValue(v, out s))
            {
                var made = new ImgSlot();
                s = made;
                Slots.Add(v, made);
                v.ResourceReady += (o, e) => OnReady(v, made);
            }
            s.Target = opacity;
            s.Failed = failed;
            string key = url == null ? "" : url + "|" + w + "|" + h + "|" + (int)fit;
            if (s.Key == key)
            {
                if (s.Pending) return;
                StopFade(s);
                v.Opacity = opacity;
                return;
            }
            s.Key = key;
            if (s.Ticket != null) { s.Ticket.Cancel(); s.Ticket = null; }
            s.Pending = false;
            StopFade(s);
            if (url == null) { v.ResourceUrl = ""; v.Opacity = opacity; return; }
            bool remote = url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            if (!remote) { Apply(v, s, url, w, h, fit); s.Pending = false; v.Opacity = opacity; return; }
            string path;
            if (cache.TryGet(url, out path)) { Apply(v, s, path, w, h, fit); return; }
            v.ResourceUrl = "";
            v.Opacity = 0;
            s.Pending = true;
            s.Ticket = cache.Request(url, pri, p =>
            {
                if (s.Key != key) return;
                if (p == null) { s.Pending = false; v.Opacity = s.Target; if (s.Failed != null) s.Failed(); }
                else Apply(v, s, p, w, h, fit);
            });
        }

        /// <summary>Sets the map with a plain absolute path as URL (file:// only if the TV refuses it: unverified); the view waits at 0 for ResourceReady.</summary>
        static void Apply(ImageView v, ImgSlot s, string path, int w, int h, FittingModeType fit)
        {
            var map = new PropertyMap();
            map.Add(Visual.Property.Type, new PropertyValue((int)Visual.Type.Image));
            map.Add(ImageVisualProperty.URL, new PropertyValue(path));
            map.Add(ImageVisualProperty.DesiredWidth, new PropertyValue(w));
            map.Add(ImageVisualProperty.DesiredHeight, new PropertyValue(h));
            map.Add(ImageVisualProperty.FittingMode, new PropertyValue((int)fit));
            map.Add(ImageVisualProperty.SamplingMode, new PropertyValue((int)SamplingModeType.BoxThenLinear));
            map.Add(ImageVisualProperty.LoadPolicy, new PropertyValue((int)LoadPolicyType.Attached));
            map.Add(ImageVisualProperty.ReleasePolicy, new PropertyValue((int)ReleasePolicyType.Destroyed));
            map.Add(ImageVisualProperty.SynchronousLoading, new PropertyValue(false));
            s.Pending = true;
            v.Opacity = 0;
            v.Image = map;
            if (v.IsResourceReady()) { s.Pending = false; v.Opacity = s.Target; }
        }

        /// <summary>True when the view is not waiting for a download or for ResourceReady (loaded, failed, or cleared).</summary>
        public static bool Settled(ImageView v)
        {
            ImgSlot s;
            return !Slots.TryGetValue(v, out s) || !s.Pending;
        }

        static void OnReady(ImageView v, ImgSlot s)
        {
            if (!s.Pending) return;
            s.Pending = false;
            StopFade(s);
            var a = new Animation(Theme.ImageFadeInMs);
            a.AnimateTo(v, "Opacity", s.Target, new AlphaFunction(AlphaFunction.BuiltinFunctions.EaseOut));
            a.Finished += (o, e) => { if (s.Fade == a) { s.Fade = null; v.Opacity = s.Target; } };
            s.Fade = a;
            a.Play();
        }

        static void StopFade(ImgSlot s)
        {
            var a = s.Fade;
            if (a == null) return;
            s.Fade = null;
            a.Stop();
        }
    }
}
