using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ShouJi.Core;

namespace ShouJi.Cli
{
    internal sealed class UsageException : Exception
    {
        public UsageException(string message) : base(message) { }
    }

    internal static class Program
    {
        private const int DefaultLimit = 10;

        private static int Main(string[] args)
        {
            try
            {
                return Run(args);
            }
            catch (UsageException ex)
            {
                Console.Error.WriteLine("用法错误: " + ex.Message);
                return 64;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("错误: " + ex.Message);
                return 1;
            }
        }

        private static int Run(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);

            string dataDir = null;
            List<string> rest = new List<string>();
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a == "--data-dir" && i + 1 < args.Length)
                {
                    dataDir = args[++i];
                }
                else if (a.StartsWith("--data-dir=", StringComparison.Ordinal))
                {
                    dataDir = a.Substring("--data-dir=".Length);
                }
                else
                {
                    rest.Add(a);
                }
            }

            if (rest.Count == 0 || rest[0] == "help" || rest[0] == "--help" || rest[0] == "-h")
            {
                PrintHelp();
                return 0;
            }

            if (string.IsNullOrEmpty(dataDir))
                dataDir = DefaultDataDir();

            string command = rest[0].ToLowerInvariant();
            List<string> tail = rest.GetRange(1, rest.Count - 1);
            NoteStore store = new NoteStore(Path.Combine(dataDir, "notes.json"));

            switch (command)
            {
                case "search":
                    return CmdSearch(store, tail);
                case "get":
                    return CmdGet(store, tail);
                case "add":
                    return CmdAdd(store, tail);
                case "edit":
                    return CmdEdit(store, tail);
                case "archive":
                    return CmdArchive(store, tail, true);
                case "restore":
                    return CmdArchive(store, tail, false);
                default:
                    throw new UsageException("未知命令: " + command);
            }
        }

        private static string DefaultDataDir()
        {
            string env = Environment.GetEnvironmentVariable("SHOUJI_DATA_DIR");
            if (!string.IsNullOrEmpty(env))
                return env;
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ShouJi");
        }

        private static void PrintHelp()
        {
            Console.WriteLine("shouji-cli — 随手记 AI 通道（读写同一份 notes.json）");
            Console.WriteLine();
            Console.WriteLine("用法: shouji-cli [--data-dir <目录>] <命令> ...");
            Console.WriteLine();
            Console.WriteLine("  search [关键词] [--view all|archived|pinned] [--limit N]");
            Console.WriteLine("  get <id前缀>");
            Console.WriteLine("  add [--confirm] [--stdin] [-- 文本...]");
            Console.WriteLine("  edit <id前缀> [--confirm] [--stdin] [-- 新文本...]");
            Console.WriteLine("  archive <id前缀> [--confirm]");
            Console.WriteLine("  restore <id前缀> [--confirm]");
            Console.WriteLine();
            Console.WriteLine("写命令不加 --confirm 只打印预览，不写盘；确认后带 --confirm 重跑。");
            Console.WriteLine("--stdin 从 UTF-8 标准输入读全文（多行文本用它）。");
            Console.WriteLine("数据目录默认 %LOCALAPPDATA%\\ShouJi，也可用 --data-dir 或 SHOUJI_DATA_DIR。");
        }

        private static NoteView ParseView(string text)
        {
            if (text == null || text == "all") return NoteView.All;
            if (text == "archived") return NoteView.Archived;
            if (text == "pinned") return NoteView.Pinned;
            throw new UsageException("--view 只支持 all / archived / pinned");
        }

        private static int CmdSearch(NoteStore store, List<string> tail)
        {
            string viewName = "all";
            int limit = DefaultLimit;
            List<string> words = new List<string>();

            for (int i = 0; i < tail.Count; i++)
            {
                string a = tail[i];
                if (a == "--view")
                {
                    if (i + 1 >= tail.Count) throw new UsageException("--view 需要一个值");
                    viewName = tail[++i];
                }
                else if (a.StartsWith("--view=", StringComparison.Ordinal))
                {
                    viewName = a.Substring("--view=".Length);
                }
                else if (a == "--limit")
                {
                    if (i + 1 >= tail.Count) throw new UsageException("--limit 需要一个数字");
                    if (!int.TryParse(tail[++i], NumberStyles.Integer, CultureInfo.InvariantCulture, out limit))
                        throw new UsageException("--limit 不是数字");
                }
                else if (a.StartsWith("--limit=", StringComparison.Ordinal))
                {
                    if (!int.TryParse(a.Substring("--limit=".Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out limit))
                        throw new UsageException("--limit 不是数字");
                }
                else if (a == "--")
                {
                    for (int j = i + 1; j < tail.Count; j++) words.Add(tail[j]);
                    break;
                }
                else
                {
                    words.Add(a);
                }
            }

            if (limit < 1) throw new UsageException("--limit 必须 >= 1");
            if (limit > 200) limit = 200;

            string query = string.Join(" ", words.ToArray());
            IList<Note> matched = store.Query(query, ParseView(viewName));
            int total = matched.Count;
            int shown = Math.Min(limit, total);

            Console.WriteLine("matches: " + total);
            for (int i = 0; i < shown; i++)
            {
                Note n = matched[i];
                string flags = n.IsArchived ? "[archived] " : "";
                if (n.IsPinned) flags += "[pinned] ";
                Console.WriteLine(ShortId(n.Id) + "  " + LocalText(n.CreatedAtUtc) + "  " + flags + Snippet(n.Text, 120));
            }
            if (total > shown)
                Console.WriteLine("(" + (total - shown) + " more; narrow the query or use --limit)");
            return 0;
        }

        private static int CmdGet(NoteStore store, List<string> tail)
        {
            if (tail.Count != 1) throw new UsageException("get 需要且只需要一个 id 前缀");
            Note n = ResolveId(store, tail[0]);
            Console.WriteLine("id: " + n.Id);
            Console.WriteLine("created: " + LocalText(n.CreatedAtUtc) + "  updated: " + LocalText(n.UpdatedAtUtc));
            Console.WriteLine("status: " + StatusText(n));
            Console.WriteLine("---");
            Console.WriteLine(n.Text);
            return 0;
        }

        private static int CmdAdd(NoteStore store, List<string> tail)
        {
            bool confirm = false;
            bool useStdin = false;
            bool afterSep = false;
            List<string> textParts = new List<string>();

            for (int i = 0; i < tail.Count; i++)
            {
                string a = tail[i];
                if (afterSep) { textParts.Add(a); continue; }
                if (a == "--confirm") confirm = true;
                else if (a == "--stdin") useStdin = true;
                else if (a == "--") afterSep = true;
                else textParts.Add(a);
            }

            if (useStdin && textParts.Count > 0)
                throw new UsageException("用 --stdin 时就不要再在后面给文本");
            string text = useStdin ? ReadStdin() : string.Join(" ", textParts.ToArray());
            string normalized = NoteStore.NormalizeText(text);

            if (!confirm)
            {
                Console.WriteLine("PREVIEW add — 未写入。确认后将新建：");
                Console.WriteLine(normalized);
                Console.WriteLine("再次运行并加 --confirm 才会写入。");
                return 0;
            }

            Note created = store.Add(normalized);
            Console.WriteLine("ADDED " + ShortId(created.Id) + " " + LocalText(created.CreatedAtUtc));
            Console.WriteLine(created.Text);
            return 0;
        }

        private static int CmdEdit(NoteStore store, List<string> tail)
        {
            bool confirm = false;
            bool useStdin = false;
            bool afterSep = false;
            string idPrefix = null;
            List<string> textParts = new List<string>();

            for (int i = 0; i < tail.Count; i++)
            {
                string a = tail[i];
                if (afterSep) { textParts.Add(a); continue; }
                if (a == "--confirm") confirm = true;
                else if (a == "--stdin") useStdin = true;
                else if (a == "--") afterSep = true;
                else if (idPrefix == null) idPrefix = a;
                else textParts.Add(a);
            }

            if (idPrefix == null) throw new UsageException("edit 需要一个 id 前缀");
            if (useStdin && textParts.Count > 0)
                throw new UsageException("用 --stdin 时就不要再在后面给文本");
            string text = useStdin ? ReadStdin() : string.Join(" ", textParts.ToArray());
            string normalized = NoteStore.NormalizeText(text);

            Note old = ResolveId(store, idPrefix);
            if (!confirm)
            {
                Console.WriteLine("PREVIEW edit " + ShortId(old.Id) + " — 未写入。");
                Console.WriteLine("OLD:");
                Console.WriteLine(old.Text);
                Console.WriteLine("NEW:");
                Console.WriteLine(normalized);
                Console.WriteLine("再次运行并加 --confirm 才会写入。");
                return 0;
            }

            Note updated = store.Update(old.Id, normalized);
            Console.WriteLine("UPDATED " + ShortId(updated.Id) + " " + LocalText(updated.UpdatedAtUtc));
            Console.WriteLine(updated.Text);
            return 0;
        }

        private static int CmdArchive(NoteStore store, List<string> tail, bool archive)
        {
            bool confirm = false;
            string idPrefix = null;
            for (int i = 0; i < tail.Count; i++)
            {
                if (tail[i] == "--confirm") { confirm = true; continue; }
                if (idPrefix == null) idPrefix = tail[i];
                else throw new UsageException("archive/restore 只接受一个 id 前缀");
            }
            if (idPrefix == null) throw new UsageException("需要 id 前缀");

            Note n = ResolveId(store, idPrefix);
            string verb = archive ? "archive" : "restore";
            if (!confirm)
            {
                Console.WriteLine("PREVIEW " + verb + " " + ShortId(n.Id) + " — 未写入。");
                Console.WriteLine("OLD status: " + StatusText(n));
                Console.WriteLine("NEW status: " + (archive ? "archived" : "active"));
                Console.WriteLine("再次运行并加 --confirm 才会写入。");
                return 0;
            }

            store.SetArchived(n.Id, archive);
            Note after = store.Get(n.Id);
            Console.WriteLine((archive ? "ARCHIVED " : "RESTORED ") + ShortId(n.Id) + " | " + StatusText(after));
            return 0;
        }

        private static string ReadStdin()
        {
            using (StreamReader reader = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8, true))
                return reader.ReadToEnd();
        }

        private static Note ResolveId(NoteStore store, string prefix)
        {
            string p = (prefix ?? "").Trim().ToLowerInvariant();
            if (p.StartsWith("#", StringComparison.Ordinal)) p = p.Substring(1);
            if (p.Length < 4) throw new UsageException("id 至少给 4 位前缀");

            List<Note> hits = new List<Note>();
            IList<Note> active = store.Query(null, NoteView.All);
            for (int i = 0; i < active.Count; i++)
                if (active[i].Id.StartsWith(p, StringComparison.OrdinalIgnoreCase)) hits.Add(active[i]);
            IList<Note> archived = store.Query(null, NoteView.Archived);
            for (int i = 0; i < archived.Count; i++)
                if (archived[i].Id.StartsWith(p, StringComparison.OrdinalIgnoreCase)) hits.Add(archived[i]);

            if (hits.Count == 0) throw new UsageException("找不到 id 以 " + p + " 开头的记录");
            if (hits.Count > 1)
            {
                StringBuilder sb = new StringBuilder("id 前缀不唯一，请多给几位：");
                for (int i = 0; i < hits.Count && i < 8; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(ShortId(hits[i].Id));
                }
                throw new UsageException(sb.ToString());
            }
            return hits[0];
        }

        private static string ShortId(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            return id.Length <= 8 ? id : id.Substring(0, 8);
        }

        private static string LocalText(DateTime utc)
        {
            return utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        }

        private static string StatusText(Note n)
        {
            List<string> bits = new List<string>();
            bits.Add(n.IsArchived ? "archived" : "active");
            if (n.IsPinned) bits.Add("pinned");
            if (n.RemindAtUtc.HasValue)
                bits.Add("remind=" + LocalText(n.RemindAtUtc.Value) + (n.ReminderNotified ? " (notified)" : ""));
            return string.Join(", ", bits.ToArray());
        }

        private static string Snippet(string text, int max)
        {
            StringBuilder sb = new StringBuilder();
            bool lastSpace = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                bool white = char.IsWhiteSpace(c);
                if (white)
                {
                    if (!lastSpace) sb.Append(' ');
                    lastSpace = true;
                }
                else
                {
                    sb.Append(c);
                    lastSpace = false;
                }
                if (sb.Length > max) break;
            }
            string s = sb.ToString().Trim();
            if (s.Length <= max) return s;
            return s.Substring(0, max) + "…";
        }
    }
}
