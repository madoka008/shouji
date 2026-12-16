using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ShouJi.Core;

namespace ShouJi.App
{
    internal sealed class StickyNoteForm : Form
    {
        private readonly ShouJiApplicationContext _app;
        private string _noteId;
        private TextBox _textBox;
        private Label _caption;
        private Label _tip;
        private ContextMenuStrip _menu;
        private Color _noteColor;
        private bool _allowClose;
        private bool _applyingNote;
        private bool _savingPosition;
        private StickyManager _owner;
        private System.Windows.Forms.Timer _showTimer;

        public event EventHandler ClosedByAnyReason;

        public StickyNoteForm(ShouJiApplicationContext app, Note note, StickyManager owner)
        {
            _app = app;
            _owner = owner;
            _noteId = note.Id;
            _noteColor = PickColor(note.Id);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            ClientSize = new Size(300, 200);
            BackColor = _noteColor;
            Font = Theme.BodyFont;
            DoubleBuffered = true;
            Text = "随手记便签";
            ShowIcon = false;
            Opacity = 0;

            BuildUi();
            ApplyNote(note);
        }

        private void BuildUi()
        {
            _caption = new Label();
            _caption.Text = "随手记";
            _caption.Font = Theme.TinyFont;
            _caption.ForeColor = Color.FromArgb(150, Theme.Text);
            _caption.BackColor = _noteColor;
            _caption.AutoSize = true;
            _caption.Location = new Point(14, 9);
            _caption.UseMnemonic = false;
            _caption.MouseDown += DragMouseDown;
            Controls.Add(_caption);

            PillButton close = new PillButton();
            close.Text = "×";
            close.Font = Theme.Font(11.5f, FontStyle.Regular);
            close.BackColor = Color.Transparent;
            close.FillColor = Color.Transparent;
            close.HoverColor = Color.FromArgb(28, Theme.Text);
            close.PressedColor = Color.FromArgb(45, Theme.Text);
            close.TextColor = Color.FromArgb(150, Theme.Text);
            close.CornerRadius = 10;
            close.TabStop = false;
            close.AccessibleName = "收回便签";
            close.Location = new Point(264, 4);
            close.Size = new Size(28, 28);
            close.Click += delegate { UnpinByUser(); };
            Controls.Add(close);

            _textBox = new TextBox();
            _textBox.Name = "StickyNoteTextBox";
            _textBox.AccessibleName = "便签内容";
            _textBox.Multiline = true;
            _textBox.ReadOnly = true;
            _textBox.BorderStyle = BorderStyle.None;
            _textBox.BackColor = _noteColor;
            _textBox.ForeColor = Theme.Text;
            _textBox.Font = Theme.Font(10.8f, FontStyle.Regular);
            _textBox.Location = new Point(14, 34);
            _textBox.Size = new Size(272, 138);
            _textBox.ScrollBars = ScrollBars.Vertical;
            _textBox.WordWrap = true;
            _textBox.TabIndex = 0;
            _textBox.ShortcutsEnabled = true;
            _textBox.HideSelection = false;
            _textBox.DoubleClick += delegate { _app.ShowMain(_noteId); };
            _textBox.MouseWheel += delegate(object sender, MouseEventArgs e)
            {
                // 只读 TextBox 默认也能滚动；这里无需额外逻辑，保留事件避免空滚动。
            };
            Controls.Add(_textBox);

            _tip = new Label();
            _tip.Text = "双击查看 · 右键更多";
            _tip.Font = Theme.TinyFont;
            _tip.ForeColor = Color.FromArgb(135, Theme.Text);
            _tip.BackColor = _noteColor;
            _tip.AutoSize = true;
            _tip.Location = new Point(14, 176);
            _tip.UseMnemonic = false;
            _tip.MouseDown += DragMouseDown;
            Controls.Add(_tip);

            _menu = new ContextMenuStrip();
            _menu.Font = Theme.BodyFont;
            ToolStripMenuItem editItem = new ToolStripMenuItem("编辑记录…");
            editItem.Click += delegate { EditNote(); };
            _menu.Items.Add(editItem);
            ToolStripMenuItem openItem = new ToolStripMenuItem("在随手记中查看");
            openItem.Click += delegate { _app.ShowMain(_noteId); };
            _menu.Items.Add(openItem);
            _menu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem unpinItem = new ToolStripMenuItem("收回便签");
            unpinItem.Click += delegate { UnpinByUser(); };
            _menu.Items.Add(unpinItem);
            ContextMenuStrip = _menu;
            _textBox.ContextMenuStrip = _menu;

            MouseDown += DragMouseDown;
            MouseUp += delegate
            {
                if (_showTimer != null)
                    _showTimer.Stop();
            };

            _showTimer = new System.Windows.Forms.Timer();
            _showTimer.Interval = 120;
            _showTimer.Tick += delegate
            {
                _showTimer.Stop();
                Opacity = 1;
            };
        }

