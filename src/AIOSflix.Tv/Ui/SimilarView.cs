using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AIOSflix.Core.Data;
using AIOSflix.Core.Focus;
using AIOSflix.Core.Title;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;

namespace AIOSflix.Tv.Ui
{
    /// <summary>
    /// More Like This (S-DETAIL-SIMILAR), a layer DetailScreen swaps in over the title page: the heading and a 4-across grid of poster cards (the
    /// S-SEARCH poster card). Items come from the title's genre catalog (SimilarQuery.Choose), else from its source catalog. Focus is 2D (no wrap);
    /// the grid scrolls by whole rows to keep the focused card on screen, and a poster image is requested only once its row has been on screen.
    /// Select hands the poster's title to DetailScreen, which shows it in the same screen.
    /// </summary>
    internal sealed class SimilarView
    {
        sealed class Card
        {
            public MetaPreview Meta;
            public View Root, Ring;
            public ImageView Image;
            public bool Loaded;
        }

        readonly AppServices _svc;
        readonly OpenedProfile _op;
        readonly Action<MetaPreview> _pick;
        readonly TextLabel _empty;
        readonly List<Card> _cards = new List<Card>();
        int _focus;
        int _topRow;
        int _version; // a new Open makes an older load's result stale

        public View Layer { get; } = new View();

        /// <summary>True from Open until Close (DetailScreen.SpecId and OnBack read it).</summary>
        public bool Showing { get; private set; }

        public SimilarView(AppServices svc, OpenedProfile op, Action<MetaPreview> pick)
        {
            _svc = svc; _op = op; _pick = pick;
            Layer.Size = new Size(1920, 1080);
            Layer.BackgroundColor = UiKit.Rgb(Theme.SimilarBg);
            var h = Theme.SimilarHeading;
            Layer.Add(UiKit.PxLabel("More Like This", Theme.SimilarHeadingSize, Theme.SimilarHeadingText, h[0], h[1] - Theme.LabelCapInset, h[2], h[3] + 14, UiKit.Weight.Medium));
            _empty = UiKit.PxLabel("", Theme.SimilarHeadingSize, Theme.SimilarHeadingText, h[0], Theme.SimilarPoster1[1], 900, 60);
            Layer.Add(_empty);
            Layer.Hide();
        }

        /// <summary>Shows the layer for a title and fills it: genre catalog page first, the source catalog's page when that gives nothing.</summary>
        public void Open(MetaPreview title, IReadOnlyList<CatalogDef> catalogs, CatalogDef source)
        {
            Clear();
            Showing = true;
            _empty.Text = "";
            Layer.Show();
            Fill(++_version, title, catalogs, source);
        }

        public void Close()
        {
            Showing = false;
            _version++;
            Layer.Hide();
        }

        void Clear()
        {
            foreach (var c in _cards) { Layer.Remove(c.Root); c.Root.Dispose(); }
            _cards.Clear();
            _focus = 0; _topRow = 0;
        }

        async void Fill(int version, MetaPreview title, IReadOnlyList<CatalogDef> catalogs, CatalogDef source)
        {
            IReadOnlyList<MetaPreview> items = null;
            try
            {
                var choice = SimilarQuery.Choose(title, catalogs);
                IEnumerable<MetaPreview> primary = null, fallback = null;
                if (choice.Catalog != null)
                {
                    var page = await _svc.Data.GetPageAsync(_op, choice.Catalog, new CatalogQuery(Genre: choice.Genre), CancellationToken.None);
                    primary = page?.Metas;
                }
                if (source == null && catalogs != null)
                    foreach (var c in catalogs) if (c.Type == title.Type) { source = c; break; }
                if (SimilarQuery.Result(title, primary, null).Count == 0 && source != null)
                {
                    var page = await _svc.Data.GetPageAsync(_op, source, new CatalogQuery(), CancellationToken.None);
                    fallback = page?.Metas;
                }
                items = SimilarQuery.Result(title, primary, fallback);
            }
            catch (Exception) { }
            if (version != _version || !Showing) return; // closed or reopened meanwhile
            if (items == null || items.Count == 0) { _empty.Text = "No similar titles"; return; }
            foreach (var m in items) _cards.Add(MakeCard(m));
            Redraw();
        }

        Card MakeCard(MetaPreview m)
        {
            int w = Theme.SimilarPosterW, h = Theme.SimilarPosterH, ring = Theme.SimilarRing;
            var c = new Card { Meta = m };
            c.Root = new View { Size = new Size(w, h) };
            // focus ring: white rounded box with the dark card inside (a plain white box would shine through a poster that has no image yet)
            c.Ring = new View { BackgroundColor = Color.White, Position = new Position(-ring, -ring), Size = new Size(w + 2 * ring, h + 2 * ring), CornerRadius = Theme.SimilarRadius + ring };
            var inner = new View { BackgroundColor = UiKit.Rgb(Theme.SimilarBg), Size = new Size(w, h), CornerRadius = Theme.SimilarRadius };
            c.Image = new ImageView { Size = new Size(w, h), CornerRadius = Theme.SimilarRadius };
            c.Root.Add(c.Ring); c.Root.Add(inner); c.Root.Add(c.Image);
            Layer.Add(c.Root);
            return c;
        }

        public bool OnKey(KeyAction action)
        {
            if (action == KeyAction.Select)
            {
                if (_cards.Count > 0) _pick(_cards[_focus].Meta);
                return true;
            }
            Direction d;
            if (!KeyMap.TryDirection(action, out d)) return false;
            if (_cards.Count == 0) return true;
            int cols = Theme.SimilarCols, next = _focus;
            if (d == Direction.Left && _focus % cols > 0) next--;
            else if (d == Direction.Right && _focus % cols < cols - 1 && _focus + 1 < _cards.Count) next++;
            else if (d == Direction.Up && _focus >= cols) next -= cols;
            else if (d == Direction.Down && _focus + cols < _cards.Count) next += cols;
            if (next == _focus) return true;
            _focus = next;
            Redraw();
            return true;
        }

        /// <summary>Scrolls whole rows so the focused card is visible, places the cards on screen, ring on the focused one; images load when a row first shows.</summary>
        void Redraw()
        {
            int cols = Theme.SimilarCols, rows = Theme.SimilarRows;
            int frow = _focus / cols;
            if (frow < _topRow) _topRow = frow;
            else if (frow > _topRow + rows - 1) _topRow = frow - (rows - 1);
            var p = Theme.SimilarPoster1;
            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                int slot = i / cols - _topRow;
                if (slot < 0 || slot >= rows) { c.Root.Hide(); continue; }
                c.Root.Show();
                c.Root.Position = new Position(p[0] + (i % cols) * Theme.SimilarPitchX, p[1] + slot * Theme.SimilarPitchY);
                if (i == _focus) c.Ring.Show(); else c.Ring.Hide();
                if (!c.Loaded)
                {
                    c.Loaded = true;
                    string url = c.Meta.Poster;
                    UiKit.ShowImage(c.Image, _svc.Images, string.IsNullOrEmpty(url) ? null : _svc.ImagePath(url), Theme.SimilarPosterW, Theme.SimilarPosterH,
                        FittingModeType.ScaleToFill, ImagePriority.High, Theme.Opaque);
                }
            }
        }
    }
}
