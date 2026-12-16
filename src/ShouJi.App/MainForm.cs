using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using ShouJi.Core;

namespace ShouJi.App
{
    internal sealed class MainForm : Form
    {
        private readonly ShouJiApplicationContext _app;
        private readonly List<NoteListItem> _items = new List<NoteListItem>();

        private TextBox _searchBox;
        private Label _searchPlaceholder;
        private RoundedPanel _searchPanel;
        private Label _footerLabel;
        private Label _countLabel;
        private PillButton _captureButton;
        private PillButton _exportButton;
        private PillButton _settingsButton;
        private PillButton _minButton;
        private PillButton _closeButton;
        private PillButton _chipAll;
        private PillButton _chipPinned;
        private PillButton _chipArchived;
        private Label _titleLabel;
        private Label _taglineLabel;
        private BrandMark _brandMark;
        private ListBox _list;
        private RoundedPanel _detailCard;
        private Panel _detailBody;
        private EmptyStateControl _emptyState;
        private TextBox _previewBox;
        private Label _metaLabel;
        private Label _reminderMeta;
        private Panel _divider;
        private FlowLayoutPanel _actionsPanel;
        private PillButton _editButton;
        private PillButton _pinButton;
        private PillButton _remindButton;
        private PillButton _archiveButton;
        private PillButton _deleteButton;

        private NoteView _view = NoteView.All;
        private string _selectedId;
        private bool _reloading;
        private int _hoverIndex = -1;
        private bool _activatedOnce;

        private static readonly Font ListItemFont = Theme.Font(10.1f, FontStyle.Regular);

        public MainForm(ShouJiApplicationContext app)
        {
            _app = app;

            FormBorderStyle = FormBorderStyle.None;
            Text = "随手记";
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            ClientSize = new Size(960, 640);
            BackColor = Theme.Bg;
            Font = Theme.BodyFont;
            DoubleBuffered = true;
            KeyPreview = true;
            ShowInTaskbar = true;

            BuildUi();
            ReloadFromStore();
        }

        private void BuildUi()
        {
            _brandMark = new BrandMark();
            _brandMark.Location = new Point(28, 20);
            _brandMark.Size = new Size(34, 34);
            _brandMark.Cursor = Cursors.SizeAll;
            _brandMark.MouseDown += DragMouseDown;
            Controls.Add(_brandMark);

            _titleLabel = new Label();
            _titleLabel.Text = "随手记";
            _titleLabel.Font = Theme.TitleFont;
            _titleLabel.ForeColor = Theme.Text;
            _titleLabel.BackColor = Theme.Bg;
            _titleLabel.AutoSize = true;
            _titleLabel.Location = new Point(72, 13);
            _titleLabel.UseMnemonic = false;
            _titleLabel.Cursor = Cursors.SizeAll;
            _titleLabel.MouseDown += DragMouseDown;
            Controls.Add(_titleLabel);

            _taglineLabel = new Label();
            _taglineLabel.Text = "想到什么，先记下来";
            _taglineLabel.Font = Theme.SmallFont;
            _taglineLabel.ForeColor = Theme.Muted;
            _taglineLabel.BackColor = Theme.Bg;
            _taglineLabel.AutoSize = true;
            _taglineLabel.Location = new Point(74, 45);
            _taglineLabel.UseMnemonic = false;
            _taglineLabel.Cursor = Cursors.SizeAll;
            _taglineLabel.MouseDown += DragMouseDown;
            Controls.Add(_taglineLabel);

            _closeButton = MakeGlyphButton("×");
            _closeButton.Name = "CloseToTrayButton";
            _closeButton.AccessibleName = "关闭到托盘";
            _closeButton.TabStop = false;
            _closeButton.Location = new Point(900, 20);
            _closeButton.Size = new Size(32, 32);
            _closeButton.Click += delegate { _app.HideMainToTray(); };
            Controls.Add(_closeButton);

            _minButton = MakeGlyphButton("—");
            _minButton.Name = "MinimizeToTrayButton";
            _minButton.AccessibleName = "最小化到托盘";
            _minButton.TabStop = false;
            _minButton.Location = new Point(864, 20);
            _minButton.Size = new Size(32, 32);
            _minButton.Click += delegate { _app.HideMainToTray(); };
            Controls.Add(_minButton);

            _searchPanel = new RoundedPanel();
            _searchPanel.BackColor = Theme.Surface;
            _searchPanel.CornerRadius = 13;
            _searchPanel.BorderColor = Theme.Border;
            _searchPanel.BorderWidth = 1f;
            _searchPanel.Location = new Point(28, 82);
            _searchPanel.Size = new Size(568, 42);
            _searchPanel.Paint += delegate(object sender, PaintEventArgs e)
            {
                if (_searchBox.Focused)
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    RectangleF rect = new RectangleF(1f, 1f, _searchPanel.Width - 2f, _searchPanel.Height - 2f);
                    Theme.DrawRounded(e.Graphics, rect, _searchPanel.CornerRadius, Theme.Accent, 1.5f);
                }
            };
            Controls.Add(_searchPanel);

