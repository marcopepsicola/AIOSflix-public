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

        /// <summary>Label sized in text pixels (Theme sizes), not PointSize.</summary>
        public static TextLabel PxLabel(string text, float pixelSize, int color, int x, int y, int w, int h, bool center = false, bool bold = false)
        {
            var t = new TextLabel
            {
                Text = text, TextColor = Rgb(color), PixelSize = pixelSize, FontFamily = Family,
                Position = new Position(x, y), Size = new Size(w, h),
            };
            if (bold)
            {
                var style = new PropertyMap();
                style.Add("weight", new PropertyValue("bold"));
                t.FontStyle = style;
            }
            if (center)
            {
                t.HorizontalAlignment = HorizontalAlignment.Center;
                t.VerticalAlignment = VerticalAlignment.Center;
            }
            return t;
        }

        /// <summary>Loads url (title art) keeping its aspect inside w x h; skips a reload of the same url.</summary>
        public static void SetFitImage(ImageView v, string url, int w, int h)
        {
            if (v.Name == url) return;
            v.Name = url;
            var map = new PropertyMap();
            map.Add(Visual.Property.Type, new PropertyValue((int)Visual.Type.Image));
            map.Add(ImageVisualProperty.URL, new PropertyValue(url));
            map.Add(ImageVisualProperty.DesiredWidth, new PropertyValue(w));
            map.Add(ImageVisualProperty.DesiredHeight, new PropertyValue(h));
            map.Add(ImageVisualProperty.FittingMode, new PropertyValue((int)FittingModeType.ShrinkToFit));
            map.Add(ImageVisualProperty.SynchronousLoading, new PropertyValue(false));
            v.Image = map;
        }

        /// <summary>
        /// Loads url decoded at w x h (display size) without blocking. Never ImageView.DesiredWidth/Height (DivideByZero on API 8).
        /// Null url clears the image; the grey KeyFill background stays as placeholder. Skips a reload of the same url and size.
        /// </summary>
        public static void SetImage(ImageView v, string url, int w, int h)
        {
            v.BackgroundColor = Rgb(Theme.KeyFill);
            string key = url == null ? "" : url + "|" + w + "x" + h;
            if (v.Name == key) return;
            v.Name = key;
            if (url == null) { v.ResourceUrl = ""; return; }
            var map = new PropertyMap();
            map.Add(Visual.Property.Type, new PropertyValue((int)Visual.Type.Image));
            map.Add(ImageVisualProperty.URL, new PropertyValue(url));
            map.Add(ImageVisualProperty.DesiredWidth, new PropertyValue(w));
            map.Add(ImageVisualProperty.DesiredHeight, new PropertyValue(h));
            map.Add(ImageVisualProperty.FittingMode, new PropertyValue((int)FittingModeType.ScaleToFill));
            map.Add(ImageVisualProperty.SynchronousLoading, new PropertyValue(false));
            v.Image = map;
        }
    }
}
