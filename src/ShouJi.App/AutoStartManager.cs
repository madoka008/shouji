using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ShouJi.App
{
    internal static class AutoStartManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "ShouJiNote";

        public static bool IsEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
            {
                if (key == null)
                    return false;
                object value = key.GetValue(ValueName);
                return value != null && !string.IsNullOrWhiteSpace(value.ToString());
            }
        }

        public static void SetEnabled(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
            {
                if (key == null)
                    throw new InvalidOperationException("无法打开当前用户的启动项注册表位置。");
                if (enabled)
                {
                    string command = "\"" + Application.ExecutablePath + "\" --background";
                    key.SetValue(ValueName, command, RegistryValueKind.String);
                }
                else
                {
                    if (key.GetValue(ValueName) != null)
                        key.DeleteValue(ValueName, false);
                }
            }
        }
    }
}
