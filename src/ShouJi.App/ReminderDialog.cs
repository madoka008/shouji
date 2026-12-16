using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using ShouJi.Core;

namespace ShouJi.App
{
    internal sealed class ReminderDialog : Form
    {
        private readonly Note _note;
        private DateTimePicker _picker;
        private Label _errorLabel;

        public bool Cleared { get; private set; }
        public DateTime? ResultUtc { get; private set; }

        public ReminderDialog(Note note)
        {
            _note = note;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            ClientSize = new Size(440, 304);
            BackColor = Theme.Bg;
            Font = Theme.BodyFont;
            DoubleBuffered = true;
            KeyPreview = true;
            Text = "设置提醒";
            BuildUi();
        }

        private void BuildUi()
        {
            BrandMark mark = new BrandMark();
            mark.Location = new Point(24, 16);
            mark.Size = new Size(24, 24);
            Controls.Add(mark);

            Label title = new Label();
            title.Text = "设置提醒";
            title.Font = Theme.SectionTitleFont;
            title.ForeColor = Theme.Text;
            title.BackColor = Theme.Bg;
            title.AutoSize = true;
            title.Location = new Point(56, 14);
            title.UseMnemonic = false;
            Controls.Add(title);

            PillButton close = MakeSmallGhost("×");
            close.Font = Theme.Font(12f, FontStyle.Regular);
            close.AccessibleName = "关闭";
            close.Location = new Point(392, 13);
            close.Size = new Size(28, 28);
            close.CornerRadius = 11;
            close.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(close);

            Label preview = new Label();
            preview.Text = PreviewText(_note.Text);
            preview.Font = Theme.SmallFont;
            preview.ForeColor = Theme.Muted;
            preview.BackColor = Theme.Bg;
            preview.AutoEllipsis = true;
            preview.Location = new Point(24, 52);
            preview.Size = new Size(392, 22);
            preview.UseMnemonic = false;
            Controls.Add(preview);

            Label timeLabel = new Label();
            timeLabel.Text = "提醒时间";
            timeLabel.Font = Theme.BodyBold;
            timeLabel.ForeColor = Theme.Text;
            timeLabel.BackColor = Theme.Bg;
            timeLabel.AutoSize = true;
            timeLabel.Location = new Point(24, 88);
            timeLabel.UseMnemonic = false;
            Controls.Add(timeLabel);

            _picker = new DateTimePicker();
            _picker.Name = "ReminderDateTimePicker";
            _picker.Font = Theme.Font(10.5f, FontStyle.Regular);
            _picker.Format = DateTimePickerFormat.Custom;
            _picker.CustomFormat = "yyyy年M月d日 HH:mm";
            _picker.Location = new Point(24, 114);
            _picker.Size = new Size(250, 28);
            _picker.Value = InitialTime();
            _picker.ValueChanged += delegate { _errorLabel.Text = string.Empty; };
            Controls.Add(_picker);

            PillButton oneHour = MakeSmallGhost("1 小时后");
            oneHour.Location = new Point(24, 154);
            oneHour.Size = new Size(92, 30);
            oneHour.Click += delegate
            {
                DateTime t = DateTime.Now.AddHours(1);
                _picker.Value = new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0);
            };
            Controls.Add(oneHour);

            PillButton tomorrow = MakeSmallGhost("明天 09:00");
            tomorrow.Location = new Point(122, 154);
            tomorrow.Size = new Size(104, 30);
            tomorrow.Click += delegate
            {
                DateTime tomorrowDate = DateTime.Today.AddDays(1);
                _picker.Value = tomorrowDate.AddHours(9);
            };
            Controls.Add(tomorrow);

            _errorLabel = new Label();
            _errorLabel.Font = Theme.SmallFont;
            _errorLabel.ForeColor = Theme.Danger;
            _errorLabel.BackColor = Theme.Bg;
            _errorLabel.AutoEllipsis = true;
            _errorLabel.Location = new Point(24, 202);
            _errorLabel.Size = new Size(392, 20);
            _errorLabel.UseMnemonic = false;
            Controls.Add(_errorLabel);

            PillButton cancel = ButtonStyles.MakeGhost("取消", Theme.ButtonFont);
            cancel.Location = new Point(246, 244);
            cancel.Size = new Size(76, 36);
            cancel.CornerRadius = 10;
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            PillButton save = ButtonStyles.MakePrimary("保存提醒", Theme.ButtonBold);
            save.Name = "SaveReminderButton";
            save.Location = new Point(330, 244);
            save.Size = new Size(86, 36);
            save.CornerRadius = 10;
            save.Click += delegate { AcceptReminder(); };
            Controls.Add(save);

            if (_note.RemindAtUtc.HasValue)
            {
                PillButton clear = ButtonStyles.MakeGhost("清除提醒", Theme.SmallFont);
                clear.ForeColor = Theme.Danger;
                ButtonStyles.Danger(clear);
                clear.Location = new Point(24, 244);
                clear.Size = new Size(92, 36);
                clear.CornerRadius = 10;
                clear.Click += delegate
                {
                    Cleared = true;
                    ResultUtc = null;
                    DialogResult = DialogResult.OK;
                    Close();
                };
                Controls.Add(clear);
            }

            Label hint = new Label();
            hint.Text = "到点后会在屏幕右下角弹出提醒。";
            hint.Font = Theme.TinyFont;
            hint.ForeColor = Theme.Subtle;
            hint.BackColor = Theme.Bg;
            hint.AutoSize = true;
            hint.Location = new Point(24, 222);
            hint.UseMnemonic = false;
            Controls.Add(hint);
        }

        private PillButton MakeSmallGhost(string text)
        {
            PillButton button = ButtonStyles.MakeGhost(text, Theme.SmallFont);
            button.Size = new Size(76, 30);
            button.CornerRadius = 10;
            return button;
        }

        private DateTime InitialTime()
        {
            if (_note.RemindAtUtc.HasValue)
            {
                DateTime existing = _note.RemindAtUtc.Value.ToLocalTime();
                if (existing > DateTime.Now)
                    return existing;
            }
            DateTime t = DateTime.Now.AddHours(1);
            int addMinutes = (5 - (t.Minute % 5)) % 5;
            t = t.AddMinutes(addMinutes);
            return new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0);
        }

        private static string PreviewText(string text)
        {
            string preview = (text ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Trim();
            if (preview.Length > 46)
                preview = preview.Substring(0, 45).TrimEnd() + "…";
            return "记录：" + preview;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.TryRoundWindow(Handle);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void AcceptReminder()
        {
            DateTime selected = _picker.Value;
            if (selected <= DateTime.Now)
            {
                _errorLabel.Text = "请选择一个未来的时间。";
                _picker.Focus();
                return;
            }
            Cleared = false;
            ResultUtc = selected.ToUniversalTime();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
