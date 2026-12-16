using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using ShouJi.Core;
using Timer = System.Windows.Forms.Timer;

namespace ShouJi.App
{
    internal sealed class ShouJiApplicationContext : ApplicationContext
    {
        private readonly LaunchOptions _options;
        private readonly InstanceIdentity _identity;
        private readonly string _dataDirectory;
        private readonly string _settingsPath;
        private readonly string _draftPath;
        private readonly AppSettings _settings;
        private readonly NoteStore _notes;

        private MessageWindow _messageWindow;
        private HotkeyManager _hotkeys;
        private NotifyIcon _tray;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _quickMenuItem;
        private Timer _reminderTimer;
        private Timer _externalReloadTimer;
        private string _externalReloadErrorLogged;
        private ToastForm _toast;
        private StickyManager _stickies;
        private EventWaitHandle _showMainEvent;
        private EventWaitHandle _showCaptureEvent;
        private Thread _listenerThread;
        private volatile bool _stopping;
        private bool _isExiting;
        private string _hotkeyWarning;

        public MainForm MainWindow { get; private set; }
        public QuickCaptureForm CaptureWindow { get; private set; }

        public NoteStore Notes
        {
            get { return _notes; }
        }

        public AppSettings Settings
        {
            get { return _settings; }
        }

        public string DataDirectory
        {
            get { return _dataDirectory; }
        }

        public string DraftPath
        {
            get { return _draftPath; }
        }

        public bool IsExiting
        {
            get { return _isExiting; }
        }

        public bool HotkeyIsRegistered
        {
            get { return _hotkeys != null && _hotkeys.Current != null; }
        }

        public string HotkeyWarning
        {
            get { return _hotkeyWarning; }
        }

        public string CurrentHotkeyDisplay
        {
            get
            {
                HotkeyOption option = _hotkeys == null ? null : _hotkeys.Current;
                if (option == null)
                    option = HotkeyOptions.Resolve(_settings.HotkeyPreset);
                if (option == null)
                    option = HotkeyOptions.Default;
                return option.DisplayName;
            }
        }

