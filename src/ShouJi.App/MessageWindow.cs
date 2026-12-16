using System;
using System.Windows.Forms;

namespace ShouJi.App
{
    /// <summary>接收全局快捷键和跨进程唤醒消息的隐藏窗口。</summary>
    internal sealed class MessageWindow : NativeWindow
    {
        private readonly ShouJiApplicationContext _context;

        public MessageWindow(ShouJiApplicationContext context)
        {
            _context = context;
            CreateParams cp = new CreateParams();
            cp.Caption = "ShouJiMessageWindow";
            cp.X = 0;
            cp.Y = 0;
            cp.Width = 0;
            cp.Height = 0;
            cp.Style = 0;
            cp.ExStyle = 0;
            CreateHandle(cp);
        }

        public void PostShowMain()
        {
            NativeMethods.PostMessage(Handle, NativeMethods.WM_APP_SHOW_MAIN, IntPtr.Zero, IntPtr.Zero);
        }

        public void PostShowCapture()
        {
            NativeMethods.PostMessage(Handle, NativeMethods.WM_APP_SHOW_CAPTURE, IntPtr.Zero, IntPtr.Zero);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                if (m.WParam.ToInt32() == NativeMethods.HOTKEY_ID)
                    _context.OnGlobalHotkey();
                return;
            }
            if (m.Msg == NativeMethods.WM_APP_SHOW_MAIN)
            {
                _context.OnExternalShowMain();
                return;
            }
            if (m.Msg == NativeMethods.WM_APP_SHOW_CAPTURE)
            {
                _context.OnExternalShowCapture();
                return;
            }
            if (m.Msg == 0x0010) // WM_CLOSE：给脚本和安装/卸载器一个体面的退出方式
            {
                _context.ExitApplication();
                return;
            }
            base.WndProc(ref m);
        }
    }
}
