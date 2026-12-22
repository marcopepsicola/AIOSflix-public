using System;
using System.Collections.Generic;
using AIOSflix.Core.Focus;

namespace AIOSflix.Core.Auth
{
    /// <summary>One key: grid cell (Row, Col) spanning Span columns. Text is what Press appends; null for backspace.</summary>
    public sealed class KeyDef
    {
        public string Label { get; }
        public string Text { get; }
        public bool IsBackspace { get; }
        public bool IsShift { get; }
        public int Row { get; }
        public int Col { get; }
        public int Span { get; }
        public KeyDef(string label, string text, bool backspace, int row, int col, int span, bool shift = false)
        { Label = label; Text = text; IsBackspace = backspace; IsShift = shift; Row = row; Col = col; Span = span; }
    }

    /// <summary>
    /// The video's search keyboard: 6 columns, top row is space and backspace (3 columns each), then a-z, 0-9 and
    /// . : / - _ @ in reading order. Left/Right step key by key; Up/Down keep the preferred column. Clamped, no wrap.
    /// </summary>
    public sealed class OnScreenKeyboard
    {
        public const int Columns = 6;
        const string Chars = "abcdefghijklmnopqrstuvwxyz0123456789.:/-_@";
        readonly List<KeyDef> _keys = new List<KeyDef>();
        int _row, _col;

        public IReadOnlyList<KeyDef> Keys { get { return _keys; } }
        public int Rows { get; }
        public TextBuffer Target { get; set; }
        /// <summary>Caps lock: the Shift key toggles it and letters are typed in upper case while it is on.</summary>
        public bool Caps { get; private set; }

        /// <summary>The key's text as shown and typed: letters follow Caps.</summary>
        public string Display(KeyDef k)
        {
            if (k.IsShift) return Caps ? "ABC" : "abc";
            return Caps && k.Text != null && k.Text.Length == 1 && char.IsLetter(k.Text[0]) ? k.Text.ToUpperInvariant() : k.Label;
        }

        public OnScreenKeyboard(TextBuffer target = null)
        {
            Target = target;
            _keys.Add(new KeyDef("space", " ", false, 0, 0, 2));
            _keys.Add(new KeyDef("abc", null, false, 0, 2, 2, true));
            _keys.Add(new KeyDef("<-", null, true, 0, 4, 2));
            for (int i = 0; i < Chars.Length; i++)
                _keys.Add(new KeyDef(Chars[i].ToString(), Chars[i].ToString(), false, 1 + i / Columns, i % Columns, 1));
            Rows = 1 + (Chars.Length + Columns - 1) / Columns;
        }

        KeyDef KeyAt(int row, int col)
        {
            foreach (var k in _keys) if (k.Row == row && col >= k.Col && col < k.Col + k.Span) return k;
            return null;
        }

        public KeyDef Focused { get { return KeyAt(_row, _col); } }

        public bool Move(Direction d)
        {
            var k = Focused;
            switch (d)
            {
                case Direction.Left:
                    if (k.Col == 0) return false;
                    _col = KeyAt(_row, k.Col - 1).Col;
                    return true;
                case Direction.Right:
                    if (k.Col + k.Span >= Columns) return false;
                    _col = k.Col + k.Span;
                    return true;
                case Direction.Up:
                    if (_row == 0) return false;
                    _row--;
                    return true;
                default:
                    if (_row + 1 >= Rows || KeyAt(_row + 1, _col) == null) return false;
                    _row++;
                    return true;
            }
        }

        /// <summary>Applies the focused key to Target. False when there is no target.</summary>
        public bool Press()
        {
            if (Target == null) return false;
            var k = Focused;
            if (k.IsShift) Caps = !Caps;
            else if (k.IsBackspace) Target.Backspace();
            else Target.Append(Caps && char.IsLetter(k.Text[0]) ? k.Text.ToUpperInvariant() : k.Text);
            return true;
        }
    }
}
