using System;
using System.Threading.Tasks;
using AIOSflix.Core.Auth;
using AIOSflix.Core.Focus;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;

namespace AIOSflix.Tv.Ui
{
    /// <summary>
    /// Keyboard on the left, fields and buttons on the right. Keyboard: arrows move, OK types, Right past the last column
    /// goes to the right panel. Right panel: Up/Down move, Left returns to the keyboard, OK on a field edits it, OK on a button runs it.
    /// The keyboard always edits the field focused last. Focus ring = white parent view with an inset child (API 8 has no View border).
    /// </summary>
    public abstract class FormScreen : Screen
    {
        protected readonly AppServices Svc;
        protected readonly TextBuffer[] Fields;
        readonly bool[] _masked;
        readonly OnScreenKeyboard _kb;
        readonly KeyboardView _kv;
        readonly View[] _frames, _inners;
        readonly TextLabel[] _texts;
        readonly int _nButtons;
        readonly TextLabel _status;
        bool _inKeyboard = true;
        int _item, _target;
        bool _busy;

        protected FormScreen(AppServices svc, string title, string[] captions, bool[] masked, string[] initial, string[] buttons)
        {
            Svc = svc;
            _masked = masked;
            _nButtons = buttons.Length;
            Fields = new TextBuffer[captions.Length];
            for (int i = 0; i < Fields.Length; i++) Fields[i] = new TextBuffer(initial[i]);
            _kb = new OnScreenKeyboard(Fields[0]);
            _kv = new KeyboardView(_kb);

            Root = new View { BackgroundColor = UiKit.Rgb(Theme.Background), Size = new Size(1920, 1080) };
            Root.Add(new ImageView { ResourceUrl = svc.ImagePath("res/ui/wordmark.png"), Position = new Position(Theme.FormWordmark[0], Theme.FormWordmark[1]), Size = new Size(210, Theme.FormWordmark[3]) }); // 210 = image aspect 420:110
            Root.Add(UiKit.Label(title, 32, Theme.TextPrimary, Theme.FormTitle[0], Theme.FormTitle[1], Theme.FormTitle[2], Theme.FormTitle[3]));
            Root.Add(_kv.Root);

            int n = Fields.Length + _nButtons;
            _frames = new View[n];
            _inners = new View[n];
            _texts = new TextLabel[n];
            int y = Theme.FormY;
            for (int i = 0; i < n; i++)
            {
                bool field = i < Fields.Length;
                if (field)
                {
                    Root.Add(UiKit.Label(captions[i], 17, Theme.TextSecondary, Theme.FormX, y, Theme.FormW, Theme.FieldCaptionH));
                    y += Theme.FieldCaptionH;
                }
                int h = field ? Theme.FieldH : Theme.ButtonH;
                _frames[i] = new View { Position = new Position(Theme.FormX, y), Size = new Size(Theme.FormW, h) };
                _inners[i] = new View
                {
                    Position = new Position(Theme.FormRing, Theme.FormRing),
                    Size = new Size(Theme.FormW - 2 * Theme.FormRing, h - 2 * Theme.FormRing),
                };
                _texts[i] = UiKit.Label(field ? "" : buttons[i - Fields.Length], Theme.FieldTextSize, Theme.TextPrimary,
                    20, 0, Theme.FormW - 2 * Theme.FormRing - 40, h - 2 * Theme.FormRing, !field);
                if (field) _texts[i].VerticalAlignment = VerticalAlignment.Center;
                _inners[i].Add(_texts[i]);
                _frames[i].Add(_inners[i]);
                Root.Add(_frames[i]);
                y += h + (field ? Theme.FieldGap : Theme.ButtonGap);
                if (i == Fields.Length - 1) y += 10; // a little air before the buttons
            }
            _status = UiKit.Label("", 20, Theme.TextSecondary, Theme.FormStatus[0], Theme.FormStatus[1], Theme.FormStatus[2], Theme.FormStatus[3]);
            _status.MultiLine = true;
            Root.Add(_status);
            Refresh();
        }

        protected void SetStatus(string text, bool error)
        {
            _status.Text = text ?? "";
            _status.TextColor = UiKit.Rgb(error ? Theme.ErrorText : Theme.TextSecondary);
        }

        /// <summary>Runs button j. Throw AioException (or any exception) to show its message; call SetStatus("", false) on success.</summary>
        protected abstract Task OnButtonAsync(int index);

        void Refresh()
        {
            _kv.Refresh(_inKeyboard);
            for (int i = 0; i < _frames.Length; i++)
            {
                bool field = i < Fields.Length;
                bool focused = !_inKeyboard && i == _item;
                bool target = _inKeyboard && field && i == _target;
                _frames[i].BackgroundColor = UiKit.Rgb(focused ? Theme.TextPrimary : target ? Theme.TextSecondary : Theme.FieldRing);
                _inners[i].BackgroundColor = UiKit.Rgb(field ? Theme.FieldFill : Theme.KeyFill);
                if (field)
                {
                    string d = Masking.Display(Fields[i].Text, _masked[i]);
                    if (d.Length > Theme.FieldVisibleChars) d = "..." + d.Substring(d.Length - Theme.FieldVisibleChars);
                    _texts[i].Text = d;
                }
            }
        }

        public override bool OnKey(KeyAction action)
        {
            if (_busy) return true;
            Direction d;
            bool dir = KeyMap.TryDirection(action, out d);
            if (_inKeyboard)
            {
                if (dir)
                {
                    if (!_kb.Move(d) && d == Direction.Right) { _inKeyboard = false; _item = _target; }
                    Refresh();
                    return true;
                }
                if (action == KeyAction.Select) { _kb.Press(); Refresh(); return true; }
                return false;
            }
            if (dir)
            {
                if (d == Direction.Up && _item > 0) _item--;
                else if (d == Direction.Down && _item < _frames.Length - 1) _item++;
                else if (d == Direction.Left) _inKeyboard = true;
                if (_item < Fields.Length) { _target = _item; _kb.Target = Fields[_target]; }
                Refresh();
                return true;
            }
            if (action == KeyAction.Select)
            {
                if (_item < Fields.Length) _inKeyboard = true;
                else RunButton(_item - Fields.Length);
                Refresh();
                return true;
            }
            return false;
        }

        async void RunButton(int j)
        {
            _busy = true;
            SetStatus("Please wait...", false);
            try { await OnButtonAsync(j); }
            catch (Exception ex) { SetStatus(AppServices.Message(ex), true); }
            finally { _busy = false; Refresh(); }
        }
    }
}
