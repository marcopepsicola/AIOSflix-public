namespace AIOSflix.Core.Focus
{
    public enum KeyAction { None, Up, Down, Left, Right, Select, Back, ToggleFps, Play, Pause, PlayPause, Stop, Rewind, FastForward, Capture }

    /// <summary>Maps Tizen.NUI Key.KeyPressedName strings to app actions (no NUI reference, testable).</summary>
    public static class KeyMap
    {
        public static KeyAction Map(string name)
        {
            switch (name)
            {
                case "Up": return KeyAction.Up;
                case "Down": return KeyAction.Down;
                case "Left": return KeyAction.Left;
                case "Right": return KeyAction.Right;
                case "Return": return KeyAction.Select;
                case "XF86Back":
                case "Escape": return KeyAction.Back;
                case "Red":
                case "1":
                case "XF86Info": return KeyAction.ToggleFps; // T1 FPS overlay toggle keys
                case "Green":
                case "2": return KeyAction.Capture; // T7 screenshot keys
                case "XF86AudioPlay":
                case "MediaPlay": return KeyAction.Play;
                case "XF86AudioPause":
                case "MediaPause": return KeyAction.Pause;
                case "XF86PlayBack":
                case "MediaPlayPause": return KeyAction.PlayPause;
                case "XF86AudioStop":
                case "MediaStop": return KeyAction.Stop;
                case "XF86AudioRewind":
                case "MediaRewind": return KeyAction.Rewind;
                case "XF86AudioForward":
                case "MediaFastForward": return KeyAction.FastForward;
                default: return KeyAction.None;
            }
        }

        public static bool TryDirection(KeyAction a, out Direction d)
        {
            d = Direction.Up;
            switch (a)
            {
                case KeyAction.Up: d = Direction.Up; return true;
                case KeyAction.Down: d = Direction.Down; return true;
                case KeyAction.Left: d = Direction.Left; return true;
                case KeyAction.Right: d = Direction.Right; return true;
                default: return false;
            }
        }
    }
}
