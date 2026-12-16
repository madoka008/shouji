using System;
using System.Drawing;
using System.Windows.Forms;

namespace ShouJi.App
{
    /// <summary>不抢焦点的小通知：用于自动保存提示和到点提醒。</summary>
    internal sealed class ToastForm : Form
    {
        private readonly Timer _timer;
        private readonly Action _clickAction;
        private bool _clicked;

        public ToastForm(string title, string message, int durationMs, Action clickAction)
        {
            _clickAction = clickAction;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Theme.Surface;
            Font = Theme.BodyFont;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            ClientSize = new Size(376, 112);
            DoubleBuffered = true;
            Text = "随手记通知";

            Panel stripe = new Panel();
            stripe.BackColor = Theme.Accent;
            stripe.Location = new Point(0, 0);
            stripe.Size = new Size(5, 112);
            stripe.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            Controls.Add(stripe);

            Label titleLabel = new Label();
            titleLabel.Text = title;
            titleLabel.Font = Theme.SectionTitleFont;
            titleLabel.ForeColor = Theme.Text;
            titleLabel.BackColor = Theme.Surface;
            titleLabel.Location = new Point(22, 12);
            titleLabel.Size = new Size(330, 26);
            titleLabel.AutoEllipsis = true;
            titleLabel.UseMnemonic = false;
            Controls.Add(titleLabel);

            Label messageLabel = new Label();
            messageLabel.Text = message;
            messageLabel.Font = Theme.SmallFont;
            messageLabel.ForeColor = Theme.Muted;
            messageLabel.BackColor = Theme.Surface;
            messageLabel.Location = new Point(22, 40);
            messageLabel.Size = new Size(334, 42);
            messageLabel.AutoEllipsis = true;
            messageLabel.UseMnemonic = false;
            Controls.Add(messageLabel);

            Label hint = new Label();
            hint.Text = clickAction != null ? "点击查看" : "";
            hint.Font = Theme.TinyFont;
            hint.ForeColor = Theme.Accent;
            hint.BackColor = Theme.Surface;
            hint.Location = new Point(280, 84);
            hint.Size = new Size(78, 18);
            hint.TextAlign = ContentAlignment.MiddleRight;
            Controls.Add(hint);

            EventHandler onClick = delegate(object sender, EventArgs e) { HandleToastClick(); };
            Click += onClick;
            titleLabel.Click += onClick;
            messageLabel.Click += onClick;
            hint.Click += onClick;
            stripe.Click += onClick;

            _timer = new Timer();
            _timer.Interval = Math.Max(1200, durationMs);
            _timer.Tick += delegate(object sender, EventArgs e)
            {
                _timer.Stop();
                Close();
            };
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.TryRoundWindow(Handle);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(area.Right - Width - 20, area.Bottom - Height - 20);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _timer.Start();
        }

        private void HandleToastClick()
        {
            if (_clicked)
                return;
            _clicked = true;
            Action action = _clickAction;
            Close();
            if (action != null)
                action();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop();
            _timer.Dispose();
            base.OnFormClosed(e);
        }
    }
}
