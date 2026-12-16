using System;
using System.Collections.Generic;
using System.Globalization;

namespace ShouJi.Core
{
    /// <summary>一个可注册的全局快捷键：至少一个修饰键加一个普通键，例如 Ctrl+P。</summary>
    public sealed class HotkeySpec
    {
        public string Name { get; private set; }
        public string DisplayName { get; private set; }
        public uint Modifiers { get; private set; }
        public uint VirtualKey { get; private set; }

        public HotkeySpec(string name, string displayName, uint modifiers, uint virtualKey)
        {
            Name = name;
            DisplayName = displayName;
            Modifiers = modifiers;
            VirtualKey = virtualKey;
        }
    }

    /// <summary>
    /// 快捷键文本的解析与格式化。不依赖 WinForms，可被核心测试直接覆盖。
    /// 规范名（Name）用 Ctrl+Alt+Shift+Win 顺序和英文键名；显示名（DisplayName）用「 + 」分隔。
    /// </summary>
    public static class HotkeySpecs
    {
        public const uint ModAlt = 0x0001;
        public const uint ModControl = 0x0002;
        public const uint ModShift = 0x0004;
        public const uint ModWin = 0x0008;

        /// <summary>解析 "Ctrl+Shift+P" 之类的文本；不合法（没修饰键、没普通键、不认识的键）返回 null。</summary>
        public static HotkeySpec Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            string[] parts = text.Split('+');
            if (parts.Length < 2)
                return null;

            bool ctrl = false;
            bool alt = false;
            bool shift = false;
            bool win = false;
            bool hasKey = false;
            uint virtualKey = 0;

            for (int i = 0; i < parts.Length; i++)
            {
                string token = parts[i].Trim();
                if (token.Length == 0)
                    return null;
                string lower = token.ToLowerInvariant();
                if (lower == "ctrl" || lower == "control") { ctrl = true; continue; }
                if (lower == "alt") { alt = true; continue; }
                if (lower == "shift") { shift = true; continue; }
                if (lower == "win" || lower == "windows") { win = true; continue; }

                uint vk;
                string canonical;
                if (!TryResolveKeyToken(token, out vk, out canonical))
                    return null;
                if (hasKey)
                    return null; // 只能有一个普通键
                hasKey = true;
                virtualKey = vk;
            }

            if (!hasKey)
                return null;
            return Create(ctrl, alt, shift, win, virtualKey);
        }

        /// <summary>按修饰键标志和虚拟键号构造；不合法返回 null。</summary>
        public static HotkeySpec Create(bool ctrl, bool alt, bool shift, bool win, uint virtualKey)
        {
            if (!ctrl && !alt && !shift && !win)
                return null;

            string keyToken;
            if (!TryGetKeyToken(virtualKey, out keyToken))
                return null;

            uint modifiers = 0;
            List<string> nameParts = new List<string>();
            List<string> displayParts = new List<string>();
            if (ctrl) { modifiers |= ModControl; nameParts.Add("Ctrl"); displayParts.Add("Ctrl"); }
            if (alt) { modifiers |= ModAlt; nameParts.Add("Alt"); displayParts.Add("Alt"); }
            if (shift) { modifiers |= ModShift; nameParts.Add("Shift"); displayParts.Add("Shift"); }
            if (win) { modifiers |= ModWin; nameParts.Add("Win"); displayParts.Add("Win"); }

            nameParts.Add(keyToken);
            displayParts.Add(KeyDisplayName(keyToken));
            return new HotkeySpec(
                string.Join("+", nameParts.ToArray()),
                string.Join(" + ", displayParts.ToArray()),
                modifiers,
                virtualKey);
        }

        public static bool IsSupportedKey(uint virtualKey)
        {
            string token;
            return TryGetKeyToken(virtualKey, out token);
        }

