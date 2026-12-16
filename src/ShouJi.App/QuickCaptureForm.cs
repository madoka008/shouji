using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ShouJi.Core;

namespace ShouJi.App
{
    internal sealed class QuickCaptureForm : Form
    {
        private readonly ShouJiApplicationContext _app;
        private TextBox _textBox;
        private Label _placeholder;
        private Label _footerHint;
        private Label _statusLabel;
        private PillButton _saveButton;
        private PillButton _closeButton;
        private Timer _draftTimer;
        private Timer _hideTimer;
        private bool _suppressTextEvents;
        private int _shownTick;

        public QuickCaptureForm(ShouJiApplicationContext app)
        {
            _app = app;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            ClientSize = new Size(560, 292);
            BackColor = Theme.Bg;
            Font = Theme.BodyFont;
            DoubleBuffered = true;
            KeyPreview = true;
            Text = "随手记 · 记一笔";

            BuildUi();
            SetupTimers();
            LoadDraft();
        }

        private void BuildUi()
        {
            BrandMark mark = new BrandMark();
            mark.Location = new Point(20, 15);
            mark.Size = new Size(24, 24);
            mark.Cursor = Cursors.SizeAll;
            mark.MouseDown += DragMouseDown;
            Controls.Add(mark);

            Label title = new Label();
            title.Text = "记一笔";
            title.Font = Theme.SectionTitleFont;
            title.ForeColor = Theme.Text;
            title.BackColor = Theme.Bg;
            title.AutoSize = true;
            title.Location = new Point(50, 14);
            title.UseMnemonic = false;
            title.Cursor = Cursors.SizeAll;
            title.MouseDown += DragMouseDown;
            Controls.Add(title);

            Label hintTop = new Label();
            hintTop.Text = "随手记";
            hintTop.Font = Theme.SmallFont;
            hintTop.ForeColor = Theme.Subtle;
            hintTop.BackColor = Theme.Bg;
            hintTop.AutoSize = true;
            hintTop.Location = new Point(120, 16);
            hintTop.UseMnemonic = false;
            Controls.Add(hintTop);

            _closeButton = new PillButton();
            _closeButton.Text = "×";
            _closeButton.Font = Theme.Font(12f, FontStyle.Regular);
            _closeButton.CornerRadius = 11;
            _closeButton.TabStop = false;
            ButtonStyles.Ghost(_closeButton);
            _closeButton.HoverColor = Theme.Border;
            _closeButton.AccessibleName = "收起";
            _closeButton.Location = new Point(514, 12);
            _closeButton.Size = new Size(28, 28);
            _closeButton.Click += delegate { HideCapture(); };
            Controls.Add(_closeButton);

            RoundedPanel editorPanel = new RoundedPanel();
            editorPanel.BackColor = Theme.Surface;
            editorPanel.CornerRadius = 14;
            editorPanel.BorderColor = Theme.Border;
            editorPanel.BorderWidth = 1f;
            editorPanel.Location = new Point(16, 48);
            editorPanel.Size = new Size(528, 176);
            Controls.Add(editorPanel);

            _textBox = new TextBox();
            _textBox.Name = "CaptureTextBox";
            _textBox.AccessibleName = "速记内容";
            _textBox.Multiline = true;
            _textBox.AcceptsReturn = true;
            _textBox.ScrollBars = ScrollBars.Vertical;
            _textBox.BorderStyle = BorderStyle.None;
            _textBox.BackColor = Theme.Surface;
            _textBox.ForeColor = Theme.Text;
            _textBox.Font = Theme.CaptureFont;
            _textBox.Location = new Point(14, 13);
            _textBox.Size = new Size(500, 150);
            _textBox.TabIndex = 0;
            _textBox.TextChanged += OnTextBoxTextChanged;
            _textBox.KeyDown += OnTextBoxKeyDown;
            editorPanel.Controls.Add(_textBox);

            _placeholder = new Label();
            _placeholder.Text = "想到什么，先记下来…";
            _placeholder.Font = Theme.CaptureFont;
            _placeholder.ForeColor = Theme.Subtle;
            _placeholder.BackColor = Theme.Surface;
            _placeholder.AutoSize = true;
            _placeholder.Location = new Point(16, 16);
            _placeholder.UseMnemonic = false;
            _placeholder.Cursor = Cursors.IBeam;
            _placeholder.Click += delegate { _textBox.Focus(); };
            editorPanel.Controls.Add(_placeholder);
            _placeholder.BringToFront();

            _footerHint = new Label();
            _footerHint.Font = Theme.TinyFont;
            _footerHint.ForeColor = Theme.Muted;
            _footerHint.BackColor = Theme.Bg;
            _footerHint.AutoEllipsis = true;
            _footerHint.Location = new Point(20, 242);
            _footerHint.Size = new Size(336, 20);
            _footerHint.UseMnemonic = false;
            Controls.Add(_footerHint);

            _statusLabel = new Label();
            _statusLabel.Font = Theme.SmallFont;
            _statusLabel.ForeColor = Theme.Success;
            _statusLabel.BackColor = Theme.Bg;
            _statusLabel.TextAlign = ContentAlignment.MiddleRight;
            _statusLabel.AutoEllipsis = true;
            _statusLabel.Location = new Point(360, 242);
            _statusLabel.Size = new Size(92, 20);
            _statusLabel.UseMnemonic = false;
            Controls.Add(_statusLabel);

            _saveButton = ButtonStyles.MakePrimary("保存", Theme.ButtonBold);
            _saveButton.Name = "SaveNoteButton";
            _saveButton.Location = new Point(458, 234);
            _saveButton.Size = new Size(86, 36);
            _saveButton.CornerRadius = 11;
            _saveButton.TabIndex = 1;
            _saveButton.Click += delegate { SaveCurrent(); };
            Controls.Add(_saveButton);

            MouseDown += DragMouseDown;
            UpdateFooterHint();
        }

