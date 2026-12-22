using System.Collections.Generic;
using AIOSflix.Core.Focus;
using AIOSflix.Tv.Ui;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;

namespace AIOSflix.Tv
{
    /// <summary>One full-window page. Root is a View sized to the window; the stack adds/removes it.</summary>
    public abstract class Screen
    {
        public View Root { get; protected set; }

        /// <summary>Id used in screenshot file names (T7 capture).</summary>
        public virtual string SpecId => GetType().Name;

        /// <summary>Returns true when the key was used.</summary>
        public abstract bool OnKey(KeyAction action);

        /// <summary>Back key: return true when the screen used it (e.g. closed a panel); false lets the stack pop it.</summary>
        public virtual bool OnBack() { return false; }

        /// <summary>True when pushing <paramref name="next"/> over this screen cross-fades: this one fades out above it (X-PICKER-TO-HOME).</summary>
        public virtual bool CrossFadeTo(Screen next) { return false; }

        public virtual void Show() { if (Root != null) Root.Show(); }
        public virtual void Hide() { if (Root != null) Root.Hide(); }

        /// <summary>This screen is on top again after the screen above it was popped (Show has run).</summary>
        public virtual void OnResume() { }
    }

    /// <summary>Push/Pop of screens; Back pops, at the root it calls the exit callback.</summary>
    public class ScreenStack
    {
        readonly Window _window;
        readonly List<Screen> _stack = new List<Screen>();
        readonly System.Action _exit;
        readonly List<Tween> _fades = new List<Tween>();
        public ScreenStack(Window window, System.Action exit) { _window = window; _exit = exit; }

        public Screen Top { get { return _stack.Count == 0 ? null : _stack[_stack.Count - 1]; } }
        public int Count { get { return _stack.Count; } }

        /// <summary>Running cross-fades end at once (a key or a stack change never waits for them, C0003).</summary>
        void CompleteFades()
        {
            var list = _fades.ToArray();
            _fades.Clear();
            foreach (var t in list) t.Complete();
        }

        public void Push(Screen s) { Push(s, Top != null && Top.CrossFadeTo(s)); }

        /// <summary>crossFade: the old Top stays on top, fades out (PickerFadeOut) and is hidden only at the end; the new screen is shown below it at once and fades its own parts in.</summary>
        public void Push(Screen s, bool crossFade)
        {
            CompleteFades();
            var old = Top;
            _stack.Add(s);
            _window.Add(s.Root);
            s.Show();
            if (old == null) return;
            if (!crossFade) { old.Hide(); return; }
            var v = old.Root;
            v.RaiseToTop();
            _fades.Add(new Tween(a => Tween.To(a, v, "Opacity", 0, Theme.PickerToHomePickerFadeOutDelayMs, Theme.PickerToHomePickerFadeOutMs, Theme.PickerToHomePickerFadeOutCurve),
                () => { old.Hide(); v.Opacity = Theme.Opaque; }));
        }

        public void Pop()
        {
            CompleteFades();
            var s = Top;
            if (s == null) return;
            _stack.RemoveAt(_stack.Count - 1);
            s.Hide();
            _window.Remove(s.Root);
            var back = Top;
            if (back == null) return;
            back.Show();
            back.OnResume();
        }

        public void OnKey(KeyAction action)
        {
            CompleteFades();
            if (action == KeyAction.Back)
            {
                if (Top != null && Top.OnBack()) return;
                if (Count > 1) Pop(); else _exit();
                return;
            }
            Top?.OnKey(action);
        }
    }
}
