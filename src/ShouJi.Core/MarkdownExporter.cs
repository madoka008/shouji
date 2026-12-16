using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ShouJi.Core
{
    public static class MarkdownExporter
    {
        private const string TimeFormat = "yyyy-MM-dd HH:mm";

        /// <summary>按创建时间从旧到新导出，方便按顺序回看或交给下一次对话。</summary>
        public static string Build(IList<Note> notes, DateTime generatedAtLocal, string scopeLabel)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# 随手记导出");
            sb.AppendLine();
            sb.AppendLine("- 导出时间：" + generatedAtLocal.ToString(TimeFormat, CultureInfo.InvariantCulture));
            sb.AppendLine("- 条目数：" + (notes == null ? 0 : notes.Count).ToString(CultureInfo.InvariantCulture));
            if (!string.IsNullOrWhiteSpace(scopeLabel))
                sb.AppendLine("- 范围：" + scopeLabel.Trim());
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine();

            if (notes == null || notes.Count == 0)
            {
                sb.AppendLine("（没有可导出的记录）");
                sb.AppendLine();
                return sb.ToString();
            }

            List<Note> sorted = new List<Note>(notes);
            sorted.Sort(delegate(Note a, Note b)
            {
                int cmp = a.CreatedAtUtc.CompareTo(b.CreatedAtUtc);
                if (cmp != 0)
                    return cmp;
                return string.CompareOrdinal(a.Id, b.Id);
            });

            for (int i = 0; i < sorted.Count; i++)
            {
                Note note = sorted[i];
                DateTime created = note.CreatedAtUtc.ToLocalTime();
                sb.AppendLine("## " + created.ToString(TimeFormat, CultureInfo.InvariantCulture));
                sb.AppendLine();

                List<string> meta = new List<string>();
                if (note.IsPinned)
                    meta.Add("已贴到桌面");
                if (note.IsArchived)
                    meta.Add("已归档");
                if (note.RemindAtUtc.HasValue)
                    meta.Add("提醒：" + note.RemindAtUtc.Value.ToLocalTime().ToString(TimeFormat, CultureInfo.InvariantCulture));
                if (Math.Abs((note.UpdatedAtUtc - note.CreatedAtUtc).TotalSeconds) > 60)
                    meta.Add("更新于 " + note.UpdatedAtUtc.ToLocalTime().ToString(TimeFormat, CultureInfo.InvariantCulture));
                if (meta.Count > 0)
                {
                    sb.AppendLine("> " + string.Join(" · ", meta.ToArray()));
                    sb.AppendLine();
                }

                sb.AppendLine(note.Text.TrimEnd());
                sb.AppendLine();
                sb.AppendLine("---");
                sb.AppendLine();
            }

            return sb.ToString();
        }

        public static void SaveToFile(string filePath, IList<Note> notes, DateTime generatedAtLocal, string scopeLabel)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("导出路径不能为空。", "filePath");
            string directory = Path.GetDirectoryName(Path.GetFullPath(filePath));
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(filePath, Build(notes, generatedAtLocal, scopeLabel), new UTF8Encoding(false));
        }
    }
}