        private void SetupTimers()
        {
            _draftTimer = new Timer();
            _draftTimer.Interval = 250;
            _draftTimer.Tick += delegate
            {
                _draftTimer.Stop();
                SaveDraftNow();
            };

            _hideTimer = new Timer();
            _hideTimer.Interval = 420;
            _hideTimer.Tick += delegate
            {
                _hideTimer.Stop();
                if (_textBox.TextLength == 0)
                    HideCapture();
            };
        }

        private void LoadDraft()
        {
            try
            {
                if (!File.Exists(_app.DraftPath))
                    return;
                string draft = File.ReadAllText(_app.DraftPath, new UTF8Encoding(false));
                if (draft.Length == 0)
                    return;
                SetTextSilently(draft);
                _textBox.SelectionStart = _textBox.TextLength;
                _textBox.SelectionLength = 0;
            }
            catch (Exception ex)
            {
                AppLog.Error("读取速记草稿失败", ex);
            }
        }

        private void DragMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                NativeMethods.BeginWindowDrag(this);
        }

        private void OnTextBoxTextChanged(object sender, EventArgs e)
        {
            if (_suppressTextEvents)
                return;
            _placeholder.Visible = _textBox.TextLength == 0;
            _statusLabel.Text = string.Empty;
            UpdateFooterHint();
            TextBoxUi.RefreshScrollBar(_textBox);
            if (_hideTimer != null)
                _hideTimer.Stop();
            if (_draftTimer != null)
            {
                _draftTimer.Stop();
                _draftTimer.Start();
            }
        }

