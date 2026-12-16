using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using ShouJi.Core;

namespace ShouJi.App
{
    internal sealed class NoteEditorDialog : Form
    {
        private readonly ShouJiApplicationContext _app;
        private readonly string _noteId;
        private readonly string _originalText;
        private TextBox _textBox;
        private Label _errorLabel;
        private bool _decisionMade;

        public NoteEditorDialog(ShouJiApplicationContext app, Note note)
        {
            if (note == null)
                throw new ArgumentNullException("note");
            _app = app;
            _noteId = note.Id;
            _originalText = note.Text ?? string.Empty;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            ClientSize = new Size(640, 456);
            BackColor = Theme.Bg;
            Font = Theme.BodyFont;
            DoubleBuffered = true;
            KeyPreview = true;
            Text = "编辑记录";

            BuildUi(note);
        }

        private void BuildUi(Note note)
        {
            BrandMark mark = new BrandMark();
            mark.Location = new Point(24, 17);
            mark.Size = new Size(24, 24);
            Controls.Add(mark);

            Label title = new Label();
            title.Text = "编辑记录";
            title.Font = Theme.SectionTitleFont;
            title.ForeColor = Theme.Text;
            title.BackColor = Theme.Bg;
            title.AutoSize = true;
            title.Location = new Point(56, 15);
            title.UseMnemonic = false;
            Controls.Add(title);

            PillButton close = new PillButton();
            close.Text = "×";
            close.Font = Theme.Font(12f, FontStyle.Regular);
            close.CornerRadius = 11;
            close.TabStop = false;
            ButtonStyles.Ghost(close);
            close.HoverColor = Theme.Border;
            close.AccessibleName = "关闭";
            close.Location = new Point(592, 13);
            close.Size = new Size(28, 28);
            close.Click += delegate { AttemptClose(); };
            Controls.Add(close);

            Label meta = new Label();
            meta.Font = Theme.SmallFont;
            meta.ForeColor = Theme.Muted;
            meta.BackColor = Theme.Bg;
            meta.AutoSize = true;
            meta.Text = BuildMeta(note);
            meta.Location = new Point(24, 50);
            meta.UseMnemonic = false;
            Controls.Add(meta);

            RoundedPanel editorPanel = new RoundedPanel();
            editorPanel.BackColor = Theme.Surface;
            editorPanel.CornerRadius = 14;
            editorPanel.BorderColor = Theme.Border;
            editorPanel.BorderWidth = 1f;
            editorPanel.Location = new Point(24, 78);
            editorPanel.Size = new Size(592, 284);
            Controls.Add(editorPanel);

            _textBox = new TextBox();
            _textBox.Name = "EditNoteTextBox";
            _textBox.AccessibleName = "记录内容";
            _textBox.Multiline = true;
            _textBox.AcceptsReturn = true;
            _textBox.ScrollBars = ScrollBars.Vertical;
            _textBox.BorderStyle = BorderStyle.None;
            _textBox.BackColor = Theme.Surface;
            _textBox.ForeColor = Theme.Text;
            _textBox.Font = Theme.EditorFont;
            _textBox.Location = new Point(16, 14);
            _textBox.Size = new Size(560, 254);
            _textBox.Text = TextBoxUi.ToDisplayText(_originalText);
            _textBox.TextChanged += delegate
            {
                if (_errorLabel != null)
                    _errorLabel.Text = string.Empty;
                TextBoxUi.RefreshScrollBar(_textBox);
            };
            editorPanel.Controls.Add(_textBox);

            _errorLabel = new Label();
            _errorLabel.Font = Theme.SmallFont;
            _errorLabel.ForeColor = Theme.Danger;
            _errorLabel.BackColor = Theme.Bg;
            _errorLabel.AutoEllipsis = true;
            _errorLabel.Location = new Point(24, 372);
            _errorLabel.Size = new Size(360, 20);
            _errorLabel.UseMnemonic = false;
            Controls.Add(_errorLabel);

            Label hint = new Label();
            hint.Text = "Ctrl+S 保存 · Esc 取消";
            hint.Font = Theme.TinyFont;
            hint.ForeColor = Theme.Subtle;
            hint.BackColor = Theme.Bg;
            hint.Location = new Point(24, 404);
            hint.Size = new Size(260, 20);
            hint.UseMnemonic = false;
            Controls.Add(hint);

            PillButton cancel = ButtonStyles.MakeGhost("取消", Theme.ButtonFont);
            cancel.Location = new Point(404, 396);
            cancel.Size = new Size(86, 38);
            cancel.CornerRadius = 10;
            cancel.Click += delegate { AttemptClose(); };
            Controls.Add(cancel);

            PillButton save = ButtonStyles.MakePrimary("保存", Theme.ButtonBold);
            save.Name = "SaveEditedNoteButton";
            save.Location = new Point(500, 396);
            save.Size = new Size(116, 38);
            save.CornerRadius = 10;
            save.Click += delegate { TrySave(); };
            Controls.Add(save);
        }

        private string BuildMeta(Note note)
        {
            DateTime created = note.CreatedAtUtc.ToLocalTime();
            string meta = "记录于 " + created.ToString("yyyy年M月d日 HH:mm", CultureInfo.InvariantCulture);
            if (Math.Abs((note.UpdatedAtUtc - note.CreatedAtUtc).TotalSeconds) > 60)
                meta += " · 上次更新 " + note.UpdatedAtUtc.ToLocalTime().ToString("M月d日 HH:mm", CultureInfo.InvariantCulture);
            return meta;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.TryRoundWindow(Handle);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _textBox.Focus();
            _textBox.SelectionStart = _textBox.TextLength;
            _textBox.SelectionLength = 0;
            TextBoxUi.RefreshScrollBar(_textBox);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.S))
            {
                TrySave();
                return true;
            }
            if (keyData == Keys.Escape)
            {
                AttemptClose();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private static string NormalizeForCompare(string text)
        {
            if (text == null)
                return string.Empty;
            return text.Replace("\r\n", "\n").Replace('\r', '\n').TrimEnd();
        }

        private bool IsDirty
        {
            get { return NormalizeForCompare(_textBox.Text) != _originalText; }
        }

        private void AttemptClose()
        {
            if (IsDirty)
            {
                DialogResult answer = MessageBox.Show(this, "放弃对这条记录的修改吗？", "随手记",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes)
                    return;
            }
            _decisionMade = true;
            DialogResult = DialogResult.Cancel;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_decisionMade && e.CloseReason == CloseReason.UserClosing && IsDirty)
            {
                e.Cancel = true;
                AttemptClose();
                return;
            }
            base.OnFormClosing(e);
        }

        private void TrySave()
        {
            string normalized;
            try
            {
                normalized = NoteStore.NormalizeText(_textBox.Text);
            }
            catch (ArgumentException)
            {
                _errorLabel.Text = "记录内容不能为空。";
                _textBox.Focus();
                return;
            }

            if (normalized == _originalText)
            {
                _decisionMade = true;
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            try
            {
                _app.Notes.Update(_noteId, normalized);
            }
            catch (Exception ex)
            {
                AppLog.Error("保存编辑后的记录失败", ex);
                _errorLabel.Text = "保存失败：" + ex.Message;
                return;
            }

            _decisionMade = true;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
