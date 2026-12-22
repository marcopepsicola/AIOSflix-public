namespace AIOSflix.Core.Home
{
    /// <summary>
    /// Load-ahead rule of the home page (pure; no NUI): which rows to fetch first pages for, and when a row asks for its next page.
    /// Per row: loadedCount, nextSkip, loading, exhausted. The screen asks on every focus change and calls Begin/Complete/Fail around the fetch.
    /// </summary>
    public sealed class RowLoader
    {
        public const int PageSize = 100;
        public const int RowsAhead = 2;
        public const int ItemsAhead = 10;

        readonly int[] _loaded, _nextSkip;
        readonly bool[] _loading, _exhausted, _first;

        public RowLoader(int rows)
        {
            _loaded = new int[rows];
            _nextSkip = new int[rows];
            _loading = new bool[rows];
            _exhausted = new bool[rows];
            _first = new bool[rows];
        }

        public int LoadedCount(int row) { return _loaded[row]; }
        public int NextSkip(int row) { return _nextSkip[row]; }
        public bool IsLoading(int row) { return _loading[row]; }
        public bool IsExhausted(int row) { return _exhausted[row]; }

        /// <summary>A row whose items are already there (watch-state rows): loaded and never paged.</summary>
        public void MarkStatic(int row, int count)
        {
            _first[row] = true;
            _exhausted[row] = true;
            _loaded[row] = count;
        }

        /// <summary>Takes over the whole state of one row of another loader (the rows were reordered, a watch row appeared or emptied).</summary>
        public void CopyRow(int row, RowLoader from, int fromRow)
        {
            _loaded[row] = from._loaded[fromRow];
            _nextSkip[row] = from._nextSkip[fromRow];
            _loading[row] = from._loading[fromRow];
            _exhausted[row] = from._exhausted[fromRow];
            _first[row] = from._first[fromRow];
        }

        /// <summary>The first page of a row is wanted when it is within RowsAhead of the focused row and not loaded yet.</summary>
        public bool ShouldLoadFirst(int row, int focusRow)
        {
            if (row < 0 || row >= _loaded.Length) return false;
            int d = row - focusRow;
            if (d < 0) d = -d;
            return d <= RowsAhead && !_first[row] && !_loading[row];
        }

        /// <summary>The next page is wanted when fewer than ItemsAhead items remain after the focused item.</summary>
        public bool ShouldLoadNext(int row, int focusItem)
        {
            if (row < 0 || row >= _loaded.Length) return false;
            return _first[row] && !_exhausted[row] && !_loading[row] && _loaded[row] - 1 - focusItem < ItemsAhead;
        }

        /// <summary>Marks the row as fetching and returns the skip to ask for.</summary>
        public int Begin(int row)
        {
            _loading[row] = true;
            return _nextSkip[row];
        }

        /// <summary>A page of 'got' items arrived (total = how many items the row now holds); a page under PageSize, or paged = false, exhausts the row.</summary>
        public void Complete(int row, int got, int total, bool paged = true)
        {
            _loading[row] = false;
            _first[row] = true;
            _loaded[row] = total;
            _nextSkip[row] += PageSize;
            if (!paged || got < PageSize) _exhausted[row] = true;
        }

        /// <summary>The fetch failed; the row may be asked again on the next focus change.</summary>
        public void Fail(int row) { _loading[row] = false; }
    }
}
