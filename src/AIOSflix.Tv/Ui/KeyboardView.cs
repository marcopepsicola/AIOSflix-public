using AIOSflix.Core.Auth;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;

namespace AIOSflix.Tv.Ui
{
    /// <summary>Draws an OnScreenKeyboard: grey keys, the focused one white with dark text (only while the keyboard has focus).</summary>
    public sealed class KeyboardView
    {
        readonly OnScreenKeyboard _kb;
        readonly View[] _cells;
        readonly TextLabel[] _labels;
        public View Root { get; }

        public KeyboardView(OnScreenKeyboard kb)
        {
            _kb = kb;
            Root = new View { Position = new Position(Theme.KeyboardOrigin[0], Theme.KeyboardOrigin[1]) };
            _cells = new View[kb.Keys.Count];
            _labels = new TextLabel[kb.Keys.Count];
            for (int i = 0; i < kb.Keys.Count; i++)
            {
                var k = kb.Keys[i];
                int w = k.Span * Theme.KeyW + (k.Span - 1) * Theme.KeyGap;
                _cells[i] = new View
                {
                    Position = new Position(k.Col * (Theme.KeyW + Theme.KeyGap), k.Row * (Theme.KeyH + Theme.KeyGap)),
                    Size = new Size(w, Theme.KeyH),
                };
                _labels[i] = UiKit.Label(k.Label, Theme.KeyLabelSize, Theme.TextPrimary, 0, 0, w, Theme.KeyH, true);
                _cells[i].Add(_labels[i]);
                Root.Add(_cells[i]);
            }
            Refresh(true);
        }

        public void Refresh(bool active)
        {
            var f = _kb.Focused;
            for (int i = 0; i < _cells.Length; i++)
            {
                bool on = active && _kb.Keys[i] == f;
                _cells[i].BackgroundColor = UiKit.Rgb(on ? Theme.TextPrimary : Theme.KeyFill);
                _labels[i].TextColor = UiKit.Rgb(on ? Theme.Background : Theme.TextPrimary);
                _labels[i].Text = _kb.Display(_kb.Keys[i]);
            }
        }
    }
}
