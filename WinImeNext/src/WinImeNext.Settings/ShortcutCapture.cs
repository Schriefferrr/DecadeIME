using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Input;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings
{
    internal static class ShortcutCapture
    {
        private static readonly HashSet<Key> ModifierKeySet = new HashSet<Key>
        {
            Key.LeftCtrl, Key.RightCtrl,
            Key.LeftAlt, Key.RightAlt,
            Key.LeftShift, Key.RightShift,
            Key.LWin, Key.RWin
        };

        private static readonly Dictionary<Key, string> Keys = new Dictionary<Key, string>
        {
            [Key.Return] = "Return",
            [Key.Space] = "space",
            [Key.Tab] = "Tab",
            [Key.Escape] = "Escape",
            [Key.Back] = "BackSpace",
            [Key.Delete] = "Delete",
            [Key.Insert] = "Insert",
            [Key.Home] = "Home",
            [Key.End] = "End",
            [Key.PageUp] = "Page_Up",
            [Key.PageDown] = "Page_Down",
            [Key.Left] = "Left",
            [Key.Up] = "Up",
            [Key.Right] = "Right",
            [Key.Down] = "Down",
            [Key.PrintScreen] = "Print",
            [Key.Pause] = "Pause",
            [Key.Apps] = "Menu",
            [Key.Cancel] = "Cancel",
            [Key.Clear] = "Clear",
            [Key.CapsLock] = "Caps_Lock",
            [Key.Scroll] = "Scroll_Lock",
            [Key.NumLock] = "Num_Lock",
            [Key.Select] = "Select",
            [Key.Execute] = "Execute",
            [Key.Help] = "Help",
            [Key.LineFeed] = "Linefeed",
            [Key.Decimal] = "KP_Decimal",
            [Key.Multiply] = "KP_Multiply",
            [Key.Add] = "KP_Add",
            [Key.Subtract] = "KP_Subtract",
            [Key.Divide] = "KP_Divide"
        };

        private static readonly string[] ShiftedDigits =
        {
            "parenright", "exclam", "at", "numbersign", "dollar",
            "percent", "asciicircum", "ampersand", "asterisk", "parenleft"
        };

        public static bool TryCapture(
            Key key,
            ModifierKeys modifiers,
            out string shortcut)
        {
            shortcut = string.Empty;
            if (key == Key.None || key == Key.System || ModifierKeySet.Contains(key))
                return false;
            if ((modifiers & ModifierKeys.Windows) != 0)
                return false;

            var effective = modifiers &
                (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift);
            if (effective == ModifierKeys.None)
                return false;
            if (!TryGetKeyName(key, (modifiers & ModifierKeys.Shift) != 0, out var keyName))
                return false;

            var parts = new List<string>(4);
            if ((modifiers & ModifierKeys.Control) != 0)
                parts.Add("Control");
            if ((modifiers & ModifierKeys.Alt) != 0)
                parts.Add("Alt");
            if ((modifiers & ModifierKeys.Shift) != 0)
                parts.Add("Shift");
            parts.Add(keyName);
            var candidate = string.Join("+", parts);
            if (!CandidateStyle.IsValidShortcut(candidate))
                return false;
            shortcut = candidate;
            return true;
        }

        public static string Normalize(string? shortcut)
        {
            if (string.Equals(shortcut, "Control+Alt+Retur", StringComparison.Ordinal) ||
                string.Equals(shortcut, "Control+Shift+Return", StringComparison.Ordinal))
                return RimePreferences.EnglishCommitShortcut;
            return shortcut ?? string.Empty;
        }

        private static bool TryGetKeyName(Key key, bool shift, out string name)
        {
            if (Keys.TryGetValue(key, out name!))
                return true;

            if (key >= Key.A && key <= Key.Z)
            {
                name = ((char)('a' + (key - Key.A))).ToString();
                return true;
            }
            if (key >= Key.D0 && key <= Key.D9)
            {
                var digit = key - Key.D0;
                name = shift
                    ? ShiftedDigits[digit]
                    : digit.ToString(CultureInfo.InvariantCulture);
                return true;
            }
            if (key >= Key.F1 && key <= Key.F24)
            {
                name = "F" + (key - Key.F1 + 1);
                return true;
            }
            if (key >= Key.NumPad0 && key <= Key.NumPad9)
            {
                name = "KP_" + (key - Key.NumPad0).ToString(CultureInfo.InvariantCulture);
                return true;
            }

            switch (key)
            {
                case Key.OemComma: name = shift ? "less" : "comma"; return true;
                case Key.OemPeriod: name = shift ? "greater" : "period"; return true;
                case Key.OemMinus: name = shift ? "underscore" : "minus"; return true;
                case Key.OemPlus: name = shift ? "plus" : "equal"; return true;
                case Key.OemOpenBrackets: name = shift ? "braceleft" : "bracketleft"; return true;
                case Key.OemCloseBrackets: name = shift ? "braceright" : "bracketright"; return true;
                case Key.OemPipe: name = shift ? "bar" : "backslash"; return true;
                case Key.OemSemicolon: name = shift ? "colon" : "semicolon"; return true;
                case Key.OemQuotes: name = shift ? "quotedbl" : "apostrophe"; return true;
                case Key.OemTilde: name = shift ? "asciitilde" : "grave"; return true;
                case Key.OemQuestion: name = shift ? "question" : "slash"; return true;
                default: name = string.Empty; return false;
            }
        }
    }
}
