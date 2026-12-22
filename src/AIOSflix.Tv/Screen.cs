using System.Collections.Generic;
using AIOSflix.Core.Focus;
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

        public virtual void Show() { if (Root != null) Root.Show(); }
        public virtual void Hide() { if (Root != null) Root.Hide(); }
    }

    /// <summary>Push/Pop of screens; Back pops, at the root it calls the exit callback.</summary>
    public class ScreenStack
    {
        readonly Window _window;
        readonly List<Screen> _stack = new List<Screen>();
        readonly System.Action _exit;
        public ScreenStack(Window window, System.Action exit) { _window = window; _exit = exit; }

        public Screen Top { get { return _stack.Count == 0 ? null : _stack[_stack.Count - 1]; } }
        public int Count { get { return _stack.Count; } }

        public void Push(Screen s)
        {
            Top?.Hide();
            _stack.Add(s);
            _window.Add(s.Root);
            s.Show();
        }

        public void Pop()
        {
            var s = Top;
            if (s == null) return;
            _stack.RemoveAt(_stack.Count - 1);
            s.Hide();
            _window.Remove(s.Root);
            Top?.Show();
        }

        public void OnKey(KeyAction action)
        {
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
