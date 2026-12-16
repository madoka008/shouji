using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using ShouJi.Core;

namespace ShouJi.Tests
{
    /// <summary>同一数据文件被两个 NoteStore（模拟界面与 CLI）同时使用时的一致性。</summary>
    internal static class ReloadTests
    {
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

        private static string NewPath(string name)
        {
            string dir = Path.Combine(Path.GetTempPath(), "ShouJiReloadTests-" + name + "-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "notes.json");
        }

        private static void Cleanup(string path)
        {
            try { Directory.Delete(Path.GetDirectoryName(path), true); } catch { }
        }

        public static void ReloadSeesExternalAdd()
        {
            string path = NewPath("external-add");
            try
            {
                NoteStore viewer = new NoteStore(path);
                int changed = 0;
                viewer.Changed += delegate { changed++; };

                NoteStore writer = new NoteStore(path);
                Note added = writer.Add("来自外部的新记录");

                AssertTrue(viewer.ReloadIfChanged(), "file created externally is detected");
                AssertEqual(1, changed, "reload raises Changed once");
                AssertEqual(1, viewer.Query(null, NoteView.All).Count, "reloaded note visible");
                AssertEqual(added.Id, viewer.Query(null, NoteView.All)[0].Id, "reloaded note id");
                AssertTrue(!viewer.ReloadIfChanged(), "no change on second reload");
                AssertEqual(1, changed, "no spurious Changed");
            }
            finally { Cleanup(path); }
        }

        public static void ReloadSeesExternalEditAndArchive()
        {
            string path = NewPath("external-edit");
            try
            {
                NoteStore viewer = new NoteStore(path);
                Note n = viewer.Add("会变长的旧正文");
                NoteStore writer = new NoteStore(path);
                Thread.Sleep(30);
                writer.Update(n.Id, "来自外部进程的修改");
                AssertTrue(viewer.ReloadIfChanged(), "external update detected");
                AssertEqual("来自外部进程的修改", viewer.Get(n.Id).Text, "external edit loaded");

                Thread.Sleep(30);
                writer.SetArchived(n.Id, true);
                AssertTrue(viewer.ReloadIfChanged(), "external archive detected");
                AssertTrue(viewer.Get(n.Id).IsArchived, "archived flag loaded");
                AssertEqual(0, viewer.Query(null, NoteView.All).Count, "archived removed from all view");

                Thread.Sleep(30);
                writer.SetArchived(n.Id, false);
                AssertTrue(viewer.ReloadIfChanged(), "external restore detected");
                AssertTrue(!viewer.Get(n.Id).IsArchived, "restored flag loaded");
            }
            finally { Cleanup(path); }
        }

        public static void ReloadDetectsSameLengthEdit()
        {
            string path = NewPath("same-length");
            try
            {
                NoteStore viewer = new NoteStore(path);
                Note n = viewer.Add("AAAA");
                NoteStore writer = new NoteStore(path);
                writer.Update(n.Id, "BBBB");
                // 不依赖时钟粒度：显式把外部写入的 mtime 拨后，模拟真实的下一次外部保存。
                File.SetLastWriteTimeUtc(path, File.GetLastWriteTimeUtc(path).AddSeconds(2));
                AssertTrue(viewer.ReloadIfChanged(), "same-length external edit detected by timestamp");
                AssertEqual("BBBB", viewer.Get(n.Id).Text, "same-length edit loaded");
            }
            finally { Cleanup(path); }
        }

        public static void MutateReloadsBeforeWriting()
        {
            string path = NewPath("reload-before-write");
            try
            {
                NoteStore ui = new NoteStore(path);
                Note first = ui.Add("界面上的旧记录");

                // 界面不知道这次写入（模拟 CLI 在两帧之间完成的新增）。
                NoteStore cli = new NoteStore(path);
                Note second = cli.Add("外部新增的记录");

                ui.Update(first.Id, "界面更新的正文");

                NoteStore fresh = new NoteStore(path);
                AssertEqual(2, fresh.Query(null, NoteView.All).Count, "external add not overwritten by stale UI write");
                AssertEqual("外部新增的记录", fresh.Get(second.Id).Text, "external note still present");
                AssertEqual("界面更新的正文", fresh.Get(first.Id).Text, "UI write persisted");
                AssertTrue(ui.Get(second.Id) != null, "reloading store sees external note after mute");
            }
            finally { Cleanup(path); }
        }

        public static void ReloadAfterInitialEmptyFile()
        {
            string path = NewPath("initial-missing");
            try
            {
                // 构造时 notes.json 还不存在，之后才被 CLI 首次创建。
                NoteStore viewer = new NoteStore(path);
                AssertTrue(!File.Exists(path), "no file initially");
                NoteStore writer = new NoteStore(path);
                writer.Add("第一条");
                AssertTrue(viewer.ReloadIfChanged(), "newly created file is detected");
                AssertEqual(1, viewer.Query(null, NoteView.All).Count, "first note loaded");
            }
            finally { Cleanup(path); }
        }

        public static void CorruptExternalFileKeepsMemory()
        {
            string path = NewPath("corrupt-external");
            try
            {
                NoteStore store = new NoteStore(path);
                Note n = store.Add("保留在内存里的记录");
                int changed = 0;
                store.Changed += delegate { changed++; };

                File.WriteAllText(path, "{broken json", new UTF8Encoding(false));
                bool threw = false;
                try { store.ReloadIfChanged(); }
                catch (Exception) { threw = true; }

                AssertTrue(threw, "corrupt external file surfaces an error");
                AssertEqual(0, changed, "failed reload does not raise Changed");
                AssertEqual("保留在内存里的记录", store.Get(n.Id).Text, "in-memory note kept on failed reload");
                AssertEqual(1, store.Query(null, NoteView.All).Count, "memory untouched after failed reload");
            }
            finally { Cleanup(path); }
        }

        public static void FailedMutateAfterReloadStillNotifies()
        {
            string path = NewPath("failed-mutate-after-reload");
            try
            {
                NoteStore ui = new NoteStore(path);
                ui.Add("旧记录");
                NoteStore cli = new NoteStore(path);
                Note external = cli.Add("外部新增");

                int changed = 0;
                ui.Changed += delegate { changed++; };
                bool threw = false;
                try { ui.Update("missing-id", "不会写进去"); }
                catch (KeyNotFoundException) { threw = true; }

                AssertTrue(threw, "missing id still throws");
                AssertEqual(1, changed, "Changed fired so the UI can show the reloaded state");
                AssertTrue(ui.Get(external.Id) != null, "reloaded external note visible");
            }
            finally { Cleanup(path); }
        }

        public static void ReloadIgnoresMissingFile()
        {
            string path = NewPath("missing-after-created");
            try
            {
                NoteStore store = new NoteStore(path);
                Note n = store.Add("仍然在内存里");
                File.Delete(path);
                AssertTrue(!store.ReloadIfChanged(), "deleted file is not treated as an external edit");
                AssertEqual("仍然在内存里", store.Get(n.Id).Text, "memory kept when file vanishes");
            }
            finally { Cleanup(path); }
        }

        public static void TransientLockDoesNotTriggerBackupRecovery()
        {
            string path = NewPath("transient-lock");
            try
            {
                NoteStore seed = new NoteStore(path);
                Note n = seed.Add("v1");
                seed.Update(n.Id, "v2"); // also creates notes.json.bak
                AssertTrue(File.Exists(path + ".bak"), "backup exists before the test");
                int corruptBefore = Directory.GetFiles(Path.GetDirectoryName(path), "notes.json.corrupt-*").Length;

                // Simulate another process holding the file during File.Replace.
                FileStream exclusive = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                Thread closer = new Thread(delegate()
                {
                    Thread.Sleep(80);
                    try { exclusive.Dispose(); } catch { }
                });
                closer.IsBackground = true;
                closer.Start();

                NoteStore loaded = new NoteStore(path);
                AssertTrue(!loaded.LoadedFromBackup, "transient lock must not trigger backup recovery");
                AssertEqual("v2", loaded.Get(n.Id).Text, "current content is read after the lock is released");
                AssertEqual(corruptBefore, Directory.GetFiles(Path.GetDirectoryName(path), "notes.json.corrupt-*").Length,
                    "no quarantine file created for a transient lock");
            }
            finally { Cleanup(path); }
        }
    }
}
