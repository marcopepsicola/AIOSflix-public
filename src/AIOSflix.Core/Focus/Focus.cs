using System;

namespace AIOSflix.Core.Focus
{
    public enum Direction { Up, Down, Left, Right }

    /// <summary>Items in one column; Up/Down move, clamped at both ends (no wrap).</summary>
    public class VerticalList
    {
        public int Count { get; private set; }
        public int Index { get; private set; }
        public VerticalList(int count) { SetCount(count); }

        public void SetCount(int count)
        {
            Count = Math.Max(0, count);
            Index = Count == 0 ? 0 : Math.Min(Index, Count - 1);
        }

        public void Set(int index) { if (Count > 0) Index = Math.Max(0, Math.Min(index, Count - 1)); }

        public bool Move(Direction d)
        {
            int next = d == Direction.Up ? Index - 1 : d == Direction.Down ? Index + 1 : Index;
            if (d == Direction.Left || d == Direction.Right || next < 0 || next >= Count) return false;
            Index = next;
            return true;
        }
    }

    /// <summary>Items in one row; Left/Right move, clamped at both ends (no wrap).</summary>
    public class HorizontalRow
    {
        public int Count { get; private set; }
        public int Index { get; private set; }
        public HorizontalRow(int count) { SetCount(count); }

        public void SetCount(int count)
        {
            Count = Math.Max(0, count);
            Index = Count == 0 ? 0 : Math.Min(Index, Count - 1);
        }

        public void Set(int index) { if (Count > 0) Index = Math.Max(0, Math.Min(index, Count - 1)); }

        public bool Move(Direction d)
        {
            int next = d == Direction.Left ? Index - 1 : d == Direction.Right ? Index + 1 : Index;
            if (d == Direction.Up || d == Direction.Down || next < 0 || next >= Count) return false;
            Index = next;
            return true;
        }
    }

    /// <summary>Tabs left/right; the tab at <c>hideableTab</c> (default the 4th) can be hidden. Index is the real tab number.</summary>
    public class TopBar
    {
        readonly int _tabs, _hideable;
        bool _hideableVisible = true;
        public int Index { get; private set; }
        public TopBar(int tabCount, int hideableTab = 3) { _tabs = tabCount; _hideable = hideableTab; }

        public bool HideableVisible
        {
            get { return _hideableVisible; }
            set
            {
                _hideableVisible = value;
                if (!value && Index == _hideable) Index = Math.Max(0, _hideable - 1);
            }
        }

        bool Visible(int i) { return i >= 0 && i < _tabs && (i != _hideable || _hideableVisible); }

        public bool Move(Direction d)
        {
            if (d != Direction.Left && d != Direction.Right) return false;
            int step = d == Direction.Left ? -1 : 1;
            for (int i = Index + step; i >= 0 && i < _tabs; i += step)
                if (Visible(i)) { Index = i; return true; }
            return false;
        }
    }

    /// <summary>
    /// Rows of items. Each row remembers its column; Up/Down clamp (no wrap) and restore the target row's column.
    /// Up from row 0 enters the TopBar (when present); Down from the TopBar returns to the last row and column.
    /// </summary>
    public class RowsOfRows
    {
        int[] _lengths;
        int[] _cols;
        public TopBar TopBar { get; }
        public bool InTopBar { get; private set; }
        public int Row { get; private set; }
        public int RowCount { get { return _lengths.Length; } }
        public int Column { get { return _lengths.Length == 0 ? 0 : _cols[Row]; } }

        public RowsOfRows(int[] rowLengths, TopBar topBar = null)
        {
            TopBar = topBar;
            SetRows(rowLengths);
        }

        public void SetRows(int[] rowLengths)
        {
            _lengths = (int[])rowLengths.Clone();
            var old = _cols;
            _cols = new int[_lengths.Length];
            for (int i = 0; i < _cols.Length; i++)
                _cols[i] = old != null && i < old.Length ? Math.Min(old[i], Math.Max(0, _lengths[i] - 1)) : 0;
            Row = _lengths.Length == 0 ? 0 : Math.Min(Row, _lengths.Length - 1);
        }

        /// <summary>One row grew (or shrank) to n items; every row's column and the focused row stay where they are (a column past the end is clamped).</summary>
        public void SetRowLength(int row, int n)
        {
            if (row < 0 || row >= _lengths.Length) return;
            _lengths[row] = n;
            _cols[row] = Math.Min(_cols[row], Math.Max(0, n - 1));
        }

        /// <summary>
        /// The rows were replaced (a watch row appeared or emptied): lengths of the new rows, sourceOf[j] = the old index new row j came from (-1 = a new row,
        /// column 0), focus = the row that gets the focus. Columns follow their rows (clamped); the TopBar state stays.
        /// </summary>
        public void Remap(int[] rowLengths, int[] sourceOf, int focus)
        {
            var old = _cols;
            _lengths = (int[])rowLengths.Clone();
            _cols = new int[_lengths.Length];
            for (int j = 0; j < _cols.Length; j++)
                _cols[j] = sourceOf[j] >= 0 && sourceOf[j] < old.Length ? Math.Min(old[sourceOf[j]], Math.Max(0, _lengths[j] - 1)) : 0;
            Row = _lengths.Length == 0 ? 0 : Math.Max(0, Math.Min(focus, _lengths.Length - 1));
        }

        /// <summary>Focus goes to the TopBar at once (a page that opens there); Down returns to the same row and column. No effect without a TopBar.</summary>
        public void EnterTopBar()
        {
            if (TopBar != null) InTopBar = true;
        }

        public bool Move(Direction d)
        {
            if (InTopBar)
            {
                if (d == Direction.Down)
                {
                    if (_lengths.Length == 0) return false;
                    InTopBar = false;
                    return true;
                }
                return TopBar.Move(d);
            }
            if (_lengths.Length == 0) return false;
            switch (d)
            {
                case Direction.Left:
                case Direction.Right:
                    int c = _cols[Row] + (d == Direction.Left ? -1 : 1);
                    if (c < 0 || c >= _lengths[Row]) return false;
                    _cols[Row] = c;
                    return true;
                case Direction.Up:
                    if (Row == 0)
                    {
                        if (TopBar == null) return false;
                        InTopBar = true;
                        return true;
                    }
                    Row--;
                    return true;
                default:
                    if (Row + 1 >= _lengths.Length) return false;
                    Row++;
                    return true;
            }
        }
    }
}