        public ShouJiApplicationContext(LaunchOptions options, InstanceIdentity identity)
        {
            _options = options;
            _identity = identity;
            _dataDirectory = options.DataDirectory;
            Directory.CreateDirectory(_dataDirectory);
            _settingsPath = Path.Combine(_dataDirectory, "settings.json");
            _draftPath = Path.Combine(_dataDirectory, "draft.txt");

            AppLog.Init(_dataDirectory);
            string settingsWarning;
            _settings = AppSettings.Load(_settingsPath, out settingsWarning);
            if (!string.IsNullOrEmpty(settingsWarning))
            {
                AppLog.Info(settingsWarning);
                _hotkeyWarning = settingsWarning;
            }

            _notes = new NoteStore(Path.Combine(_dataDirectory, "notes.json"));

            _messageWindow = new MessageWindow(this);
            HotkeyOption hotkey = HotkeyOptions.Resolve(_settings.HotkeyPreset);
            if (hotkey == null)
            {
                hotkey = HotkeyOptions.Default;
                _settings.HotkeyPreset = hotkey.Name;
                TrySaveSettings();
            }
            _hotkeys = new HotkeyManager(_messageWindow.Handle);
            string registerError;
            if (_hotkeys.TryRegister(hotkey, out registerError))
            {
                AppLog.Info("全局快捷键已注册：" + hotkey.DisplayName);
            }
            else
            {
                AppLog.Error("全局快捷键注册失败", new InvalidOperationException(registerError));
                _hotkeyWarning = registerError;
            }

            MainWindow = new MainForm(this);
            CaptureWindow = CreateCaptureWindow();
            _stickies = new StickyManager(this);
            CreateTrayIcon();
            SetupReminderTimer();
            SetupActivationEvents();

            _notes.Changed += OnNotesChanged;
            _stickies.SyncFromStore();
            SetupExternalReloadTimer();

            if (_notes.LoadedFromBackup && !string.IsNullOrEmpty(_notes.LoadNotice))
            {
                AppLog.Info(_notes.LoadNotice);
                MessageBox.Show(_notes.LoadNotice, "随手记 · 数据已恢复",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            if (!string.IsNullOrEmpty(_hotkeyWarning))
                MainWindow.SetFooterNotice("快捷键不可用：" + _hotkeyWarning + " 可在设置中更换。", true);
            else
                MainWindow.SetFooterNotice("所有记录只保存在这台电脑 · 自动保留上一份备份", false);

            _reminderTimer.Start();
            if (!options.Background)
                MainWindow.ShowMainForm();
            CheckReminders();
            AppLog.Info("随手记已启动。数据目录：" + _dataDirectory);
        }

        private void TrySaveSettings()
        {
            try
            {
                _settings.Save(_settingsPath);
            }
            catch (Exception ex)
            {
                AppLog.Error("保存设置失败", ex);
            }
        }

        public void SaveSettingsQuietly()
        {
            TrySaveSettings();
        }

        private QuickCaptureForm CreateCaptureWindow()
        {
            QuickCaptureForm form = new QuickCaptureForm(this);
            form.FormClosed += delegate(object sender, FormClosedEventArgs e)
            {
                if (object.ReferenceEquals(sender, CaptureWindow))
                    CaptureWindow = null;
            };
            return form;
        }

        private void CreateTrayIcon()
        {
            _trayMenu = new ContextMenuStrip();
            _trayMenu.Font = Theme.BodyFont;

            _quickMenuItem = new ToolStripMenuItem("快速记录");
            _quickMenuItem.ShortcutKeyDisplayString = CurrentHotkeyDisplay;
            _quickMenuItem.Click += delegate { ShowCapture(); };
            _trayMenu.Items.Add(_quickMenuItem);

            ToolStripMenuItem openItem = new ToolStripMenuItem("打开随手记");
            openItem.Click += delegate { ShowMain(null); };
            _trayMenu.Items.Add(openItem);

            ToolStripMenuItem settingsItem = new ToolStripMenuItem("设置…");
            settingsItem.Click += delegate { ShowSettings(); };
            _trayMenu.Items.Add(settingsItem);

            _trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exitItem = new ToolStripMenuItem("退出");
            exitItem.Click += delegate { ExitApplication(); };
            _trayMenu.Items.Add(exitItem);

            Icon icon = null;
            try { icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }
            if (icon == null)
                icon = SystemIcons.Application;

            _tray = new NotifyIcon();
            _tray.Icon = icon;
            _tray.Text = "随手记 · 速记收件箱";
            _tray.ContextMenuStrip = _trayMenu;
            _tray.Visible = true;
            _tray.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                    ShowMain(null);
            };
        }

        private void SetupReminderTimer()
        {
            _reminderTimer = new Timer();
            _reminderTimer.Interval = 10000;
            _reminderTimer.Tick += delegate
            {
                _reminderTimer.Stop();
                try { CheckReminders(); }
                catch (Exception ex) { AppLog.Error("检查提醒失败", ex); }
                if (!_isExiting)
                    _reminderTimer.Start();
            };
        }

        private void SetupExternalReloadTimer()
        {
            _externalReloadTimer = new Timer();
            _externalReloadTimer.Interval = 500;
            _externalReloadTimer.Tick += delegate
            {
                try
                {
                    if (_notes.ReloadIfChanged())
                    {
                        _externalReloadErrorLogged = null;
                        AppLog.Info("检测到外部更新，已重新载入记录。");
                    }
                    else
                    {
                        _externalReloadErrorLogged = null;
                    }
                }
                catch (Exception ex)
                {
                    if (!string.Equals(_externalReloadErrorLogged, ex.Message, StringComparison.Ordinal))
                    {
                        _externalReloadErrorLogged = ex.Message;
                        AppLog.Error("读取外部更新失败", ex);
                    }
                }
            };
            _externalReloadTimer.Start();
        }

        private void SetupActivationEvents()
        {
            _showMainEvent = new EventWaitHandle(false, EventResetMode.AutoReset, _identity.ShowMainEventName);
            _showCaptureEvent = new EventWaitHandle(false, EventResetMode.AutoReset, _identity.ShowCaptureEventName);
            _listenerThread = new Thread(ListenForActivation);
            _listenerThread.IsBackground = true;
            _listenerThread.Name = "ShouJi-Activation";
            _listenerThread.Start();
        }

        private void ListenForActivation()
        {
            WaitHandle[] handles = new WaitHandle[] { _showMainEvent, _showCaptureEvent };
            while (!_stopping)
            {
                try
                {
                    int index = WaitHandle.WaitAny(handles, 500);
                    if (index == 0)
                        _messageWindow.PostShowMain();
                    else if (index == 1)
                        _messageWindow.PostShowCapture();
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    AppLog.Error("等待窗口唤醒事件失败", ex);
                    Thread.Sleep(200);
                }
            }
        }

        private void OnNotesChanged(object sender, EventArgs e)
        {
            try
            {
                MainWindow.ReloadFromStore();
            }
            catch (Exception ex)
            {
                AppLog.Error("刷新主窗口失败", ex);
            }
            try
            {
                _stickies.SyncFromStore();
            }
            catch (Exception ex)
            {
                AppLog.Error("同步桌面便签失败", ex);
            }
        }

        public void OnGlobalHotkey()
        {
            ShowCapture();
        }

        public void OnExternalShowMain()
        {
            ShowMain(null);
        }

        public void OnExternalShowCapture()
        {
            ShowCapture();
        }

        public void ShowCapture()
        {
            if (_isExiting)
                return;
            if (CaptureWindow == null || CaptureWindow.IsDisposed)
                CaptureWindow = CreateCaptureWindow();
            CaptureWindow.ShowCapture();
        }

        public void ShowMain(string noteId)
        {
            if (_isExiting)
                return;
            if (!string.IsNullOrEmpty(noteId))
                MainWindow.OpenNote(noteId);
            MainWindow.ShowMainForm();
        }

        public void HideMainToTray()
        {
            if (_isExiting)
                return;
            MainWindow.Hide();
            if (!_settings.TrayHintShown)
            {
                _settings.TrayHintShown = true;
                TrySaveSettings();
                try
                {
                    _tray.ShowBalloonTip(3500, "随手记还在后台",
                        "按 " + CurrentHotkeyDisplay + " 随时记录；右键托盘图标可以退出。",
                        ToolTipIcon.Info);
                }
                catch
                {
                }
            }
        }

        public void ShowSettings()
        {
            if (_isExiting)
                return;
            using (SettingsForm form = new SettingsForm(this))
            {
                if (MainWindow.Visible)
                    form.ShowDialog(MainWindow);
                else
                    form.ShowDialog();
            }
        }

        public bool TryUpdateSettings(HotkeyOption newHotkey, bool autoStart, out string error)
        {
            error = null;
            if (newHotkey == null)
            {
                error = "请选择一个有效的快捷键。";
                return false;
            }

            HotkeyOption oldRegistered = _hotkeys.Current;
            bool wasRegistered = oldRegistered != null;
            HotkeyOption fallbackOld = oldRegistered ?? HotkeyOptions.Resolve(_settings.HotkeyPreset) ?? HotkeyOptions.Default;
            bool oldAutoStart;
            try { oldAutoStart = AutoStartManager.IsEnabled(); }
            catch (Exception ex)
            {
                error = "无法读取开机启动设置：" + ex.Message;
                return false;
            }

            bool autoChanged = oldAutoStart != autoStart;
            if (autoChanged)
            {
                try { AutoStartManager.SetEnabled(autoStart); }
                catch (Exception ex)
                {
                    error = "设置开机启动失败：" + ex.Message;
                    return false;
                }
            }

            bool needHotkeyChange = !wasRegistered
                                    || !string.Equals(oldRegistered.Name, newHotkey.Name, StringComparison.OrdinalIgnoreCase);
            bool hotkeyChanged = false;
            if (needHotkeyChange)
            {
                string registerError;
                if (!_hotkeys.TryRegister(newHotkey, out registerError))
                {
                    error = registerError;
                    if (autoChanged)
                    {
                        try { AutoStartManager.SetEnabled(oldAutoStart); } catch { }
                    }
                    if (wasRegistered)
                    {
                        string ignored;
                        _hotkeys.TryRegister(fallbackOld, out ignored);
                    }
                    return false;
                }
                hotkeyChanged = true;
            }

            string oldPreset = _settings.HotkeyPreset;
            _settings.HotkeyPreset = newHotkey.Name;
            try
            {
                _settings.Save(_settingsPath);
            }
            catch (Exception ex)
            {
                error = "保存设置失败：" + ex.Message;
                _settings.HotkeyPreset = oldPreset;
                if (autoChanged)
                {
                    try { AutoStartManager.SetEnabled(oldAutoStart); } catch { }
                }
                if (hotkeyChanged)
                {
                    if (wasRegistered)
                    {
                        string ignored;
                        _hotkeys.TryRegister(fallbackOld, out ignored);
                    }
                    else
                    {
                        _hotkeys.Unregister();
                    }
                }
                return false;
            }

            _quickMenuItem.ShortcutKeyDisplayString = newHotkey.DisplayName;
            _hotkeyWarning = null;
            MainWindow.RefreshForSettingsChange();
            MainWindow.SetFooterNotice("所有记录只保存在这台电脑 · 自动保留上一份备份", false);
            AppLog.Info("设置已更新：快捷键=" + newHotkey.DisplayName + "，开机启动=" + autoStart);
            return true;
        }

        public void RefreshHotkeyWarning()
        {
            MainWindow.RefreshForSettingsChange();
        }

        public void ShowToast(string title, string message, int durationMs, Action clickAction)
        {
            if (_isExiting)
                return;
            try
            {
                if (_toast != null)
                {
                    try { _toast.Close(); } catch { }
                    _toast = null;
                }
                ToastForm toast = new ToastForm(title, message, durationMs, clickAction);
                _toast = toast;
                toast.FormClosed += delegate
                {
                    if (_toast == toast)
                        _toast = null;
                };
                toast.Show();
            }
            catch (Exception ex)
            {
                AppLog.Error("显示通知失败", ex);
            }
        }

        private void CheckReminders()
        {
            if (_isExiting)
                return;
            IList<Note> due = _notes.GetDueReminders(DateTime.UtcNow);
            if (due.Count == 0)
                return;
            Note note = due[0];
            try
            {
                _notes.MarkReminderNotified(note.Id);
            }
            catch (Exception ex)
            {
                AppLog.Error("标记提醒失败", ex);
            }

            string preview = (note.Text ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
            if (preview.Length > 90)
                preview = preview.Substring(0, 89).TrimEnd() + "…";
            if (due.Count > 1)
                preview += "（还有 " + (due.Count - 1).ToString() + " 条提醒）";

            string noteId = note.Id;
            ShowToast("随手记提醒", preview, 20000, delegate { ShowMain(noteId); });
            AppLog.Info("已显示提醒：" + note.Id);
        }

        public void ExitApplication()
        {
            if (_isExiting)
                return;
            _isExiting = true;
            _stopping = true;
            AppLog.Info("随手记正在退出。");
            try { if (_reminderTimer != null) _reminderTimer.Stop(); } catch { }
            try { if (_externalReloadTimer != null) _externalReloadTimer.Stop(); } catch { }
            try { if (_hotkeys != null) _hotkeys.Unregister(); } catch { }
            try { if (_tray != null) _tray.Visible = false; } catch { }
            try { if (_toast != null) { _toast.Close(); _toast = null; } } catch { }
            try { if (CaptureWindow != null) CaptureWindow.SaveDraftForExit(); } catch { }
            try { if (_stickies != null) _stickies.Dispose(); } catch { }
            try { if (_showMainEvent != null) _showMainEvent.Set(); } catch { }
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _stopping = true;
                if (_notes != null)
                    _notes.Changed -= OnNotesChanged;
                try { if (_hotkeys != null) _hotkeys.Unregister(); } catch { }
                try { if (_reminderTimer != null) { _reminderTimer.Stop(); _reminderTimer.Dispose(); _reminderTimer = null; } } catch { }
                try { if (_externalReloadTimer != null) { _externalReloadTimer.Stop(); _externalReloadTimer.Dispose(); _externalReloadTimer = null; } } catch { }
                try { if (_tray != null) { _tray.Visible = false; _tray.Dispose(); _tray = null; } } catch { }
                try { if (_trayMenu != null) { _trayMenu.Dispose(); _trayMenu = null; } } catch { }
                try { if (_stickies != null) { _stickies.Dispose(); _stickies = null; } } catch { }
                try { if (CaptureWindow != null) { CaptureWindow.SaveDraftForExit(); CaptureWindow.Dispose(); CaptureWindow = null; } } catch { }
                try { if (MainWindow != null) { MainWindow.Dispose(); MainWindow = null; } } catch { }
                try { if (_messageWindow != null) { _messageWindow.DestroyHandle(); _messageWindow = null; } } catch { }
                try { if (_showMainEvent != null) { _showMainEvent.Set(); _showMainEvent.Dispose(); _showMainEvent = null; } } catch { }
                try { if (_showCaptureEvent != null) { _showCaptureEvent.Dispose(); _showCaptureEvent = null; } } catch { }
            }
            base.Dispose(disposing);
        }
    }
}
