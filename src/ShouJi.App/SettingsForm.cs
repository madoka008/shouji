using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace ShouJi.App
{
    internal sealed class SettingsForm : Form
    {
        private const string NoCustomHotkeyText = "未使用（用上面的预设）";

        private readonly ShouJiApplicationContext _app;
        private ComboBox _hotkeyCombo;
        private TextBox _customHotkeyBox;
        private PillButton _recordButton;
        private CheckBox _autoStartCheck;
        private Label _errorLabel;
        private HotkeyOption _customHotkey;
        private bool _loadingValues;
        private bool _recordingHotkey;

        public SettingsForm(ShouJiApplicationContext app)
        {
            _app = app;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            ClientSize = new Size(492, 460);
            BackColor = Theme.Bg;
            Font = Theme.BodyFont;
            DoubleBuffered = true;
            KeyPreview = true;
            Text = "随手记 · 设置";

            BuildUi();
            LoadValues();
        }

        private void BuildUi()
        {
            BrandMark mark = new BrandMark();
            mark.Location = new Point(24, 16);
            mark.Size = new Size(24, 24);
            Controls.Add(mark);

            Label title = new Label();
            title.Text = "设置";
            title.Font = Theme.SectionTitleFont;
            title.ForeColor = Theme.Text;
            title.BackColor = Theme.Bg;
            title.AutoSize = true;
            title.Location = new Point(56, 14);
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
            close.Location = new Point(444, 13);
            close.Size = new Size(28, 28);
            close.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(close);

            Label hotkeyLabel = MakeSectionLabel("快速记录快捷键", 66);
            Controls.Add(hotkeyLabel);

            Label hotkeyHint = MakeDescriptionLabel("在任意程序里按下它，就能呼出速记窗口。", 89);
            Controls.Add(hotkeyHint);

            _hotkeyCombo = new ComboBox();
            _hotkeyCombo.Name = "HotkeyComboBox";
            _hotkeyCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _hotkeyCombo.Font = Theme.Font(10f, FontStyle.Regular);
            _hotkeyCombo.Location = new Point(24, 112);
            _hotkeyCombo.Size = new Size(260, 30);
            for (int i = 0; i < HotkeyOptions.All.Count; i++)
                _hotkeyCombo.Items.Add(HotkeyOptions.All[i].DisplayName);
            _hotkeyCombo.SelectedIndexChanged += delegate
            {
                _errorLabel.Text = string.Empty;
                if (_loadingValues)
                    return;
                StopRecordingHotkey();
                if (_customHotkey != null)
                {
                    _customHotkey = null;
                    _customHotkeyBox.Text = NoCustomHotkeyText;
                }
            };
            Controls.Add(_hotkeyCombo);

            _customHotkeyBox = new TextBox();
            _customHotkeyBox.Name = "CustomHotkeyBox";
            _customHotkeyBox.ReadOnly = true;
            _customHotkeyBox.TabStop = false;
            _customHotkeyBox.Font = Theme.Font(10f, FontStyle.Regular);
            _customHotkeyBox.ForeColor = Theme.Text;
            _customHotkeyBox.Location = new Point(24, 148);
            _customHotkeyBox.Size = new Size(214, 30);
            _customHotkeyBox.Text = NoCustomHotkeyText;
            Controls.Add(_customHotkeyBox);

            _recordButton = ButtonStyles.MakeGhost("录制快捷键", Theme.SmallFont);
            _recordButton.Name = "RecordHotkeyButton";
            _recordButton.Location = new Point(246, 148);
            _recordButton.Size = new Size(100, 30);
            _recordButton.CornerRadius = 10;
            _recordButton.Click += delegate { BeginRecordingHotkey(); };
            Controls.Add(_recordButton);

            Label customHint = MakeDescriptionLabel("点「录制快捷键」后按下新组合；须含 Ctrl / Alt / Shift 之一，Esc 取消。", 182);
            Controls.Add(customHint);

            Label startupLabel = MakeSectionLabel("启动", 210);
            Controls.Add(startupLabel);

            _autoStartCheck = new CheckBox();
            _autoStartCheck.Text = "开机自动启动（登录 Windows 后在系统托盘运行）";
            _autoStartCheck.Font = Theme.BodyFont;
            _autoStartCheck.ForeColor = Theme.Text;
            _autoStartCheck.BackColor = Theme.Bg;
            _autoStartCheck.AutoSize = true;
            _autoStartCheck.UseMnemonic = false;
            _autoStartCheck.Location = new Point(24, 234);
            _autoStartCheck.CheckedChanged += delegate { _errorLabel.Text = string.Empty; };
            Controls.Add(_autoStartCheck);

            Label dataLabel = MakeSectionLabel("数据", 278);
            Controls.Add(dataLabel);

            Label path = new Label();
            path.Name = "DataDirectoryLabel";
            path.Text = _app.DataDirectory;
            path.Font = Theme.SmallFont;
            path.ForeColor = Theme.Muted;
            path.BackColor = Theme.Bg;
            path.AutoEllipsis = true;
            path.Location = new Point(24, 302);
            path.Size = new Size(444, 20);
            path.UseMnemonic = false;
            Controls.Add(path);

            PillButton openData = ButtonStyles.MakeGhost("打开数据文件夹", Theme.SmallFont);
            openData.Location = new Point(24, 328);
            openData.Size = new Size(128, 32);
            openData.CornerRadius = 10;
            openData.Click += delegate
            {
                try
                {
                    ProcessStartInfo start = new ProcessStartInfo();
                    start.FileName = "explorer.exe";
                    start.Arguments = "\"" + _app.DataDirectory + "\"";
                    start.UseShellExecute = true;
                    Process.Start(start);
                }
                catch (Exception ex)
                {
                    AppLog.Error("打开数据文件夹失败", ex);
                    _errorLabel.Text = "无法打开数据文件夹：" + ex.Message;
                }
            };
            Controls.Add(openData);

            Label info = new Label();
            info.Text = "记录、草稿、设置和自动备份都只存放在上面这个目录里。";
            info.Font = Theme.TinyFont;
            info.ForeColor = Theme.Subtle;
            info.BackColor = Theme.Bg;
            info.AutoSize = true;
            info.Location = new Point(24, 370);
            info.UseMnemonic = false;
            Controls.Add(info);

            _errorLabel = new Label();
            _errorLabel.Font = Theme.SmallFont;
            _errorLabel.ForeColor = Theme.Danger;
            _errorLabel.BackColor = Theme.Bg;
            _errorLabel.AutoEllipsis = true;
            _errorLabel.Location = new Point(24, 388);
            _errorLabel.Size = new Size(444, 18);
            _errorLabel.UseMnemonic = false;
            Controls.Add(_errorLabel);

            PillButton cancel = ButtonStyles.MakeGhost("取消", Theme.ButtonFont);
            cancel.Location = new Point(286, 406);
            cancel.Size = new Size(76, 38);
            cancel.CornerRadius = 10;
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            PillButton save = ButtonStyles.MakePrimary("保存设置", Theme.ButtonBold);
            save.Name = "SaveSettingsButton";
            save.Location = new Point(372, 406);
            save.Size = new Size(96, 38);
            save.CornerRadius = 10;
            save.Click += delegate { SaveValues(); };
            Controls.Add(save);
        }

        private Label MakeSectionLabel(string text, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = Theme.BodyBold;
            label.ForeColor = Theme.Text;
            label.BackColor = Theme.Bg;
            label.AutoSize = true;
            label.Location = new Point(24, y);
            label.UseMnemonic = false;
            return label;
        }

        private Label MakeDescriptionLabel(string text, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = Theme.TinyFont;
            label.ForeColor = Theme.Muted;
            label.BackColor = Theme.Bg;
            label.AutoSize = true;
            label.Location = new Point(24, y);
            label.UseMnemonic = false;
            return label;
        }

        private void LoadValues()
        {
            _loadingValues = true;
            try
            {
                HotkeyOption current = HotkeyOptions.Resolve(_app.Settings.HotkeyPreset);
                if (current == null)
                    current = HotkeyOptions.Default;
                int presetIndex = -1;
                for (int i = 0; i < HotkeyOptions.All.Count; i++)
                {
                    if (string.Equals(HotkeyOptions.All[i].Name, current.Name, StringComparison.OrdinalIgnoreCase))
                    {
                        presetIndex = i;
                        break;
                    }
                }
                if (presetIndex >= 0)
                {
                    _hotkeyCombo.SelectedIndex = presetIndex;
                    _customHotkey = null;
                    _customHotkeyBox.Text = NoCustomHotkeyText;
                }
                else
                {
                    _hotkeyCombo.SelectedIndex = -1;
                    _customHotkey = current;
                    _customHotkeyBox.Text = current.DisplayName;
                }
            }
            finally
            {
                _loadingValues = false;
            }

            try
            {
                _autoStartCheck.Checked = AutoStartManager.IsEnabled();
            }
            catch (Exception ex)
            {
                AppLog.Error("读取开机启动设置失败", ex);
                _errorLabel.Text = "无法读取开机启动设置：" + ex.Message;
            }

            if (!_app.HotkeyIsRegistered && !string.IsNullOrEmpty(_app.HotkeyWarning))
                _errorLabel.Text = "当前快捷键未能注册，可能被占用了，请换一个。";
        }

        private void SaveValues()
        {
            HotkeyOption selected;
            if (_customHotkey != null)
            {
                selected = _customHotkey;
            }
            else
            {
                if (_hotkeyCombo.SelectedIndex < 0)
                {
                    _errorLabel.Text = "请选择一个预设，或录制一个自定义快捷键。";
                    return;
                }
                selected = HotkeyOptions.All[_hotkeyCombo.SelectedIndex];
            }
            string error;
            try
            {
                if (!_app.TryUpdateSettings(selected, _autoStartCheck.Checked, out error))
                {
                    _errorLabel.Text = "设置没有保存。";
                    MessageBox.Show(this, error, "设置未保存", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            catch (Exception ex)
            {
                AppLog.Error("保存设置失败", ex);
                _errorLabel.Text = "设置没有保存：" + ex.Message;
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.TryRoundWindow(Handle);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_recordingHotkey)
            {
                Keys code = keyData & Keys.KeyCode;
                if (code == Keys.Escape && (keyData & Keys.Modifiers) == Keys.None)
                {
                    StopRecordingHotkey();
                    _errorLabel.Text = "已取消录制。";
                    return true;
                }
                if (code == Keys.ShiftKey || code == Keys.ControlKey || code == Keys.Menu
                    || code == Keys.LWin || code == Keys.RWin)
                    return true; // 等普通键

                string error;
                HotkeyOption recorded = HotkeyOptions.TryFromKeys(keyData, out error);
                if (recorded == null)
                {
                    _errorLabel.Text = error;
                    return true;
                }

                _customHotkey = recorded;
                _customHotkeyBox.Text = recorded.DisplayName;
                _loadingValues = true;
                try { _hotkeyCombo.SelectedIndex = -1; }
                finally { _loadingValues = false; }
                StopRecordingHotkey();
                _errorLabel.Text = "已录制：" + recorded.DisplayName + "。点「保存设置」生效。";
                AppLog.Info("已录制自定义快捷键：" + recorded.DisplayName);
                return true;
            }
            if (keyData == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void BeginRecordingHotkey()
        {
            _recordingHotkey = true;
            _errorLabel.Text = "请按下新的快捷键组合… 按 Esc 取消。";
            _recordButton.Text = "请按组合键…";
            this.ActiveControl = null;
            this.Focus();
        }

        private void StopRecordingHotkey()
        {
            if (!_recordingHotkey)
                return;
            _recordingHotkey = false;
            _recordButton.Text = "录制快捷键";
        }
    }
}
