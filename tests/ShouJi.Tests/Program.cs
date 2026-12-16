using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ShouJi.Core;

namespace ShouJi.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;
        private static string _root;

        private static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            _root = Path.Combine(Path.GetTempPath(), "ShouJiTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);

            try
            {
                Run("AddAndPersist", TestAddAndPersist);
                Run("RejectEmptyText", TestRejectEmptyText);
                Run("EditAndTimestamps", TestEditAndTimestamps);
                Run("SearchViewsAndSorting", TestSearchViewsAndSorting);
                Run("PinArchiveAndPositions", TestPinArchiveAndPositions);
                Run("ReminderLifecycle", TestReminderLifecycle);
                Run("DeletePersists", TestDeletePersists);
                Run("BackupRecovery", TestBackupRecovery);
                Run("BackupRecoveryMissingMain", TestBackupRecoveryMissingMain);
                Run("CorruptWithoutBackupThrows", TestCorruptWithoutBackupThrows);
                Run("MarkdownExport", TestMarkdownExport);
                Run("SettingsRoundTrip", TestSettingsRoundTrip);
                Run("CorruptSettingsFallback", TestCorruptSettingsFallback);
                Run("ChangedEventOnlyOnSuccess", TestChangedEventOnlyOnSuccess);
                Run("LongTextAndUnicode", TestLongTextAndUnicode);
                Run("ReloadSeesExternalAdd", ReloadTests.ReloadSeesExternalAdd);
                Run("ReloadSeesExternalEditAndArchive", ReloadTests.ReloadSeesExternalEditAndArchive);
                Run("ReloadDetectsSameLengthEdit", ReloadTests.ReloadDetectsSameLengthEdit);
                Run("MutateReloadsBeforeWriting", ReloadTests.MutateReloadsBeforeWriting);
                Run("ReloadAfterInitialEmptyFile", ReloadTests.ReloadAfterInitialEmptyFile);
                Run("CorruptExternalFileKeepsMemory", ReloadTests.CorruptExternalFileKeepsMemory);
                Run("FailedMutateAfterReloadStillNotifies", ReloadTests.FailedMutateAfterReloadStillNotifies);
                Run("ReloadIgnoresMissingFile", ReloadTests.ReloadIgnoresMissingFile);
                Run("HotkeyParseCtrlP", HotkeySpecTests.ParseCtrlP);
                Run("HotkeyParseAcceptsCaseAndOrder", HotkeySpecTests.ParseAcceptsCaseAndOrder);
                Run("HotkeyParseSpaceKeepsDisplay", HotkeySpecTests.ParseSpaceKeepsDisplay);
                Run("HotkeyParseRejectsInvalidCombinations", HotkeySpecTests.ParseRejectsInvalidCombinations);
                Run("HotkeyCreateFromRecordedKeys", HotkeySpecTests.CreateFromRecordedKeys);
                Run("TransientLockDoesNotTriggerBackupRecovery", ReloadTests.TransientLockDoesNotTriggerBackupRecovery);
            }
            finally
            {
                try { Directory.Delete(_root, true); } catch { }
            }

            Console.WriteLine();
            Console.WriteLine("RESULT passed=" + _passed + " failed=" + _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action body)
        {
            try
            {
                body();
                _passed++;
                Console.WriteLine("PASS " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("FAIL " + name + ": " + ex.ToString());
            }
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition)
                throw new Exception(message ?? "assertion failed");
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception((message ?? "values differ") + " expected=[" + expected + "] actual=[" + actual + "]");
        }

        private static void AssertContains(string haystack, string needle, string message)
        {
            if (haystack == null || haystack.IndexOf(needle, StringComparison.Ordinal) < 0)
                throw new Exception((message ?? "substring missing") + ": " + needle);
        }

        private static void AssertThrows<TException>(Action action, string message) where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException)
            {
                return;
            }
            throw new Exception(message ?? ("expected " + typeof(TException).Name));
        }

        private static string NewPath(string name)
        {
            string dir = Path.Combine(_root, name);
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "notes.json");
        }

        private static void TestAddAndPersist()
        {
            string path = NewPath("add");
            DateTime created = new DateTime(2026, 12, 16, 10, 30, 15, DateTimeKind.Utc);
            NoteStore store = new NoteStore(path);
            Note added = store.Add("  Hello\r\nWorld   ", created);
            AssertEqual("  Hello\nWorld", added.Text, "newlines normalized and trailing whitespace removed");
            AssertEqual(created, added.CreatedAtUtc, "created time");
            AssertEqual(DateTimeKind.Utc, added.CreatedAtUtc.Kind, "UTC kind");
            AssertTrue(added.Id.Length >= 16, "id generated");

            NoteStore reopened = new NoteStore(path);
            Note loaded = reopened.Get(added.Id);
            AssertTrue(loaded != null, "note persisted");
            AssertEqual("  Hello\nWorld", loaded.Text, "text after reopen");
            AssertEqual(created, loaded.CreatedAtUtc, "created time after reopen");
            AssertEqual(created, loaded.UpdatedAtUtc, "updated time after reopen");
            AssertTrue(File.Exists(path), "data file exists");
            AssertTrue(!File.Exists(path + ".bak"), "no backup on first save");
        }

        private static void TestRejectEmptyText()
        {
            string path = NewPath("empty");
            NoteStore store = new NoteStore(path);
            AssertThrows<ArgumentException>(delegate { store.Add("   \r\n "); }, "whitespace note rejected");
            AssertThrows<ArgumentException>(delegate { store.Add(null); }, "null note rejected");
            AssertEqual(0, store.Query(null, NoteView.All).Count, "no note added");
            AssertTrue(!File.Exists(path), "no file written for rejected note");
        }

        private static void TestEditAndTimestamps()
        {
            string path = NewPath("edit");
            DateTime first = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            DateTime second = first.AddMinutes(5);
            NoteStore store = new NoteStore(path);
            Note n = store.Add("first", first);
            Note updated = store.Update(n.Id, "second\r\nline", second);
            AssertEqual("second\nline", updated.Text, "updated text");
            AssertEqual(first, updated.CreatedAtUtc, "created stays");
            AssertEqual(second, updated.UpdatedAtUtc, "updated changes");
            AssertThrows<KeyNotFoundException>(delegate { store.Update("missing", "x", second); }, "missing id rejected");
            NoteStore reopened = new NoteStore(path);
            AssertEqual("second\nline", reopened.Get(n.Id).Text, "edit persisted");
            AssertEqual(second, reopened.Get(n.Id).UpdatedAtUtc, "edit timestamp persisted");
        }

        private static void TestSearchViewsAndSorting()
        {
            string path = NewPath("search");
            NoteStore store = new NoteStore(path);
            DateTime t1 = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc);
            Note a = store.Add("Meeting notes 关于预算会议", t1);
            Note b = store.Add("买牛奶和面包", t1.AddMinutes(1));
            Note c = store.Add("更多会议记录", t1.AddMinutes(2));

            AssertEqual(2, store.Query("会议", NoteView.All).Count, "Chinese search");
            AssertEqual(1, store.Query("meeting", NoteView.All).Count, "case-insensitive search");
            AssertEqual(3, store.Query("   ", NoteView.All).Count, "blank query returns all");
            AssertEqual(0, store.Query("不存在的关键词", NoteView.All).Count, "no match");

            store.SetPinned(a.Id, true);
            IList<Note> all = store.Query(null, NoteView.All);
            AssertEqual(a.Id, all[0].Id, "pinned note sorts first despite older timestamp");
            AssertEqual(1, store.Query(null, NoteView.Pinned).Count, "pinned view");
            AssertEqual("更多会议记录", store.Query(null, NoteView.All)[1].Text, "newest unpinned next");

            store.SetArchived(c.Id, true);
            AssertEqual(2, store.Query(null, NoteView.All).Count, "archived removed from all");
            AssertEqual(1, store.Query(null, NoteView.Archived).Count, "archived view");
            AssertEqual(c.Id, store.Query(null, NoteView.Archived)[0].Id, "archived item correct");
            AssertEqual(2, store.Count(NoteView.All), "count all");

            string localDate = c.CreatedAtUtc.ToLocalTime().ToString("yyyy-MM-dd");
            AssertTrue(store.Query(localDate, NoteView.Archived).Count >= 1, "date search finds local date");
        }

        private static void TestPinArchiveAndPositions()
        {
            string path = NewPath("flags");
            NoteStore store = new NoteStore(path);
            Note n = store.Add("flag note", new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc));
            store.SetPinned(n.Id, true);
            store.SetStickyPosition(n.Id, 123, 456);
            Note afterPin = store.Get(n.Id);
            AssertTrue(afterPin.IsPinned, "pinned");
            AssertEqual(123, afterPin.StickyX, "sticky x");
            AssertEqual(456, afterPin.StickyY, "sticky y");

            NoteStore reopened = new NoteStore(path);
            AssertTrue(reopened.Get(n.Id).IsPinned, "pin persisted");
            AssertEqual(123, reopened.Get(n.Id).StickyX, "sticky x persisted");
            AssertEqual(456, reopened.Get(n.Id).StickyY, "sticky y persisted");

            reopened.SetArchived(n.Id, true);
            Note archived = reopened.Get(n.Id);
            AssertTrue(archived.IsArchived, "archived");
            AssertTrue(!archived.IsPinned, "archive clears pin");
            AssertEqual(0, reopened.Query(null, NoteView.Pinned).Count, "not in pinned view");
            reopened.SetArchived(n.Id, false);
            AssertTrue(!reopened.Get(n.Id).IsArchived, "restored");
            AssertTrue(!reopened.Get(n.Id).IsPinned, "restore stays unpinned");
        }

        private static void TestReminderLifecycle()
        {
            string path = NewPath("reminders");
            NoteStore store = new NoteStore(path);
            DateTime baseTime = new DateTime(2026, 4, 1, 12, 0, 0, DateTimeKind.Utc);
            Note n = store.Add("remind me", baseTime);
            store.SetReminder(n.Id, baseTime.AddMinutes(10));
            AssertEqual(0, store.GetDueReminders(baseTime).Count, "future not due");
            AssertEqual(1, store.GetDueReminders(baseTime.AddMinutes(10)).Count, "due at exact time");
            AssertEqual(1, store.GetDueReminders(baseTime.AddMinutes(11)).Count, "due after time");

            store.MarkReminderNotified(n.Id);
            AssertEqual(0, store.GetDueReminders(baseTime.AddMinutes(11)).Count, "notified not due again");
            AssertTrue(store.Get(n.Id).ReminderNotified, "notified flag persisted");

            store.SetReminder(n.Id, baseTime.AddMinutes(-1));
            NoteStore reopened = new NoteStore(path);
            AssertEqual(1, reopened.GetDueReminders(baseTime).Count, "past reminder due");
            AssertTrue(!reopened.Get(n.Id).ReminderNotified, "new reminder resets notified flag");
            AssertEqual(baseTime.AddMinutes(-1), reopened.Get(n.Id).RemindAtUtc, "reminder time persisted");

            reopened.SetArchived(n.Id, true);
            AssertEqual(0, reopened.GetDueReminders(baseTime).Count, "archived reminder skipped");
            reopened.SetArchived(n.Id, false);
            reopened.SetReminder(n.Id, null);
            AssertTrue(reopened.Get(n.Id).RemindAtUtc == null, "reminder cleared");
            AssertTrue(!reopened.Get(n.Id).ReminderNotified, "cleared flag reset");
        }

        private static void TestDeletePersists()
        {
            string path = NewPath("delete");
            NoteStore store = new NoteStore(path);
            Note n = store.Add("delete me");
            store.Delete(n.Id);
            AssertEqual(0, store.Query(null, NoteView.All).Count, "deleted in memory");
            NoteStore reopened = new NoteStore(path);
            AssertEqual(0, reopened.Query(null, NoteView.All).Count, "deleted after reopen");
            AssertThrows<KeyNotFoundException>(delegate { reopened.Delete(n.Id); }, "delete missing throws");
        }

        private static void TestBackupRecovery()
        {
            string path = NewPath("backup");
            NoteStore store = new NoteStore(path);
            DateTime t = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);
            Note n = store.Add("original", t);
            store.Update(n.Id, "changed", t.AddMinutes(1));
            AssertTrue(File.Exists(path + ".bak"), "backup exists after second save");

            File.WriteAllText(path, "{ this is not valid json", new UTF8Encoding(false));
            NoteStore recovered = new NoteStore(path);
            AssertTrue(recovered.LoadedFromBackup, "loaded from backup flag");
            AssertTrue(!string.IsNullOrEmpty(recovered.LoadNotice), "load notice present");
            AssertEqual("original", recovered.Get(n.Id).Text, "backup content recovered");
            string[] quarantine = Directory.GetFiles(Path.GetDirectoryName(path), "notes.json.corrupt-*");
            AssertTrue(quarantine.Length == 1, "corrupt main quarantined");
            AssertTrue(File.ReadAllText(quarantine[0]).IndexOf("not valid json", StringComparison.Ordinal) >= 0, "quarantine kept original bytes");

            Note second = recovered.Add("after recovery", t.AddMinutes(2));
            NoteStore normal = new NoteStore(path);
            AssertTrue(!normal.LoadedFromBackup, "normal reopen after recovery");
            AssertEqual(2, normal.Query(null, NoteView.All).Count, "recovered plus new note persisted");
            AssertEqual("original", normal.Get(n.Id).Text, "recovered original still there");
            AssertEqual("after recovery", normal.Get(second.Id).Text, "new note persisted");
        }

        private static void TestBackupRecoveryMissingMain()
        {
            string path = NewPath("missing-main");
            NoteStore store = new NoteStore(path);
            Note n = store.Add("v1");
            store.Update(n.Id, "v2");
            File.Delete(path);
            NoteStore recovered = new NoteStore(path);
            AssertTrue(recovered.LoadedFromBackup, "missing main uses backup");
            AssertEqual("v1", recovered.Get(n.Id).Text, "backup content when main missing");
            AssertContains(recovered.LoadNotice, "未找到主数据文件", "missing-main notice");
            AssertTrue(File.Exists(path), "main recreated");
        }

        private static void TestCorruptWithoutBackupThrows()
        {
            string dir = Path.Combine(_root, "corrupt-no-backup");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "notes.json");
            File.WriteAllText(path, "not json at all", new UTF8Encoding(false));
            AssertThrows<NoteStoreException>(delegate { new NoteStore(path); }, "corrupt data without backup throws");
            AssertTrue(File.ReadAllText(path) == "not json at all", "corrupt file untouched when no backup");
        }

        private static void TestMarkdownExport()
        {
            DateTime t1 = new DateTime(2026, 6, 1, 1, 0, 0, DateTimeKind.Utc);
            DateTime t2 = t1.AddHours(2);
            Note n1 = new Note();
            n1.Id = "a"; n1.Text = "第一条\n第二行"; n1.CreatedAtUtc = t1; n1.UpdatedAtUtc = t1;
            Note n2 = new Note();
            n2.Id = "b"; n2.Text = "第二条"; n2.CreatedAtUtc = t2; n2.UpdatedAtUtc = t2.AddMinutes(5);
            n2.IsPinned = true; n2.RemindAtUtc = t2.AddHours(1);
            List<Note> notes = new List<Note> { n2, n1 };
            DateTime generated = new DateTime(2026, 6, 2, 20, 0, 0, DateTimeKind.Unspecified);
            string md = MarkdownExporter.Build(notes, generated, "全部记录 · 搜索「测试」");
            AssertContains(md, "# 随手记导出", "title");
            AssertContains(md, "- 导出时间：2026-06-02 20:00", "export time");
            AssertContains(md, "- 条目数：2", "count");
            AssertContains(md, "- 范围：全部记录 · 搜索「测试」", "scope");
            int i1 = md.IndexOf("第一条", StringComparison.Ordinal);
            int i2 = md.IndexOf("第二条", StringComparison.Ordinal);
            AssertTrue(i1 >= 0 && i2 > i1, "oldest first");
            AssertContains(md, "> 已贴到桌面 · 提醒：", "pinned and reminder metadata");
            AssertContains(md, "更新于 ", "updated metadata");
            AssertContains(md, "第一条\n第二行", "multiline body preserved");

            string empty = MarkdownExporter.Build(new List<Note>(), generated, "全部记录");
            AssertContains(empty, "（没有可导出的记录）", "empty export note");

            string exportPath = Path.Combine(_root, "export", "out.md");
            MarkdownExporter.SaveToFile(exportPath, notes, generated, "全部记录");
            AssertTrue(File.Exists(exportPath), "export file written");
            AssertContains(File.ReadAllText(exportPath, new UTF8Encoding(false)), "第一条", "file content");
        }

        private static void TestSettingsRoundTrip()
        {
            string dir = Path.Combine(_root, "settings");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "settings.json");
            AppSettings settings = new AppSettings();
            settings.HotkeyPreset = "Ctrl+Shift+Space";
            settings.TrayHintShown = true;
            settings.LastExportDirectory = dir;
            settings.Save(path);
            string warning;
            AppSettings loaded = AppSettings.Load(path, out warning);
            AssertTrue(warning == null, "no warning on valid settings");
            AssertEqual("Ctrl+Shift+Space", loaded.HotkeyPreset, "hotkey roundtrip");
            AssertTrue(loaded.TrayHintShown, "tray flag roundtrip");
            AssertEqual(dir, loaded.LastExportDirectory, "export directory roundtrip");
        }

        private static void TestCorruptSettingsFallback()
        {
            string dir = Path.Combine(_root, "settings-bad");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "settings.json");
            File.WriteAllText(path, "{{broken", new UTF8Encoding(false));
            string warning;
            AppSettings loaded = AppSettings.Load(path, out warning);
            AssertTrue(!string.IsNullOrEmpty(warning), "warning on corrupt settings");
            AssertEqual(AppSettings.DefaultHotkeyPreset, loaded.HotkeyPreset, "default hotkey");
            AssertTrue(!loaded.TrayHintShown, "default flags");
        }

        private static void TestChangedEventOnlyOnSuccess()
        {
            string path = NewPath("events");
            NoteStore store = new NoteStore(path);
            int count = 0;
            store.Changed += delegate { count++; };
            Note n = store.Add("x");
            AssertEqual(1, count, "add fires once");
            store.Query(null, NoteView.All);
            AssertEqual(1, count, "query does not fire");
            try { store.Add("   "); } catch (ArgumentException) { }
            AssertEqual(1, count, "failed add does not fire");
            try { store.Update("missing", "text"); } catch (KeyNotFoundException) { }
            AssertEqual(1, count, "failed update does not fire");
            store.SetPinned(n.Id, true);
            AssertEqual(2, count, "pin fires once");
        }

        private static void TestLongTextAndUnicode()
        {
            string path = NewPath("long");
            NoteStore store = new NoteStore(path);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 2000; i++)
                sb.Append("长文本😀 line ").Append(i).Append("\n");
            string text = sb.ToString();
            Note n = store.Add(text);
            NoteStore reopened = new NoteStore(path);
            AssertEqual(text.TrimEnd(), reopened.Get(n.Id).Text, "long unicode text roundtrip");
            AssertEqual(1, reopened.Query("line 1999", NoteView.All).Count, "search in long text");
        }
    }
}
