using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ShouJi.Core;

namespace ShouJi.App
{
    internal sealed class HotkeyOption
    {
        public string Name { get; private set; }
        public string DisplayName { get; private set; }
        public uint Modifiers { get; private set; }
        public uint VirtualKey { get; private set; }

        public HotkeyOption(string name, string displayName, uint modifiers, uint virtualKey)
        {
            Name = name;
            DisplayName = displayName;
            Modifiers = modifiers;
            VirtualKey = virtualKey;
        }
    }

    internal static class HotkeyOptions
    {
        public static readonly IList<HotkeyOption> All = Build();

        private static IList<HotkeyOption> Build()
        {
            List<HotkeyOption> list = new List<HotkeyOption>();
            list.Add(new HotkeyOption("Ctrl+Alt+N", "Ctrl + Alt + N",
                NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT, 0x4E));
            list.Add(new HotkeyOption("Ctrl+Shift+Space", "Ctrl + Shift + 空格",
                NativeMethods.MOD_CONTROL | NativeMethods.MOD_SHIFT, 0x20));
            list.Add(new HotkeyOption("Ctrl+Alt+Space", "Ctrl + Alt + 空格",
                NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT, 0x20));
            list.Add(new HotkeyOption("Alt+Shift+N", "Alt + Shift + N",
                NativeMethods.MOD_ALT | NativeMethods.MOD_SHIFT, 0x4E));
            return list;
        }

        public static HotkeyOption Find(string name)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (string.Equals(All[i].Name, name, StringComparison.OrdinalIgnoreCase))
                    return All[i];
            }
            return null;
        }

        /// <summary>先找 4 个预设，再按 "Ctrl+P" 之类的规范名解析用户自定义组合。</summary>
        public static HotkeyOption Resolve(string name)
        {
            HotkeyOption preset = Find(name);
            if (preset != null)
                return preset;
            return FromSpec(HotkeySpecs.Parse(name));
        }

        private static HotkeyOption FromSpec(HotkeySpec spec)
        {
            if (spec == null)
                return null;
            return new HotkeyOption(spec.Name, spec.DisplayName, spec.Modifiers, spec.VirtualKey);
        }

        /// <summary>把录制到的 WinForms 按键数据变成快捷键；失败时给出中文原因。</summary>
        public static HotkeyOption TryFromKeys(Keys keyData, out string error)
        {
            error = null;
            Keys modifiers = keyData & Keys.Modifiers;
            bool ctrl = (modifiers & Keys.Control) == Keys.Control;
            bool alt = (modifiers & Keys.Alt) == Keys.Alt;
            bool shift = (modifiers & Keys.Shift) == Keys.Shift;
            Keys code = keyData & Keys.KeyCode;

            if (!ctrl && !alt && !shift)
            {
                error = "自定义快捷键至少要按一个 Ctrl、Alt 或 Shift 修饰键（例如 Ctrl+P）。";
                return null;
            }

            HotkeySpec spec = HotkeySpecs.Create(ctrl, alt, shift, false, (uint)code);
            if (spec == null)
            {
                error = "这个按键不能做快捷键，请用字母、数字、F1–F24、空格等普通键。";
                return null;
            }
            return FromSpec(spec);
        }

        public static HotkeyOption Default
        {
            get { return All[0]; }
        }
    }

    internal sealed class HotkeyManager
    {
        private readonly IntPtr _windowHandle;
        private HotkeyOption _current;

        public HotkeyManager(IntPtr windowHandle)
        {
            _windowHandle = windowHandle;
        }

        public HotkeyOption Current
        {
            get { return _current; }
        }

        public bool TryRegister(HotkeyOption option, out string error)
        {
            if (option == null)
            {
                error = "无效的快捷键设置。";
                return false;
            }

            Unregister();
            bool ok = NativeMethods.RegisterHotKey(
                _windowHandle,
                NativeMethods.HOTKEY_ID,
                option.Modifiers | NativeMethods.MOD_NOREPEAT,
                option.VirtualKey);
            if (ok)
            {
                _current = option;
                error = null;
                return true;
            }

            int code = Marshal.GetLastWin32Error();
            string detail;
            try { detail = new Win32Exception(code).Message; }
            catch { detail = "错误代码 " + code; }
            error = "快捷键「" + option.DisplayName + "」注册失败：" + detail
                    + "。它可能被其他程序占用了。";
            return false;
        }

        public void Unregister()
        {
            if (_current != null)
            {
                try { NativeMethods.UnregisterHotKey(_windowHandle, NativeMethods.HOTKEY_ID); }
                catch { }
                _current = null;
            }
        }
    }
}