        private static Color PickColor(string id)
        {
            Color[] palette = new Color[]
            {
                Color.FromArgb(255, 244, 201),
                Color.FromArgb(229, 244, 229),
                Color.FromArgb(229, 240, 252),
                Color.FromArgb(252, 232, 224),
                Color.FromArgb(238, 232, 250)
            };
            unchecked
            {
                int hash = 17;
                if (id != null)
                {
                    for (int i = 0; i < id.Length; i++)
                        hash = hash * 31 + id[i];
                }
                return palette[(hash & 0x7fffffff) % palette.Length];
            }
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

        public void ApplyNote(Note note)
        {
            if (note == null)
                return;
            _applyingNote = true;
            try
            {
                _noteId = note.Id;
                string desired = TextBoxUi.ToDisplayText(note.Text);
                if (!string.Equals(_textBox.Text, desired, StringComparison.Ordinal))
                {
                    _textBox.Text = desired;
                    _textBox.SelectionStart = 0;
                    _textBox.SelectionLength = 0;
                    TextBoxUi.RefreshScrollBar(_textBox);
                }
            }
            finally
            {
                _applyingNote = false;
            }
        }

        private void DragMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                NativeMethods.BeginWindowDrag(this);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == NativeMethods.WM_EXITSIZEMOVE && !_applyingNote && !_savingPosition && Visible)
                SavePosition();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            TextBoxUi.RefreshScrollBar(_textBox);
        }

        private void SavePosition()
        {
            if (_savingPosition || _app.IsExiting)
                return;
            _savingPosition = true;
            try
            {
                _app.Notes.SetStickyPosition(_noteId, Left, Top);
            }
            catch (Exception ex)
            {
                AppLog.Error("保存便签位置失败", ex);
            }
            finally
            {
                _savingPosition = false;
            }
        }

        private void EditNote()
        {
            Note note = _app.Notes.Get(_noteId);
            if (note == null)
                return;
            using (NoteEditorDialog dialog = new NoteEditorDialog(_app, note))
                dialog.ShowDialog(this);
        }

        private void UnpinByUser()
        {
            try
            {
                _app.Notes.SetPinned(_noteId, false);
            }
            catch (Exception ex)
            {
                AppLog.Error("收回便签失败", ex);
                MessageBox.Show(this, "收回便签失败：\n" + ex.Message, "随手记",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public void CloseFromManager()
        {
            _allowClose = true;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowClose && !_app.IsExiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                UnpinByUser();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_showTimer != null)
            {
                _showTimer.Stop();
                _showTimer.Dispose();
                _showTimer = null;
            }
            if (_menu != null)
            {
                _menu.Dispose();
                _menu = null;
            }
            EventHandler handler = ClosedByAnyReason;
            if (handler != null)
                handler(this, EventArgs.Empty);
            base.OnFormClosed(e);
        }
    }
}
