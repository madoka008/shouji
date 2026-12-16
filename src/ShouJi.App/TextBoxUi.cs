using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ShouJi.App
{
    /// <summary>
    /// Win32 多行文本框只把 CRLF 当换行；内部记录统一存 LF，所以显示前要转换。
    /// 另外按需显示滚动条，短文本不要一直占一条竖条。
    /// </summary>
    internal static class TextBoxUi
    {
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ShowScrollBar(IntPtr hWnd, int wBar, bool bShow);

        public static string ToDisplayText(string storedText)
        {
            if (string.IsNullOrEmpty(storedText))
                return string.Empty;
            return storedText.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");
        }

        public static void RefreshScrollBar(TextBox box)
        {
            if (box == null || box.IsDisposed || !box.Multiline)
                return;
            if (!box.IsHandleCreated)
                return;
            int width = Math.Max(24, box.ClientSize.Width - 2);
            Size measured;
            try
            {
                measured = TextRenderer.MeasureText(
                    box.Text ?? string.Empty,
                    box.Font,
                    new Size(width, int.MaxValue),
                    TextFormatFlags.TextBoxControl | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            }
            catch
            {
                return;
            }
            bool needed = measured.Height > box.ClientSize.Height + 1;
            try { ShowScrollBar(box.Handle, 1, needed); }
            catch { }
        }
    }
}
