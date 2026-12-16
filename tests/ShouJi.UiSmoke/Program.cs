using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using ShouJi.Core;

namespace ShouJi.UiSmoke
{
    internal static class Program
    {
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private sealed class WindowInfo
        {
            public IntPtr Handle;
            public string Title;
            public string ClassName;
            public bool Visible;
            public RECT Rect;
        }

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumChildWindows(IntPtr parent, EnumWindowsProc proc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowEnabled(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageW")]
        private static extern IntPtr SendMessageGetText(IntPtr hWnd, uint msg, IntPtr wParam, StringBuilder lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder text, int maxCount);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageW")]
        private static extern IntPtr SendMessageText(IntPtr hWnd, uint msg, IntPtr wParam, string lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int index);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        private const uint WM_SETTEXT = 0x000C;
        private const uint EM_SETSEL = 0x00B1;
        private const uint EM_REPLACESEL = 0x00C2;
        private const uint WM_CLOSE = 0x0010;
        private const uint WM_HOTKEY = 0x0312;
        private const uint WM_LBUTTONDOWN = 0x0201;
        private const uint WM_LBUTTONUP = 0x0202;
        private const uint BM_CLICK = 0x00F5;
        private const int HOTKEY_ID = 0x5101;
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOPMOST = 0x00000008;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        private static Process _app;
        private static int _pid;
        private static IntPtr _main;
        private static IntPtr _messageWindow;
        private static string _exe;
        private static string _dataDir;
        private static string _shotDir;
        private static string _notesPath;
        private static string _logPath;

        private static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            if (args.Length < 2)
            {
                Console.WriteLine("usage: ShouJi.UiSmoke.exe <ShouJi.exe> <artifacts-dir>");
                return 2;
            }

            try
            {
                SetProcessDPIAware();
                _exe = Path.GetFullPath(args[0]);
                string outDir = Path.GetFullPath(args[1]);
                Directory.CreateDirectory(outDir);
                _shotDir = Path.Combine(outDir, "ui-shots");
                Directory.CreateDirectory(_shotDir);
                _dataDir = Path.Combine(outDir, "ui-data-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                Directory.CreateDirectory(_dataDir);
                _notesPath = Path.Combine(_dataDir, "notes.json");
                _logPath = Path.Combine(_dataDir, "app.log");
                Console.WriteLine("UI smoke data dir: " + _dataDir);

                StartApp();
                _main = WaitForTopWindow("随手记", true, 10000);
                _messageWindow = WaitForTopWindow("ShouJiMessageWindow", false, 5000);
                WaitUntil(delegate { return SafeRead(_logPath).IndexOf("全局快捷键已注册", StringComparison.Ordinal) >= 0; },
                    5000, "hotkey registration log");
                Thread.Sleep(350);

                Step("main window starts with an empty inbox");
                Assert(HasButton(_main, "＋ 记一笔"), "capture button missing");
                Assert(HasButton(_main, "全部 0"), "all chip missing");
                Screenshot(_main, Shot("01-main-empty.png"));

                Step("global hotkey message shows quick capture");
                PostMessage(_messageWindow, WM_HOTKEY, new IntPtr(HOTKEY_ID), IntPtr.Zero);
                IntPtr capture = WaitForTopWindow("随手记 · 记一笔", true, 4000);
                IntPtr captureEdit = FindEdit(capture);
                Screenshot(capture, Shot("02-quick-capture-empty.png"));

                Step("typing and saving a note with Enter");
                string firstText = "买牛奶和面包\r\n明天上午开会要带笔记本";
                SetText(captureEdit, firstText);
                Thread.Sleep(180);
                const uint WM_KEYDOWN = 0x0100;
                const uint WM_KEYUP = 0x0101;
                PostMessage(captureEdit, WM_KEYDOWN, new IntPtr(0x0D), new IntPtr(0x001C0001));
                PostMessage(captureEdit, WM_KEYUP, new IntPtr(0x0D), new IntPtr(unchecked((int)0xC01C0001)));
                WaitUntil(delegate { return !IsWindowVisible(capture); }, 4000, "capture hides after save");
                WaitUntil(delegate { return LoadNotes().Count == 1; }, 4000, "one note persisted");
                Note saved = LoadNotes()[0];
                string noteId = saved.Id;
                Assert(saved.Text == "买牛奶和面包\n明天上午开会要带笔记本", "saved text mismatch: " + saved.Text);
                WaitUntil(delegate { return HasButton(_main, "贴到桌面"); }, 4000, "main refreshed after save");
                Screenshot(_main, Shot("03-main-with-note.png"));

                Step("pinning the note creates a desktop sticky");
                ClickButton(_main, "贴到桌面");
                IntPtr sticky = WaitForTopWindow("随手记便签", true, 4000);
                WaitUntil(delegate { return HasButton(_main, "收回便签"); }, 4000, "pin button toggled");
                WaitUntil(delegate { Note n = LoadNote(noteId); return n != null && n.IsPinned; }, 4000, "pin persisted");
                Thread.Sleep(250);
                Screenshot(sticky, Shot("04-sticky-note.png"));

                Step("second instance --capture wakes the running app");
                Process second = Process.Start(new ProcessStartInfo
                {
                    FileName = _exe,
                    Arguments = "--data-dir \"" + _dataDir + "\" --capture",
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(_exe)
                });
                Assert(second != null, "second process did not start");
                Assert(second.WaitForExit(4000), "second instance did not exit");
                WaitUntil(delegate { return IsWindowVisible(capture); }, 4000, "capture visible from second instance");
                IntPtr editAgain = FindEdit(capture);
                string draftText = "这是一条没有保存的草稿";
                SetText(editAgain, draftText);
                Thread.Sleep(550);
                string draftPath = Path.Combine(_dataDir, "draft.txt");
                Assert(File.Exists(draftPath), "draft file not written");
                Assert(File.ReadAllText(draftPath, new UTF8Encoding(false)) == draftText, "draft content mismatch");
                // Alt+F4/WM_CLOSE really closes the capture form; the context recreates it on
                // the next ShowCapture. The draft is kept in draft.txt in both cases.
                PostMessage(capture, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                WaitUntil(delegate { return !IsWindowVisible(capture); }, 4000, "capture hides on close");
                Assert(File.Exists(draftPath), "draft should remain after hiding");
                Thread.Sleep(150);

                Step("hotkey path reopens the preserved draft; clearing it removes the file");
                PostMessage(_messageWindow, WM_HOTKEY, new IntPtr(HOTKEY_ID), IntPtr.Zero);
                capture = WaitForTopWindow("随手记 · 记一笔", true, 5000);
                WaitUntil(delegate { return GetText(FindEdit(capture)) == draftText; }, 3000, "draft restored in capture");
                Screenshot(capture, Shot("05-quick-capture-draft.png"));
                SetText(FindEdit(capture), string.Empty);
                Thread.Sleep(550);
                Assert(!File.Exists(draftPath), "draft should be deleted after clearing");
                ClickCloseButton(capture);
                WaitUntil(delegate { return !IsWindowVisible(capture); }, 4000, "capture hides after discard");

                Step("edit dialog updates the note and the sticky follows");
                ClickButton(_main, "编辑");
                IntPtr editor = WaitForTopWindow("编辑记录", true, 4000);
                Screenshot(editor, Shot("06-note-editor.png"));
                IntPtr editorEdit = FindEdit(editor);
                Assert(GetText(editorEdit).IndexOf("买牛奶", StringComparison.Ordinal) >= 0, "editor not prefilled");
                string editedText = "买牛奶和面包\r\n明天上午开会要带笔记本\r\n记得带伞";
                SetText(editorEdit, editedText);
                ClickButton(editor, "保存");
                WaitUntil(delegate { return !IsWindowVisible(editor); }, 4000, "editor closes after save");
                WaitUntil(delegate { return LoadNote(noteId).Text.IndexOf("记得带伞", StringComparison.Ordinal) >= 0; }, 4000, "edited text persisted");
                WaitUntil(delegate { return GetText(FindEdit(sticky)).IndexOf("记得带伞", StringComparison.Ordinal) >= 0; }, 4000, "sticky text followed edit");

                Step("reminder dialog saves a future reminder");
                ClickButton(_main, "提醒");
                IntPtr reminder = WaitForTopWindow("设置提醒", true, 4000);
                Screenshot(reminder, Shot("07-reminder-dialog.png"));
                ClickButton(reminder, "保存提醒");
                WaitUntil(delegate { return !IsWindowVisible(reminder); }, 4000, "reminder dialog closes");
                WaitUntil(delegate { return LoadNote(noteId).RemindAtUtc.HasValue; }, 4000, "reminder timestamp persisted");
                WaitUntil(delegate { return HasButton(_main, "改提醒"); }, 4000, "main shows reminder state");
                Thread.Sleep(250);
                Screenshot(_main, Shot("08-main-with-reminder.png"));

                Step("settings dialog changes the hotkey and persists it");
                ClickButton(_main, "设置");
                IntPtr settings = WaitForTopWindow("随手记 · 设置", true, 4000);
                Screenshot(settings, Shot("09-settings.png"));
                IntPtr hotkeyCombo = FindChild(settings, delegate(WindowInfo w)
                {
                    return w.ClassName.IndexOf("COMBOBOX", StringComparison.OrdinalIgnoreCase) >= 0;
                }, true);
                Assert(hotkeyCombo != IntPtr.Zero, "hotkey combo missing");
                Assert(GetText(hotkeyCombo).IndexOf("Ctrl + Alt + N", StringComparison.Ordinal) >= 0, "initial hotkey display");
                SendMessage(hotkeyCombo, 0x014E /* CB_SETCURSEL */, new IntPtr(1), IntPtr.Zero);
                ClickButton(settings, "保存设置");
                WaitUntil(delegate { return !IsWindowVisible(settings); }, 4000, "settings closes after save");
                string settingsPath = Path.Combine(_dataDir, "settings.json");
                WaitUntil(delegate { return SafeRead(settingsPath).IndexOf("Ctrl+Shift+Space", StringComparison.Ordinal) >= 0; },
                    4000, "hotkey setting persisted");
                WaitUntil(delegate { return SafeRead(_logPath).IndexOf("设置已更新", StringComparison.Ordinal) >= 0; },
                    4000, "hotkey setting applied");
                Thread.Sleep(250);

                Step("custom hotkey recording saves Ctrl+P and registers it");
                ClickButton(_main, "设置");
                IntPtr settings2 = WaitForTopWindow("随手记 · 设置", true, 4000);
                IntPtr recordButton = FindChild(settings2, delegate(WindowInfo w)
                {
                    return w.Visible && w.Title == "录制快捷键"
                           && w.ClassName.IndexOf("BUTTON", StringComparison.OrdinalIgnoreCase) >= 0;
                }, true);
                Assert(recordButton != IntPtr.Zero, "record hotkey button missing");
                PostMessage(recordButton, BM_CLICK, IntPtr.Zero, IntPtr.Zero);
                Thread.Sleep(200);
                SetForegroundWindow(settings2);
                Thread.Sleep(250);
                Assert(GetForegroundWindow() == settings2, "settings window did not become foreground for key recording");
                SendCtrlP();
                WaitUntil(delegate { return HasChildWithText(settings2, "Ctrl + P"); }, 3000, "recorded Ctrl + P shown");
                Screenshot(settings2, Shot("09b-settings-custom-hotkey.png"));
                ClickButton(settings2, "保存设置");
                WaitUntil(delegate { return !IsWindowVisible(settings2); }, 4000, "settings closes after custom hotkey save");
                WaitUntil(delegate { return SafeRead(settingsPath).IndexOf("Ctrl+P", StringComparison.Ordinal) >= 0; },
                    4000, "custom hotkey setting persisted");
                WaitUntil(delegate { return SafeRead(_logPath).IndexOf("设置已更新：快捷键=Ctrl + P", StringComparison.Ordinal) >= 0; },
                    4000, "custom hotkey registered in log");
                WaitUntil(delegate { return SafeRead(_logPath).IndexOf("已录制自定义快捷键", StringComparison.Ordinal) >= 0; },
                    4000, "record custom hotkey log");
                Thread.Sleep(200);

                Step("custom Ctrl+P hotkey opens quick capture from the main window");
                SetForegroundWindow(_main);
                Thread.Sleep(250);
                Assert(GetForegroundWindow() == _main, "main window did not become foreground for hotkey press");
                SendCtrlP();
                IntPtr hotkeyCapture = WaitForTopWindow("随手记 · 记一笔", true, 4000);
                ClickCloseButton(hotkeyCapture);
                WaitUntil(delegate { return !IsWindowVisible(hotkeyCapture); }, 4000, "capture closes after global hotkey press");
                Thread.Sleep(150);

                Step("archive removes the sticky and can be viewed and restored");
                ClickButton(_main, "归档");
                WaitUntil(delegate { Note n = LoadNote(noteId); return n.IsArchived && !n.IsPinned; }, 4000, "archive persisted");
                WaitUntil(delegate { return !IsWindowVisible(sticky); }, 4000, "sticky closes on archive");
                WaitUntil(delegate { return HasButton(_main, "归档 1"); }, 4000, "archived chip count updates");
                ClickButton(_main, "归档 1");
                WaitUntil(delegate { return HasButton(_main, "恢复"); }, 4000, "archived view shows restore");
                Thread.Sleep(250);
                Screenshot(_main, Shot("10-main-archived.png"));
                ClickButton(_main, "恢复");
                WaitUntil(delegate { return !LoadNote(noteId).IsArchived; }, 4000, "restore persisted");
                WaitUntil(delegate { return HasButton(_main, "全部 1"); }, 4000, "all chip updates after restore");
                ClickButton(_main, "全部 1");
                WaitUntil(delegate { return HasButton(_main, "贴到桌面"); }, 4000, "restored note visible in all view");

                Step("search filters the list from the main window");
                IntPtr searchBox = FindChild(_main, delegate(WindowInfo w)
                {
                    return w.ClassName.IndexOf("EDIT", StringComparison.OrdinalIgnoreCase) >= 0 && GetText(w.Handle).Length == 0;
                }, true);
                Assert(searchBox != IntPtr.Zero, "search box not found");
                SetText(searchBox, "不存在关键词xyz");
                WaitUntil(delegate { return HasChildWithText(_main, "找到 0 条"); }, 4000, "empty search count");
                SetText(searchBox, "牛奶");
                WaitUntil(delegate { return HasChildWithText(_main, "找到 1 条"); }, 4000, "one search result");
                Thread.Sleep(200);
                Screenshot(_main, Shot("11-main-search.png"));
                SetText(searchBox, string.Empty);
                WaitUntil(delegate { return HasChildWithText(_main, "共 1 条记录"); }, 4000, "cleared search restores count");

                Step("external CLI write refreshes the open main window");
                string cliExe = Path.Combine(Path.GetDirectoryName(_exe), "shouji-cli.exe");
                Assert(File.Exists(cliExe), "shouji-cli.exe missing next to ShouJi.exe");
                Process externalAdd = Process.Start(new ProcessStartInfo
                {
                    FileName = cliExe,
                    Arguments = "--data-dir \"" + _dataDir + "\" add --confirm -- 外部写入测试",
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(_exe)
                });
                Assert(externalAdd != null, "external CLI process did not start");
                Assert(externalAdd.WaitForExit(10000), "external CLI process did not exit");
                Assert(externalAdd.ExitCode == 0, "external CLI add failed: " + externalAdd.ExitCode);
                externalAdd.Dispose();
                WaitUntil(delegate { return HasButton(_main, "全部 2"); }, 5000, "main window shows externally added note");
                WaitUntil(delegate { return SafeRead(_logPath).IndexOf("检测到外部更新", StringComparison.Ordinal) >= 0; },
                    5000, "external reload logged");
                Assert(LoadNotes().Count == 2, "external add should leave two notes");
                Thread.Sleep(200);
                Screenshot(_main, Shot("11b-main-external-reload.png"));
                NoteStore cleanupStore = new NoteStore(_notesPath);
                Note addedExternally = null;
                foreach (Note candidate in cleanupStore.Query(null, NoteView.All))
                {
                    if (candidate.Text == "外部写入测试")
                        addedExternally = candidate;
                }
                Assert(addedExternally != null, "externally added note not found on disk");
                cleanupStore.Delete(addedExternally.Id);
                WaitUntil(delegate { return HasButton(_main, "全部 1"); }, 5000, "main window follows external delete");

                Step("main WM_CLOSE hides to tray and a second launch brings it back");
                PostMessage(_main, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                WaitUntil(delegate { return !IsWindowVisible(_main); }, 4000, "main hides on WM_CLOSE");
                Process showAgain = Process.Start(new ProcessStartInfo
                {
                    FileName = _exe,
                    Arguments = "--data-dir \"" + _dataDir + "\"",
                    UseShellExecute = false,
                    WorkingDirectory = Path.GetDirectoryName(_exe)
                });
                Assert(showAgain != null, "second process for showing main did not start");
                Assert(showAgain.WaitForExit(4000), "second process for showing main did not exit");
                WaitUntil(delegate { return IsWindowVisible(_main); }, 5000, "main visible again after second launch");
                Thread.Sleep(300);

                Step("export button opens the native save dialog (cancelled)");
                ClickButton(_main, "导出 Markdown");
                IntPtr saveDialog = WaitForTopWindow("导出 Markdown", true, 6000);
                Thread.Sleep(800);
                Screenshot(saveDialog, Shot("12-export-dialog.png"));
                PostMessage(saveDialog, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                WaitUntil(delegate { return !IsWindowVisible(saveDialog); }, 4000, "save dialog closed");

                Step("exit through the hidden message window");
                PostMessage(_messageWindow, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                WaitUntil(delegate { return _app.WaitForExit(200); }, 5000, "app exits cleanly");
                Assert(_app.ExitCode == 0, "app exit code should be 0 but was " + _app.ExitCode);
                _app.Dispose();
                _app = null;

                Step("due reminder fires as a toast after restart");
                NoteStore external = new NoteStore(_notesPath);
                Note reminderNote = external.Query(null, NoteView.All)[0];
                external.SetReminder(reminderNote.Id, DateTime.UtcNow.AddSeconds(-2));
                StartApp();
                _main = WaitForTopWindow("随手记", true, 10000);
                _messageWindow = WaitForTopWindow("ShouJiMessageWindow", false, 5000);
                IntPtr toast = WaitForTopWindow("随手记通知", true, 6000);
                Screenshot(toast, Shot("13-reminder-toast.png"));
                WaitUntil(delegate { return SafeRead(_logPath).IndexOf("全局快捷键已注册：Ctrl + P", StringComparison.Ordinal) >= 0; },
                    5000, "custom hotkey survives restart");
                WaitUntil(delegate { return LoadNote(noteId).ReminderNotified; }, 5000, "due reminder marked notified");
                PostMessage(_messageWindow, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                WaitUntil(delegate { return _app.WaitForExit(200); }, 5000, "app exits after reminder check");
                Assert(_app.ExitCode == 0, "second exit code should be 0");
                _app.Dispose();
                _app = null;

                Console.WriteLine();
                Console.WriteLine("UI_SMOKE_PASS");
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine();
                Console.WriteLine("UI_SMOKE_FAIL: " + ex);
                try
                {
                    if (_main != IntPtr.Zero && IsWindowVisible(_main))
                        Screenshot(_main, Path.Combine(_shotDir, "failure-screen.png"));
                }
                catch
                {
                }
                return 1;
            }
            finally
            {
                if (_app != null)
                {
                    try
                    {
                        if (!_app.HasExited)
                        {
                            _app.Kill();
                            _app.WaitForExit(3000);
                        }
                    }
                    catch
                    {
                    }
                    _app.Dispose();
                }
            }
        }

        private static void StartApp()
        {
            _app = Process.Start(new ProcessStartInfo
            {
                FileName = _exe,
                Arguments = "--data-dir \"" + _dataDir + "\"",
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(_exe)
            });
            Assert(_app != null, "app did not start");
            _pid = _app.Id;
            Console.WriteLine("started pid " + _pid);
        }

        private static string Shot(string name)
        {
            return Path.Combine(_shotDir, name);
        }

        private static void Step(string name)
        {
            Console.WriteLine("STEP " + name);
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new Exception(message);
        }

        private static void WaitUntil(Func<bool> condition, int timeoutMs, string description)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < timeoutMs)
            {
                bool ok;
                try { ok = condition(); }
                catch { ok = false; }
                if (ok)
                    return;
                Thread.Sleep(40);
            }
            throw new Exception("timeout waiting for: " + description);
        }

        private static string SafeRead(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return string.Empty;
                return File.ReadAllText(path, new UTF8Encoding(false));
            }
            catch
            {
                return string.Empty;
            }
        }

        private static IList<Note> LoadNotes()
        {
            if (!File.Exists(_notesPath))
                return new List<Note>();
            NoteStore store = new NoteStore(_notesPath);
            return store.Query(null, NoteView.All);
        }

        private static Note LoadNote(string id)
        {
            if (!File.Exists(_notesPath))
                return null;
            NoteStore store = new NoteStore(_notesPath);
            return store.Get(id);
        }

        private static string GetText(IntPtr hWnd)
        {
            // GetWindowText returns "" for edit controls owned by another process.
            // WM_GETTEXT works for all Win32/WinForms controls and for top-level captions.
            int length = (int)SendMessage(hWnd, 0x000E, IntPtr.Zero, IntPtr.Zero); // WM_GETTEXTLENGTH
            int capacity = Math.Max(256, Math.Min(length + 2, 4 * 1024 * 1024));
            StringBuilder sb = new StringBuilder(capacity);
            SendMessageGetText(hWnd, 0x000D, new IntPtr(capacity), sb); // WM_GETTEXT
            return sb.ToString();
        }

        private static string GetClass(IntPtr hWnd)
        {
            StringBuilder sb = new StringBuilder(512);
            GetClassName(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        private static RECT GetRect(IntPtr hWnd)
        {
            RECT r;
            GetWindowRect(hWnd, out r);
            return r;
        }

        private static List<WindowInfo> TopWindows()
        {
            List<WindowInfo> list = new List<WindowInfo>();
            EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                uint pid;
                GetWindowThreadProcessId(h, out pid);
                if (pid == (uint)_pid)
                {
                    WindowInfo w = new WindowInfo();
                    w.Handle = h;
                    w.Title = GetText(h);
                    w.ClassName = GetClass(h);
                    w.Visible = IsWindowVisible(h);
                    w.Rect = GetRect(h);
                    list.Add(w);
                }
                return true;
            }, IntPtr.Zero);
            return list;
        }

        private static List<WindowInfo> ChildWindows(IntPtr parent)
        {
            List<WindowInfo> list = new List<WindowInfo>();
            EnumChildWindows(parent, delegate(IntPtr h, IntPtr l)
            {
                WindowInfo w = new WindowInfo();
                w.Handle = h;
                w.Title = GetText(h);
                w.ClassName = GetClass(h);
                w.Visible = IsWindowVisible(h);
                w.Rect = GetRect(h);
                list.Add(w);
                return true;
            }, IntPtr.Zero);
            return list;
        }

        private static IntPtr FindTopWindow(string title, bool visible, int timeoutMs)
        {
            Stopwatch watch = Stopwatch.StartNew();
            do
            {
                List<WindowInfo> windows = TopWindows();
                for (int i = 0; i < windows.Count; i++)
                {
                    if (windows[i].Title == title && windows[i].Visible == visible)
                        return windows[i].Handle;
                }
                Thread.Sleep(40);
            } while (watch.ElapsedMilliseconds < timeoutMs);
            throw new Exception("timeout finding top window: " + title + " visible=" + visible);
        }

        private static IntPtr WaitForTopWindow(string title, bool visible, int timeoutMs)
        {
            return FindTopWindow(title, visible, timeoutMs);
        }

        private static IntPtr WaitForNewTopWindow(IntPtr[] known, int timeoutMs)
        {
            Stopwatch watch = Stopwatch.StartNew();
            do
            {
                List<WindowInfo> windows = TopWindows();
                for (int i = 0; i < windows.Count; i++)
                {
                    if (!windows[i].Visible)
                        continue;
                    bool isKnown = false;
                    for (int k = 0; k < known.Length; k++)
                    {
                        if (known[k] == windows[i].Handle)
                        {
                            isKnown = true;
                            break;
                        }
                    }
                    if (!isKnown)
                        return windows[i].Handle;
                }
                Thread.Sleep(40);
            } while (watch.ElapsedMilliseconds < timeoutMs);
            throw new Exception("timeout waiting for a new top window");
        }

        private static IntPtr FindChild(IntPtr parent, Func<WindowInfo, bool> predicate, bool requireVisible)
        {
            List<WindowInfo> children = ChildWindows(parent);
            for (int i = 0; i < children.Count; i++)
            {
                if (requireVisible && !children[i].Visible)
                    continue;
                if (predicate(children[i]))
                    return children[i].Handle;
            }
            return IntPtr.Zero;
        }

        private static bool HasButton(IntPtr parent, string text)
        {
            return FindChild(parent, delegate(WindowInfo w)
            {
                return w.Visible && w.Title == text
                       && w.ClassName.IndexOf("BUTTON", StringComparison.OrdinalIgnoreCase) >= 0;
            }, true) != IntPtr.Zero;
        }

        private static bool HasChildWithText(IntPtr parent, string text)
        {
            return FindChild(parent, delegate(WindowInfo w)
            {
                return w.Visible && w.Title == text;
            }, true) != IntPtr.Zero;
        }

        private static IntPtr FindEdit(IntPtr parent)
        {
            IntPtr found = FindChild(parent, delegate(WindowInfo w)
            {
                return w.Visible && w.ClassName.IndexOf("EDIT", StringComparison.OrdinalIgnoreCase) >= 0;
            }, true);
            if (found == IntPtr.Zero)
                throw new Exception("edit control not found in window " + GetText(parent));
            return found;
        }

        private static void SetText(IntPtr hWnd, string text)
        {
            // EM_REPLACESEL behaves like a user edit and raises WinForms TextChanged
            // (plain cross-process WM_SETTEXT changes the native text without it).
            SendMessage(hWnd, EM_SETSEL, IntPtr.Zero, new IntPtr(-1));
            SendMessageText(hWnd, EM_REPLACESEL, new IntPtr(1), text);
        }

        private static void ClickButton(IntPtr parent, string text)
        {
            IntPtr button = FindChild(parent, delegate(WindowInfo w)
            {
                return w.Visible && w.Title == text
                       && w.ClassName.IndexOf("BUTTON", StringComparison.OrdinalIgnoreCase) >= 0;
            }, true);
            if (button == IntPtr.Zero)
                throw new Exception("button not found: " + text + " in " + GetText(parent));
            if (!IsWindowEnabled(button))
                throw new Exception("button disabled: " + text);
            PostMessage(button, BM_CLICK, IntPtr.Zero, IntPtr.Zero);
        }

        private static void ClickCloseButton(IntPtr window)
        {
            IntPtr button = FindChild(window, delegate(WindowInfo w)
            {
                return w.Visible && w.Title == "×"
                       && w.ClassName.IndexOf("BUTTON", StringComparison.OrdinalIgnoreCase) >= 0;
            }, true);
            if (button == IntPtr.Zero)
                throw new Exception("close button not found in " + GetText(window));
            PostMessage(button, BM_CLICK, IntPtr.Zero, IntPtr.Zero);
        }

        private static void SendCtrlP()
        {
            // keybd_event feeds the real keyboard state that WinForms reads through
            // Control.ModifierKeys, so the recording UI sees a genuine Ctrl+P.
            const byte VK_LCONTROL = 0xA2;
            const byte VK_P = 0x50;
            keybd_event(VK_LCONTROL, 0, 0, UIntPtr.Zero);
            Thread.Sleep(40);
            keybd_event(VK_P, 0, 0, UIntPtr.Zero);
            Thread.Sleep(40);
            keybd_event(VK_P, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            Thread.Sleep(30);
            keybd_event(VK_LCONTROL, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            Thread.Sleep(150);
        }

        private static void Screenshot(IntPtr hWnd, string path)
        {
            bool wasTopmost = (GetWindowLong(hWnd, GWL_EXSTYLE) & WS_EX_TOPMOST) != 0;
            SetWindowPos(hWnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            SetForegroundWindow(hWnd);
            Thread.Sleep(320);
            RECT r = GetRect(hWnd);
            int width = Math.Max(1, r.Right - r.Left);
            int height = Math.Max(1, r.Bottom - r.Top);
            using (Bitmap bitmap = new Bitmap(width, height))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    graphics.CopyFromScreen(r.Left, r.Top, 0, 0, new Size(width, height));
                }
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                bitmap.Save(path, ImageFormat.Png);
            }
            if (!wasTopmost)
                SetWindowPos(hWnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            Console.WriteLine("shot " + Path.GetFileName(path) + " " + width + "x" + height);
        }
    }
}
