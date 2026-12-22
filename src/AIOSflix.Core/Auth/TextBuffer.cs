using System;

namespace AIOSflix.Core.Auth
{
    /// <summary>Text buffer edited by the on-screen keyboard. Capped so a stuck key cannot grow it forever.</summary>
    public sealed class TextBuffer
    {
        public const int MaxLength = 256;
        public string Text { get; private set; }
        public TextBuffer(string initial = "") { Text = initial ?? ""; }

        public void Append(string s)
        {
            if (string.IsNullOrEmpty(s) || Text.Length + s.Length > MaxLength) return;
            Text += s;
        }

        public void Backspace() { if (Text.Length > 0) Text = Text.Substring(0, Text.Length - 1); }
        public void Set(string s) { Text = s ?? ""; }
    }

    /// <summary>Display text for fields: masked fields show one bullet per character, never the characters.</summary>
    public static class Masking
    {
        public static string Display(string text, bool masked)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return masked ? new string('*', text.Length) : text;
        }
    }
}
