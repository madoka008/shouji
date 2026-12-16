using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShouJi.App
{
    internal static class NativeMethods
    {
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_WIN = 0x0008;
        public const uint MOD_NOREPEAT = 0x4000;

        public const int WM_HOTKEY = 0x0312;
        public const int WM_EXITSIZEMOVE = 0x0232;
        public const uint WM_NCLBUTTONDOWN = 0xA1;
        public const int HTCAPTION = 2;

        public const int WM_APP_SHOW_MAIN = 0x8000 + 0x101;
        public const int WM_APP_SHOW_CAPTURE = 0x8000 + 0x102;

        public const int HOTKEY_ID = 0x5101;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ReleaseCapture();

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hWnd, int attribute, ref int value, int size);

        public static void BeginWindowDrag(Form form)
        {
            if (form == null || !form.IsHandleCreated)
                return;
            ReleaseCapture();
            SendMessage(form.Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
        }

        /// <summary>Windows 11 的圆角；系统不支持时静默忽略。</summary>
        public static void TryRoundWindow(IntPtr handle)
        {
            if (handle == IntPtr.Zero)
                return;
            try
            {
                int preference = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(handle, 33, ref preference, sizeof(int));
            }
            catch
            {
            }
        }
    }
}