        /// <summary>键的显示名：空格沿用界面原有写法「空格」，方向键用箭头。</summary>
        public static string KeyDisplayName(string keyToken)
        {
            if (keyToken == "Space") return "空格";
            if (keyToken == "Up") return "↑";
            if (keyToken == "Down") return "↓";
            if (keyToken == "Left") return "←";
            if (keyToken == "Right") return "→";
            return keyToken;
        }

        private static bool TryResolveKeyToken(string token, out uint virtualKey, out string canonical)
        {
            virtualKey = 0;
            canonical = null;
            if (string.IsNullOrEmpty(token))
                return false;

            if (token.Length == 1)
            {
                char c = char.ToUpperInvariant(token[0]);
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))
                {
                    virtualKey = (uint)c;
                    canonical = c.ToString();
                    return true;
                }
                return false;
            }

            string lower = token.ToLowerInvariant();
            if (lower == "space" || lower == "空格") { virtualKey = 0x20; canonical = "Space"; return true; }
            if (lower == "tab") { virtualKey = 0x09; canonical = "Tab"; return true; }
            if (lower == "enter" || lower == "return") { virtualKey = 0x0D; canonical = "Enter"; return true; }
            if (lower == "backspace" || lower == "back") { virtualKey = 0x08; canonical = "Backspace"; return true; }
            if (lower == "insert") { virtualKey = 0x2D; canonical = "Insert"; return true; }
            if (lower == "delete" || lower == "del") { virtualKey = 0x2E; canonical = "Delete"; return true; }
            if (lower == "home") { virtualKey = 0x24; canonical = "Home"; return true; }
            if (lower == "end") { virtualKey = 0x23; canonical = "End"; return true; }
            if (lower == "pageup" || lower == "pgup") { virtualKey = 0x21; canonical = "PageUp"; return true; }
            if (lower == "pagedown" || lower == "pgdn") { virtualKey = 0x22; canonical = "PageDown"; return true; }
            if (lower == "up") { virtualKey = 0x26; canonical = "Up"; return true; }
            if (lower == "down") { virtualKey = 0x28; canonical = "Down"; return true; }
            if (lower == "left") { virtualKey = 0x25; canonical = "Left"; return true; }
            if (lower == "right") { virtualKey = 0x27; canonical = "Right"; return true; }

            if (lower.Length >= 2 && lower.Length <= 3 && lower[0] == 'f')
            {
                int n;
                if (int.TryParse(lower.Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out n)
                    && n >= 1 && n <= 24)
                {
                    virtualKey = (uint)(0x70 + n - 1);
                    canonical = "F" + n.ToString(CultureInfo.InvariantCulture);
                    return true;
                }
            }
            return false;
        }

        private static bool TryGetKeyToken(uint virtualKey, out string token)
        {
            token = null;
            if (virtualKey >= 0x41 && virtualKey <= 0x5A)
            {
                token = ((char)virtualKey).ToString();
                return true;
            }
            if (virtualKey >= 0x30 && virtualKey <= 0x39)
            {
                token = ((char)virtualKey).ToString();
                return true;
            }
            if (virtualKey >= 0x70 && virtualKey <= 0x87)
            {
                token = "F" + (virtualKey - 0x70 + 1).ToString(CultureInfo.InvariantCulture);
                return true;
            }
            switch (virtualKey)
            {
                case 0x20: token = "Space"; return true;
                case 0x09: token = "Tab"; return true;
                case 0x0D: token = "Enter"; return true;
                case 0x08: token = "Backspace"; return true;
                case 0x2D: token = "Insert"; return true;
                case 0x2E: token = "Delete"; return true;
                case 0x24: token = "Home"; return true;
                case 0x23: token = "End"; return true;
                case 0x21: token = "PageUp"; return true;
                case 0x22: token = "PageDown"; return true;
                case 0x26: token = "Up"; return true;
                case 0x28: token = "Down"; return true;
                case 0x25: token = "Left"; return true;
                case 0x27: token = "Right"; return true;
            }
            return false;
        }
    }
}