        private void OnTextBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                HideCapture();
                return;
            }
            if (e.KeyCode == Keys.Enter && (ModifierKeys & Keys.Shift) != Keys.Shift)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                SaveCurrent();
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                HideCapture();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.TryRoundWindow(Handle);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            TextBoxUi.RefreshScrollBar(_textBox);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (!Visible || _app.IsExiting)
                return;
            if (unchecked(Environment.TickCount - _shownTick) < 300)
                return;
            HideCapture();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (!_app.IsExiting)
                SaveDraftNow();
            base.OnFormClosed(e);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible)
            {
                if (_hideTimer != null)
                    _hideTimer.Stop();
                if (_draftTimer != null)
                    _draftTimer.Stop();
                SaveDraftNow();
            }
        }

        private void UpdateFooterHint()
        {
            int count = _textBox == null ? 0 : _textBox.TextLength;
            _footerHint.Text = "Enter 保存 · Shift+Enter 换行 · Esc 收起 · "
                               + count.ToString() + " 字";
        }

        private void SetTextSilently(string text)
        {
            _suppressTextEvents = true;
            try
            {
                _textBox.Text = text ?? string.Empty;
            }
            finally
            {
                _suppressTextEvents = false;
            }
            _placeholder.Visible = _textBox.TextLength == 0;
            UpdateFooterHint();
            TextBoxUi.RefreshScrollBar(_textBox);
        }

        public void ShowCapture()
        {
            _hideTimer.Stop();
            if (!Visible)
            {
                _shownTick = Environment.TickCount;
                Show();
                PositionOnActiveScreen();
            }
            else
            {
                _shownTick = Environment.TickCount;
            }
            BringToFront();
            Activate();
            _textBox.Focus();
            _textBox.SelectionStart = _textBox.TextLength;
            _textBox.SelectionLength = 0;
            _placeholder.Visible = _textBox.TextLength == 0;
            TextBoxUi.RefreshScrollBar(_textBox);
        }

        private void PositionOnActiveScreen()
        {
            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            int x = area.X + (area.Width - Width) / 2;
            int y = area.Y + (int)(area.Height * 0.18);
            if (y < area.Top + 20)
                y = area.Top + 20;
            if (y + Height > area.Bottom - 16)
                y = area.Bottom - Height - 16;
            if (x < area.Left + 16)
                x = area.Left + 16;
            Location = new Point(x, Math.Max(area.Top + 16, y));
        }

        public void HideCapture()
        {
            if (!Visible)
                return;
            if (_hideTimer != null)
                _hideTimer.Stop();
            if (_draftTimer != null)
                _draftTimer.Stop();
            SaveDraftNow();
            Hide();
        }

        private void SaveCurrent()
        {
            if (string.IsNullOrWhiteSpace(_textBox.Text))
            {
                _statusLabel.ForeColor = Theme.AccentDark;
                _statusLabel.Text = "先写点什么吧";
                _textBox.Focus();
                return;
            }

            try
            {
                _app.Notes.Add(_textBox.Text);
            }
            catch (Exception ex)
            {
                AppLog.Error("保存速记失败", ex);
                _statusLabel.ForeColor = Theme.Danger;
                _statusLabel.Text = "保存失败";
                MessageBox.Show(this, "保存失败：\n" + ex.Message, "随手记",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _draftTimer.Stop();
            _suppressTextEvents = true;
            try
            {
                _textBox.Text = string.Empty;
            }
            finally
            {
                _suppressTextEvents = false;
            }
            _placeholder.Visible = true;
            UpdateFooterHint();
            _statusLabel.ForeColor = Theme.Success;
            _statusLabel.Text = "已记下";
            TryDeleteDraft();
            _hideTimer.Stop();
            _hideTimer.Start();
        }

        public void SaveDraftForExit()
        {
            if (_draftTimer != null)
                _draftTimer.Stop();
            if (_hideTimer != null)
                _hideTimer.Stop();
            SaveDraftNow();
        }

        private void SaveDraftNow()
        {
            if (_textBox == null)
                return;
            try
            {
                if (_textBox.TextLength == 0)
                {
                    TryDeleteDraft();
                }
                else
                {
                    File.WriteAllText(_app.DraftPath, _textBox.Text, new UTF8Encoding(false));
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("保存速记草稿失败", ex);
            }
        }

        private void TryDeleteDraft()
        {
            try
            {
                if (File.Exists(_app.DraftPath))
                    File.Delete(_app.DraftPath);
            }
            catch (Exception ex)
            {
                AppLog.Error("删除速记草稿失败", ex);
            }
        }
    }
}