            _searchBox = new TextBox();
            _searchBox.Name = "SearchBox";
            _searchBox.AccessibleName = "搜索记录";
            _searchBox.BorderStyle = BorderStyle.None;
            _searchBox.BackColor = Theme.Surface;
            _searchBox.ForeColor = Theme.Text;
            _searchBox.Font = Theme.Font(10.5f, FontStyle.Regular);
            _searchBox.Location = new Point(16, 10);
            _searchBox.Size = new Size(458, 24);
            _searchBox.TabStop = true;
            _searchBox.TabIndex = 0;
            _searchBox.TextChanged += delegate
            {
                UpdateSearchPlaceholder();
                ReloadFromStore();
            };
            _searchBox.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape && _searchBox.TextLength > 0)
                {
                    _searchBox.Text = string.Empty;
                    e.SuppressKeyPress = true;
                }
            };
            _searchBox.Enter += delegate { _searchPanel.Invalidate(); };
            _searchBox.Leave += delegate { _searchPanel.Invalidate(); };
            _searchPanel.Controls.Add(_searchBox);

            _searchPlaceholder = new Label();
            _searchPlaceholder.Text = "搜索记录…";
            _searchPlaceholder.Font = _searchBox.Font;
            _searchPlaceholder.ForeColor = Theme.Subtle;
            _searchPlaceholder.BackColor = Theme.Surface;
            _searchPlaceholder.AutoSize = true;
            _searchPlaceholder.Location = new Point(16, 11);
            _searchPlaceholder.UseMnemonic = false;
            _searchPlaceholder.Cursor = Cursors.IBeam;
            _searchPlaceholder.Click += delegate { _searchBox.Focus(); };
            _searchPanel.Controls.Add(_searchPlaceholder);
            _searchPlaceholder.BringToFront();

            Label searchHint = new Label();
            searchHint.Text = "Ctrl+F";
            searchHint.Font = Theme.TinyFont;
            searchHint.ForeColor = Theme.Subtle;
            searchHint.BackColor = Theme.Surface;
            searchHint.TextAlign = ContentAlignment.MiddleRight;
            searchHint.Location = new Point(478, 12);
            searchHint.Size = new Size(74, 18);
            searchHint.UseMnemonic = false;
            _searchPanel.Controls.Add(searchHint);

            _captureButton = ButtonStyles.MakePrimary("＋ 记一笔", Theme.ButtonBold);
            _captureButton.Name = "CaptureButton";
            _captureButton.Location = new Point(608, 82);
            _captureButton.Size = new Size(108, 42);
            _captureButton.TabIndex = 1;
            _captureButton.Click += delegate { _app.ShowCapture(); };
            Controls.Add(_captureButton);

            _exportButton = ButtonStyles.MakeGhost("导出 Markdown", Theme.ButtonFont);
            _exportButton.Name = "ExportButton";
            _exportButton.Location = new Point(724, 82);
            _exportButton.Size = new Size(128, 42);
            _exportButton.TabIndex = 2;
            _exportButton.Click += delegate { ExportCurrentView(); };
            Controls.Add(_exportButton);

            _settingsButton = ButtonStyles.MakeGhost("设置", Theme.ButtonFont);
            _settingsButton.Name = "SettingsButton";
            _settingsButton.Location = new Point(860, 82);
            _settingsButton.Size = new Size(72, 42);
            _settingsButton.TabIndex = 3;
            _settingsButton.Click += delegate { _app.ShowSettings(); };
            Controls.Add(_settingsButton);

            _chipAll = ButtonStyles.MakeGhost("全部 0", Theme.SmallFont);
            _chipAll.Name = "FilterAllButton";
            _chipAll.Location = new Point(24, 136);
            _chipAll.Size = new Size(88, 32);
            _chipAll.CornerRadius = 16;
            _chipAll.TabIndex = 4;
            _chipAll.Click += delegate { SetView(NoteView.All); };
            Controls.Add(_chipAll);

            _chipPinned = ButtonStyles.MakeGhost("已贴桌面 0", Theme.SmallFont);
            _chipPinned.Name = "FilterPinnedButton";
            _chipPinned.Location = new Point(116, 136);
            _chipPinned.Size = new Size(120, 32);
            _chipPinned.CornerRadius = 16;
            _chipPinned.TabIndex = 5;
            _chipPinned.Click += delegate { SetView(NoteView.Pinned); };
            Controls.Add(_chipPinned);

            _chipArchived = ButtonStyles.MakeGhost("归档 0", Theme.SmallFont);
            _chipArchived.Name = "FilterArchivedButton";
            _chipArchived.Location = new Point(240, 136);
            _chipArchived.Size = new Size(88, 32);
            _chipArchived.CornerRadius = 16;
            _chipArchived.TabIndex = 6;
            _chipArchived.Click += delegate { SetView(NoteView.Archived); };
            Controls.Add(_chipArchived);

            _countLabel = new Label();
            _countLabel.Font = Theme.SmallFont;
            _countLabel.ForeColor = Theme.Muted;
            _countLabel.BackColor = Theme.Bg;
            _countLabel.TextAlign = ContentAlignment.MiddleRight;
            _countLabel.Location = new Point(620, 140);
            _countLabel.Size = new Size(312, 24);
            _countLabel.UseMnemonic = false;
            Controls.Add(_countLabel);

            _list = new ListBox();
            _list.Name = "NotesList";
            _list.AccessibleName = "记录列表";
            _list.Location = new Point(26, 180);
            _list.Size = new Size(308, 412);
            _list.BorderStyle = BorderStyle.None;
            _list.BackColor = Theme.Bg;
            _list.ForeColor = Theme.Text;
            _list.Font = Theme.BodyFont;
            _list.DrawMode = DrawMode.OwnerDrawFixed;
            _list.ItemHeight = 98;
            _list.IntegralHeight = false;
            _list.SelectionMode = SelectionMode.One;
            _list.HorizontalScrollbar = false;
            _list.ScrollAlwaysVisible = false;
            _list.TabIndex = 7;
            _list.DrawItem += ListDrawItem;
            _list.SelectedIndexChanged += OnListSelectionChanged;
            _list.DoubleClick += delegate { EditSelectedNote(); };
            _list.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    EditSelectedNote();
                }
            };
            _list.MouseMove += delegate(object sender, MouseEventArgs e)
            {
                int index = _list.IndexFromPoint(e.Location);
                if (index != _hoverIndex)
                {
                    _hoverIndex = index;
                    _list.Invalidate();
                }
            };
            _list.MouseLeave += delegate
            {
                if (_hoverIndex != -1)
                {
                    _hoverIndex = -1;
                    _list.Invalidate();
                }
            };
            Controls.Add(_list);

            _detailCard = new RoundedPanel();
            _detailCard.BackColor = Theme.Surface;
            _detailCard.CornerRadius = 16;
            _detailCard.BorderColor = Theme.Border;
            _detailCard.BorderWidth = 1f;
            _detailCard.Location = new Point(344, 180);
            _detailCard.Size = new Size(588, 412);
            Controls.Add(_detailCard);

            _detailBody = new Panel();
            _detailBody.Dock = DockStyle.Fill;
            _detailBody.BackColor = Theme.Surface;
            _detailBody.Margin = new Padding(0);
            _detailCard.Controls.Add(_detailBody);

            _metaLabel = new Label();
            _metaLabel.Font = Theme.SmallFont;
            _metaLabel.ForeColor = Theme.Muted;
            _metaLabel.BackColor = Theme.Surface;
            _metaLabel.AutoEllipsis = true;
            _metaLabel.Location = new Point(24, 18);
            _metaLabel.Size = new Size(348, 20);
            _metaLabel.UseMnemonic = false;
            _detailBody.Controls.Add(_metaLabel);

            _reminderMeta = new Label();
            _reminderMeta.Font = Theme.SmallFont;
            _reminderMeta.ForeColor = Theme.AccentDark;
            _reminderMeta.BackColor = Theme.Surface;
            _reminderMeta.TextAlign = ContentAlignment.MiddleRight;
            _reminderMeta.AutoEllipsis = true;
            _reminderMeta.Location = new Point(372, 18);
            _reminderMeta.Size = new Size(192, 20);
            _reminderMeta.UseMnemonic = false;
            _detailBody.Controls.Add(_reminderMeta);

            _previewBox = new TextBox();
            _previewBox.Name = "NotePreviewBox";
            _previewBox.AccessibleName = "记录内容";
            _previewBox.Multiline = true;
            _previewBox.ReadOnly = true;
            _previewBox.BorderStyle = BorderStyle.None;
            _previewBox.BackColor = Theme.Surface;
            _previewBox.ForeColor = Theme.Text;
            _previewBox.Font = Theme.EditorFont;
            _previewBox.Location = new Point(24, 48);
            _previewBox.Size = new Size(540, 278);
            _previewBox.ScrollBars = ScrollBars.Vertical;
            _previewBox.WordWrap = true;
            _previewBox.TabStop = false;
            _previewBox.HideSelection = false;
            _detailBody.Controls.Add(_previewBox);

            _divider = new Panel();
            _divider.BackColor = Theme.Border;
            _divider.Location = new Point(24, 338);
            _divider.Size = new Size(540, 1);
            _detailBody.Controls.Add(_divider);

            _actionsPanel = new FlowLayoutPanel();
            _actionsPanel.Location = new Point(24, 350);
            _actionsPanel.Size = new Size(540, 38);
            _actionsPanel.BackColor = Theme.Surface;
            _actionsPanel.FlowDirection = FlowDirection.LeftToRight;
            _actionsPanel.WrapContents = false;
            _actionsPanel.Padding = new Padding(0);
            _actionsPanel.Margin = new Padding(0);
            _detailBody.Controls.Add(_actionsPanel);

            _editButton = MakeActionButton("编辑", 72);
            ButtonStyles.Soft(_editButton);
            _editButton.Name = "EditNoteButton";
            _editButton.Click += delegate { EditSelectedNote(); };
            _actionsPanel.Controls.Add(_editButton);

            _pinButton = MakeActionButton("贴到桌面", 102);
            _pinButton.Name = "PinNoteButton";
            _pinButton.Click += delegate { TogglePinned(); };
            _actionsPanel.Controls.Add(_pinButton);

            _remindButton = MakeActionButton("提醒", 78);
            _remindButton.Name = "RemindNoteButton";
            _remindButton.Click += delegate { EditReminder(); };
            _actionsPanel.Controls.Add(_remindButton);

            _archiveButton = MakeActionButton("归档", 72);
            _archiveButton.Name = "ArchiveNoteButton";
            _archiveButton.Click += delegate { ToggleArchived(); };
            _actionsPanel.Controls.Add(_archiveButton);

            _deleteButton = MakeActionButton("删除", 72);
            ButtonStyles.Danger(_deleteButton);
            _deleteButton.Name = "DeleteNoteButton";
            _deleteButton.Click += delegate { DeleteSelectedNote(); };
            _actionsPanel.Controls.Add(_deleteButton);

            _emptyState = new EmptyStateControl();
            _emptyState.Dock = DockStyle.Fill;
            _emptyState.Visible = false;
            _detailCard.Controls.Add(_emptyState);

            _footerLabel = new Label();
            _footerLabel.Font = Theme.TinyFont;
            _footerLabel.ForeColor = Theme.Muted;
            _footerLabel.BackColor = Theme.Bg;
            _footerLabel.TextAlign = ContentAlignment.MiddleCenter;
            _footerLabel.AutoEllipsis = true;
            _footerLabel.Location = new Point(28, 604);
            _footerLabel.Size = new Size(904, 20);
            _footerLabel.UseMnemonic = false;
            _footerLabel.Text = "所有记录只保存在这台电脑 · 自动保留上一份备份";
            Controls.Add(_footerLabel);

            MouseDown += DragMouseDown;
        }

        private PillButton MakeGlyphButton(string glyph)
        {
            PillButton button = new PillButton();
            button.Text = glyph;
            button.Font = Theme.Font(12f, FontStyle.Regular);
            button.CornerRadius = 12;
            ButtonStyles.Ghost(button);
            button.HoverColor = Theme.Border;
            return button;
        }

        private PillButton MakeActionButton(string text, int width)
        {
            PillButton button = ButtonStyles.MakeGhost(text, Theme.ButtonFont);
            button.Size = new Size(width, 34);
            button.Margin = new Padding(0, 0, 7, 0);
            button.CornerRadius = 10;
            return button;
        }

        private void DragMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                NativeMethods.BeginWindowDrag(this);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.TryRoundWindow(Handle);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            try
            {
                using (Graphics g = CreateGraphics())
                {
                    float scale = g.DpiX / 96f;
                    _list.ItemHeight = (int)Math.Round(98f * scale);
                }
            }
            catch
            {
            }
            ReloadFromStore();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (!_activatedOnce)
            {
                _activatedOnce = true;
                BeginInvoke(new Action(delegate { _searchBox.Focus(); }));
            }
        }

        public void ShowMainForm()
        {
            if (!Visible)
                Show();
            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        protected override void WndProc(ref Message m)
        {
            // 先于 WinForms 的 FormClosing 状态机处理 WM_CLOSE：
            // 让窗口只是隐藏，之后 Show() 才能可靠地再次显示。
            if (m.Msg == 0x0010 && !_app.IsExiting) // WM_CLOSE
            {
                _app.HideMainToTray();
                return;
            }
            base.WndProc(ref m);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.F))
            {
                _searchBox.Focus();
                _searchBox.SelectAll();
                return true;
            }
            if (keyData == (Keys.Control | Keys.N))
            {
                _app.ShowCapture();
                return true;
            }
            if (keyData == (Keys.Control | Keys.E))
            {
                ExportCurrentView();
                return true;
            }
            if (keyData == (Keys.Control | Keys.S))
            {
                RefreshAfterStoreChange();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void RefreshAfterStoreChange()
        {
            ReloadFromStore();
        }

        private void UpdateSearchPlaceholder()
        {
            if (_searchPlaceholder != null)
                _searchPlaceholder.Visible = _searchBox.TextLength == 0;
        }

        private void SetView(NoteView view)
        {
            if (_view == view)
                return;
            _view = view;
            ReloadFromStore();
        }

        private void UpdateChipStyles()
        {
            ButtonStyles.Chip(_chipAll, _view == NoteView.All);
            ButtonStyles.Chip(_chipPinned, _view == NoteView.Pinned);
            ButtonStyles.Chip(_chipArchived, _view == NoteView.Archived);
        }

        private void UpdateChipCounts(int shownCount, string query)
        {
            _chipAll.Text = "全部 " + _app.Notes.Count(NoteView.All).ToString(CultureInfo.InvariantCulture);
            _chipPinned.Text = "已贴桌面 " + _app.Notes.Count(NoteView.Pinned).ToString(CultureInfo.InvariantCulture);
            _chipArchived.Text = "归档 " + _app.Notes.Count(NoteView.Archived).ToString(CultureInfo.InvariantCulture);

            bool searching = !string.IsNullOrWhiteSpace(query);
            if (searching)
                _countLabel.Text = "找到 " + shownCount.ToString(CultureInfo.InvariantCulture) + " 条";
            else if (_view == NoteView.All)
                _countLabel.Text = "共 " + _app.Notes.Count(NoteView.All).ToString(CultureInfo.InvariantCulture) + " 条记录";
            else if (_view == NoteView.Pinned)
                _countLabel.Text = _app.Notes.Count(NoteView.Pinned).ToString(CultureInfo.InvariantCulture) + " 条贴在桌面";
            else
                _countLabel.Text = "已归档 " + _app.Notes.Count(NoteView.Archived).ToString(CultureInfo.InvariantCulture) + " 条";
        }

        public void ReloadFromStore()
        {
            if (_reloading || _app == null || _searchBox == null)
                return;
            _reloading = true;
            try
            {
                string query = _searchBox.Text;
                IList<Note> notes = _app.Notes.Query(query, _view);
                int previousTop = _list.TopIndex;

                _list.BeginUpdate();
                _items.Clear();
                _list.Items.Clear();
                for (int i = 0; i < notes.Count; i++)
                {
                    NoteListItem item = new NoteListItem(notes[i]);
                    _items.Add(item);
                    _list.Items.Add(item);
                }
                _list.EndUpdate();
                UpdateSearchPlaceholder();
                UpdateChipCounts(notes.Count, query);
                UpdateChipStyles();

                int keepIndex = -1;
                if (!string.IsNullOrEmpty(_selectedId))
                {
                    for (int i = 0; i < notes.Count; i++)
                    {
                        if (string.Equals(notes[i].Id, _selectedId, StringComparison.Ordinal))
                        {
                            keepIndex = i;
                            break;
                        }
                    }
                }

                if (keepIndex >= 0)
                {
                    _list.SelectedIndex = keepIndex;
                    Note fresh = _app.Notes.Get(_selectedId);
                    if (fresh != null)
                        LoadPreview(fresh);
                    else
                    {
                        _selectedId = null;
                        ShowEmptyState(query);
                    }
                }
                else if (notes.Count > 0)
                {
                    _list.SelectedIndex = 0;
                    _selectedId = notes[0].Id;
                    LoadPreview(notes[0]);
                }
                else
                {
                    _list.ClearSelected();
                    _selectedId = null;
                    ShowEmptyState(query);
                }

                if (_list.Items.Count > 0)
                {
                    int top = Math.Max(0, Math.Min(previousTop, _list.Items.Count - 1));
                    _list.TopIndex = top;
                }
            }
            finally
            {
                _reloading = false;
            }
        }

        private void OnListSelectionChanged(object sender, EventArgs e)
        {
            if (_reloading)
                return;
            NoteListItem item = _list.SelectedItem as NoteListItem;
            if (item == null)
            {
                _selectedId = null;
                ShowEmptyState(_searchBox.Text);
                return;
            }
            _selectedId = item.Note.Id;
            Note fresh = _app.Notes.Get(_selectedId);
            if (fresh != null)
                LoadPreview(fresh);
            else
            {
                _selectedId = null;
                ShowEmptyState(_searchBox.Text);
            }
        }

        private string FormatLocal(DateTime utc)
        {
            DateTime local = utc.ToLocalTime();
            string format = local.Year == DateTime.Now.Year ? "M月d日 HH:mm" : "yyyy年M月d日 HH:mm";
            return local.ToString(format, CultureInfo.InvariantCulture);
        }

        private void LoadPreview(Note note)
        {
            _selectedId = note.Id;
            _detailBody.Visible = true;
            _emptyState.Visible = false;
            _detailBody.BringToFront();

            _previewBox.Text = TextBoxUi.ToDisplayText(note.Text);
            _previewBox.SelectionStart = 0;
            _previewBox.SelectionLength = 0;
            TextBoxUi.RefreshScrollBar(_previewBox);

            string meta = "记录于 " + FormatLocal(note.CreatedAtUtc);
            if (Math.Abs((note.UpdatedAtUtc - note.CreatedAtUtc).TotalSeconds) > 60)
                meta += " · 更新于 " + FormatLocal(note.UpdatedAtUtc);
            if (note.IsArchived)
                meta += " · 已归档";
            _metaLabel.Text = meta;

            if (note.RemindAtUtc.HasValue)
            {
                _reminderMeta.Visible = true;
                _reminderMeta.Text = (note.ReminderNotified ? "已提醒 " : "提醒 ")
                                     + FormatLocal(note.RemindAtUtc.Value);
            }
            else
            {
                _reminderMeta.Visible = false;
                _reminderMeta.Text = string.Empty;
            }

            _pinButton.Text = note.IsPinned ? "收回便签" : "贴到桌面";
            _pinButton.Enabled = !note.IsArchived;
            _remindButton.Text = note.RemindAtUtc.HasValue ? "改提醒" : "提醒";
            _remindButton.Enabled = !note.IsArchived;
            _archiveButton.Text = note.IsArchived ? "恢复" : "归档";
        }

        private void ShowEmptyState(string query)
        {
            _detailBody.Visible = false;
            _emptyState.Visible = true;
            _emptyState.BringToFront();

            if (!string.IsNullOrWhiteSpace(query))
            {
                _emptyState.SetMessage("没有找到匹配的记录", "换一个关键词试试，或者清空搜索。按 Esc 可以快速清空。");
            }
            else if (_view == NoteView.Pinned)
            {
                _emptyState.SetMessage("还没有贴到桌面的便签", "选中一条记录，再点「贴到桌面」，它就会一直留在屏幕上。");
            }
            else if (_view == NoteView.Archived)
            {
                _emptyState.SetMessage("归档箱是空的", "暂时用不上的记录可以点「归档」收在这里，不会被删除。");
            }
            else
            {
                int archivedCount = _app.Notes.Count(NoteView.Archived);
                if (archivedCount > 0)
                {
                    _emptyState.SetMessage("当前没有显示的记录",
                        "有 " + archivedCount.ToString(CultureInfo.InvariantCulture)
                        + " 条在「归档」里，点上面就能查看或恢复。");
                }
                else
                {
                    _emptyState.SetMessage("还没有记录",
                        "按 " + _app.CurrentHotkeyDisplay + " 或点右上角「＋ 记一笔」，记下第一个想法。");
                }
            }
        }

        private Note GetSelectedNote()
        {
            if (string.IsNullOrEmpty(_selectedId))
                return null;
            return _app.Notes.Get(_selectedId);
        }

        private void PerformStoreAction(Action action, string failureMessage)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                AppLog.Error(failureMessage, ex);
                MessageBox.Show(this, failureMessage + "\n" + ex.Message, "随手记",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void EditSelectedNote()
        {
            Note note = GetSelectedNote();
            if (note == null)
                return;
            using (NoteEditorDialog dialog = new NoteEditorDialog(_app, note))
            {
                dialog.ShowDialog(this);
            }
            ReloadFromStore();
        }

        private void TogglePinned()
        {
            Note note = GetSelectedNote();
            if (note == null)
                return;
            PerformStoreAction(delegate { _app.Notes.SetPinned(note.Id, !note.IsPinned); }, "无法保存便签设置");
        }

        private void ToggleArchived()
        {
            Note note = GetSelectedNote();
            if (note == null)
                return;
            PerformStoreAction(delegate { _app.Notes.SetArchived(note.Id, !note.IsArchived); }, "无法保存归档状态");
        }

        private void EditReminder()
        {
            Note note = GetSelectedNote();
            if (note == null || note.IsArchived)
                return;
            using (ReminderDialog dialog = new ReminderDialog(note))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                bool cleared = dialog.Cleared;
                DateTime? when = dialog.ResultUtc;
                PerformStoreAction(delegate
                {
                    if (cleared)
                        _app.Notes.SetReminder(note.Id, null);
                    else
                        _app.Notes.SetReminder(note.Id, when);
                }, "无法保存提醒");
            }
        }

        private void DeleteSelectedNote()
        {
            Note note = GetSelectedNote();
            if (note == null)
                return;
            DialogResult answer = MessageBox.Show(this,
                "删除这条记录？\n\n删除后无法恢复；如果只是想先收起来，可以用「归档」。",
                "删除记录", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes)
                return;
            PerformStoreAction(delegate { _app.Notes.Delete(note.Id); }, "无法删除记录");
        }

        private string BuildScopeLabel()
        {
            string scope;
            if (_view == NoteView.Pinned)
                scope = "已贴桌面";
            else if (_view == NoteView.Archived)
                scope = "已归档";
            else
                scope = "全部记录";
            string query = _searchBox.Text.Trim();
            if (query.Length > 0)
                scope += " · 搜索「" + query + "」";
            return scope;
        }

        private void ExportCurrentView()
        {
            IList<Note> notes = _app.Notes.Query(_searchBox.Text, _view);
            if (notes.Count == 0)
            {
                _app.ShowToast("没有可导出的记录", "换一个范围或搜索词再试。", 3200, null);
                return;
            }

            string directory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string initial = _app.Settings.LastExportDirectory;
            if (!string.IsNullOrEmpty(initial) && Directory.Exists(initial))
                directory = initial;

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "导出 Markdown";
                dialog.Filter = "Markdown 文件 (*.md)|*.md|文本文件 (*.txt)|*.txt";
                dialog.AddExtension = true;
                dialog.DefaultExt = "md";
                dialog.FileName = "随手记-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".md";
                if (!string.IsNullOrEmpty(directory))
                    dialog.InitialDirectory = directory;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    MarkdownExporter.SaveToFile(dialog.FileName, notes, DateTime.Now, BuildScopeLabel());
                    string folder = Path.GetDirectoryName(dialog.FileName);
                    if (!string.IsNullOrEmpty(folder))
                    {
                        _app.Settings.LastExportDirectory = folder;
                        _app.SaveSettingsQuietly();
                    }
                    _app.ShowToast("已导出 Markdown",
                        Path.GetFileName(dialog.FileName) + " · " + notes.Count.ToString(CultureInfo.InvariantCulture) + " 条",
                        4200, null);
                }
                catch (Exception ex)
                {
                    AppLog.Error("导出 Markdown 失败", ex);
                    MessageBox.Show(this, "导出失败：\n" + ex.Message, "随手记",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        public void OpenNote(string noteId)
        {
            if (string.IsNullOrEmpty(noteId))
                return;
            _view = NoteView.All;
            _selectedId = noteId;
            if (_searchBox.TextLength > 0)
                _searchBox.Text = string.Empty;
            else
                ReloadFromStore();
        }

        public void RefreshForSettingsChange()
        {
            ReloadFromStore();
            if (string.IsNullOrEmpty(_selectedId))
                ShowEmptyState(_searchBox.Text);
        }

        public void SetFooterNotice(string text, bool warning)
        {
            if (_footerLabel == null)
                return;
            _footerLabel.Text = text ?? string.Empty;
            _footerLabel.ForeColor = warning ? Theme.Danger : Theme.Muted;
        }

        private static string MakePreview(string text, int maxChars)
        {
            if (text == null)
                return string.Empty;
            string preview = text.Replace("\r", " ").Replace("\n", " ").Trim();
            if (preview.Length > maxChars)
                preview = preview.Substring(0, maxChars).TrimEnd() + "…";
            return preview;
        }

        private static string FormatListTime(DateTime local)
        {
            DateTime today = DateTime.Today;
            if (local.Date == today)
                return "今天 " + local.ToString("HH:mm", CultureInfo.InvariantCulture);
            if (local.Date == today.AddDays(-1))
                return "昨天 " + local.ToString("HH:mm", CultureInfo.InvariantCulture);
            if (local.Year == today.Year)
                return local.ToString("M月d日 HH:mm", CultureInfo.InvariantCulture);
            return local.ToString("yyyy年M月d日 HH:mm", CultureInfo.InvariantCulture);
        }

        private void ListDrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _list.Items.Count)
                return;
            NoteListItem item = _list.Items[e.Index] as NoteListItem;
            if (item == null)
                return;
            Note note = item.Note;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = g.DpiX / 96f;
            Rectangle bounds = e.Bounds;
            RectangleF card = new RectangleF(2f * scale, bounds.Top + 3f * scale,
                bounds.Width - 5f * scale, bounds.Height - 6f * scale);
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool hovered = !selected && e.Index == _hoverIndex;

            if (selected)
            {
                Theme.FillRounded(g, card, 12f * scale, Theme.Selection);
                Theme.DrawRounded(g, new RectangleF(card.X + 0.5f, card.Y + 0.5f, card.Width - 1f, card.Height - 1f),
                    12f * scale, Theme.SelectionBorder, 1f);
            }
            else if (hovered)
            {
                Theme.FillRounded(g, card, 12f * scale, Color.White);
            }

            int padX = (int)Math.Round(14f * scale);
            int textX = (int)Math.Round(card.X) + padX;
            int textW = Math.Max(10, (int)Math.Round(card.Width) - padX * 2);
            Rectangle textRect = new Rectangle(textX, bounds.Top + (int)Math.Round(12f * scale),
                textW, (int)Math.Round(42f * scale));
            string preview = MakePreview(note.Text, 44);
            TextRenderer.DrawText(g, preview, ListItemFont, textRect, note.IsArchived ? Theme.Muted : Theme.Text,
                TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix
                | TextFormatFlags.NoPadding | TextFormatFlags.TextBoxControl);

            int metaY = bounds.Bottom - (int)Math.Round(27f * scale);
            Rectangle metaRect = new Rectangle(textX, metaY, textW, (int)Math.Round(20f * scale));
            string timeText = FormatListTime(note.CreatedAtUtc.ToLocalTime());
            TextRenderer.DrawText(g, timeText, Theme.TinyFont, metaRect, Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);

            string badge = note.IsArchived ? "已归档" : (note.IsPinned ? "已贴桌面" : null);
            if (badge != null)
            {
                Size badgeSize = TextRenderer.MeasureText(g, badge, Theme.TinyFont, new Size(int.MaxValue, int.MaxValue),
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                int badgeH = (int)Math.Round(20f * scale);
                int badgeW = badgeSize.Width + (int)Math.Round(14f * scale);
                float badgeX = card.Right - (int)Math.Round(10f * scale) - badgeW;
                float badgeY = bounds.Bottom - (int)Math.Round(10f * scale) - badgeH;
                RectangleF badgeRect = new RectangleF(badgeX, badgeY, badgeW, badgeH);
                Color bg = note.IsArchived ? Theme.DisabledBg : Theme.AccentSoft;
                Color fg = note.IsArchived ? Theme.Muted : Theme.AccentDark;
                Theme.FillRounded(g, badgeRect, badgeH / 2f, bg);
                Rectangle badgeTextRect = new Rectangle((int)badgeX, (int)badgeY, badgeW, badgeH);
                TextRenderer.DrawText(g, badge, Theme.TinyFont, badgeTextRect, fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }
        }
    }
}
