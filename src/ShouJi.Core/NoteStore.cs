using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace ShouJi.Core
{
    /// <summary>
    /// 随手记的本地存储。所有修改先落盘，成功后才在内存中生效。
    /// 数据文件为 UTF-8 JSON；每次保存把上一版留在 .bak 文件里。
    /// </summary>
    public class NoteStore
    {
        public const int CurrentSchemaVersion = 1;

        private readonly object _gate = new object();
        private List<Note> _notes = new List<Note>();
        private bool _hasFileState;
        private bool _fileExistsAtLastSync;
        private long _fileLengthAtLastSync;
        private DateTime _fileLastWriteUtcAtLastSync;

        public string FilePath { get; private set; }
        public string BackupPath { get; private set; }
        public bool LoadedFromBackup { get; private set; }
        public string LoadNotice { get; private set; }

        public event EventHandler Changed;

        public NoteStore(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("数据文件路径不能为空。", "filePath");

            FilePath = Path.GetFullPath(filePath);
            BackupPath = FilePath + ".bak";

            string directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            LoadInitial();
            CaptureFileState();
        }

        private void CaptureFileState()
        {
            FileInfo info = new FileInfo(FilePath);
            if (info.Exists)
            {
                _fileExistsAtLastSync = true;
                _fileLengthAtLastSync = info.Length;
                _fileLastWriteUtcAtLastSync = info.LastWriteTimeUtc;
            }
            else
            {
                _fileExistsAtLastSync = false;
                _fileLengthAtLastSync = 0;
                _fileLastWriteUtcAtLastSync = DateTime.MinValue;
            }
            _hasFileState = true;
        }

        /// <summary>
        /// 调用方必须持有 _gate。主文件被其他进程（例如 shouji-cli）改动过时返回 true。
        /// 主文件不存在不算外部改动：保留内存里的记录，不主动写盘。
        /// </summary>
        private bool HasExternalChangeLocked()
        {
            if (!File.Exists(FilePath))
                return false;
            if (!_hasFileState || !_fileExistsAtLastSync)
                return true;
            FileInfo info = new FileInfo(FilePath);
            return info.Length != _fileLengthAtLastSync
                   || info.LastWriteTimeUtc != _fileLastWriteUtcAtLastSync;
        }

        /// <summary>
        /// 调用方必须持有 _gate。读取失败会抛出异常并保持内存中的旧记录不变。
        /// </summary>
        private bool TryReloadIfChangedLocked()
        {
            if (!HasExternalChangeLocked())
                return false;
            List<Note> reloaded = ReadNotesFile(FilePath);
            _notes = reloaded;
            CaptureFileState();
            return true;
        }

        /// <summary>
        /// 主数据文件被其他进程改动后重新载入；返回是否发生了重载。
        /// 每次修改前也会隐式做同样的检查，避免界面用旧内存覆盖外部写入。
        /// </summary>
        public bool ReloadIfChanged()
        {
            bool reloaded;
            lock (_gate)
            {
                reloaded = TryReloadIfChangedLocked();
            }
            if (reloaded)
                RaiseChanged();
            return reloaded;
        }

        private void RaiseChanged()
        {
            EventHandler handler = Changed;
            if (handler != null)
                handler(this, EventArgs.Empty);
        }

        private static JavaScriptSerializer NewSerializer()
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;
            return serializer;
        }

        private void LoadInitial()
        {
            Exception primaryError = null;

            // 另一个进程（例如随手记 App 或 shouji-cli）可能正好在执行
            // File.Replace：主文件会短暂被占用/消失。这种瞬时 IO 失败
            // 不能当成“数据损坏”去隔离主文件并拿旧备份覆盖它，所以先重试。
            for (int attempt = 0; attempt < 4; attempt++)
            {
                if (File.Exists(FilePath))
                {
                    try
                    {
                        _notes = ReadNotesFile(FilePath);
                        return;
                    }
                    catch (IOException ex)
                    {
                        primaryError = ex;
                    }
                    catch (UnauthorizedAccessException ex)
                    {
                        primaryError = ex;
                    }
                    catch (Exception ex)
                    {
                        primaryError = ex;
                        break; // 内容/格式错误：才考虑从备份恢复
                    }
                }
                else
                {
                    // 主文件不在：没有备份就是全新数据目录；有备份就稍等再确认，
                    // 避免把替换的瞬间误判成“主文件丢失”。
                    if (!File.Exists(BackupPath) || attempt == 3)
                        break;
                }

                if (attempt < 3)
                    Thread.Sleep(30);
            }

            if (File.Exists(BackupPath))
            {
                List<Note> recovered;
                try
                {
                    recovered = ReadNotesFile(BackupPath);
                }
                catch (Exception backupError)
                {
                    throw new NoteStoreException(
                        "无法读取随手记的数据文件，自动备份也无法读取。请先保留数据目录中的文件，再排查问题。",
                        backupError);
                }

                _notes = recovered;
                LoadedFromBackup = true;
                string quarantinePath = null;
                if (File.Exists(FilePath))
                {
                    try
                    {
                        quarantinePath = QuarantineCorruptFile(FilePath);
                    }
                    catch (Exception quarantineError)
                    {
                        throw new NoteStoreException(
                            "主数据文件损坏，自动备份可以读取，但无法把损坏文件移到安全位置。已停止写入以保护备份。",
                            quarantineError);
                    }
                }

                // 主文件已不存在或已移走，因此这次保存不会动仍然完好的 .bak。
                SaveLocked();
                if (quarantinePath != null)
                {
                    LoadNotice = "主数据文件损坏，已从自动备份恢复。原文件已保留为："
                                 + quarantinePath + "。原错误：" + primaryError.Message;
                }
                else
                {
                    LoadNotice = "未找到主数据文件，已从自动备份恢复。";
                }
                return;
            }

            if (primaryError != null)
            {
                throw new NoteStoreException(
                    "无法读取随手记的数据文件，而且没有可用的自动备份。请检查数据目录和文件权限。",
                    primaryError);
            }

            // 第一次启动：没有数据文件，使用空列表。
        }

        private static string QuarantineCorruptFile(string path)
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string candidate = path + ".corrupt-" + stamp;
            int n = 1;
            while (File.Exists(candidate))
            {
                n++;
                candidate = path + ".corrupt-" + stamp + "-" + n.ToString(CultureInfo.InvariantCulture);
            }
            File.Move(path, candidate);
            return candidate;
        }

        private static List<Note> ReadNotesFile(string path)
        {
            string json = File.ReadAllText(path, new UTF8Encoding(false));
            JavaScriptSerializer serializer = NewSerializer();
            object parsed = serializer.DeserializeObject(json);
            Dictionary<string, object> root = parsed as Dictionary<string, object>;
            if (root == null)
                throw new FormatException("数据文件的根节点不是对象。");

            object versionValue;
            if (!root.TryGetValue("version", out versionValue) || versionValue == null)
                throw new FormatException("数据文件缺少 version。");
            int version;
            try
            {
                version = Convert.ToInt32(versionValue, CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                throw new FormatException("数据文件的 version 无效。", ex);
            }

            if (version > CurrentSchemaVersion)
                throw new NoteStoreException("数据文件由更新版本的随手记创建，当前程序无法打开。");
            if (version < 1)
                throw new FormatException("数据文件的 version 无效。");

            object notesValue;
            if (!root.TryGetValue("notes", out notesValue) || notesValue == null)
                throw new FormatException("数据文件缺少 notes。");
            IEnumerable rawNotes = notesValue as IEnumerable;
            if (rawNotes == null || notesValue is string || notesValue is IDictionary)
                throw new FormatException("notes 不是列表。");

            List<Note> notes = new List<Note>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (object rawNote in rawNotes)
            {
                Dictionary<string, object> dict = rawNote as Dictionary<string, object>;
                if (dict == null)
                    throw new FormatException("notes 里出现了非对象元素。");

                Note note = ParseNote(dict);
                if (string.IsNullOrWhiteSpace(note.Text))
                    throw new FormatException("记录内容为空。");
                if (string.IsNullOrWhiteSpace(note.Id) || !ids.Add(note.Id))
                    throw new FormatException("记录 ID 缺失或重复。");
                notes.Add(note);
            }
            return notes;
        }

        private static Note ParseNote(Dictionary<string, object> d)
        {
            Note note = new Note();
            note.Id = ReadRequiredString(d, "id");
            note.Text = ReadRequiredString(d, "text").Replace("\r\n", "\n").Replace('\r', '\n');
            note.CreatedAtUtc = ParseUtc(ReadRequiredString(d, "createdAtUtc"), "createdAtUtc");
            string updated = ReadOptionalString(d, "updatedAtUtc");
            note.UpdatedAtUtc = string.IsNullOrEmpty(updated)
                ? note.CreatedAtUtc
                : ParseUtc(updated, "updatedAtUtc");
            note.IsPinned = ReadBool(d, "isPinned", false);
            note.StickyX = ReadNullableInt(d, "stickyX");
            note.StickyY = ReadNullableInt(d, "stickyY");
            note.IsArchived = ReadBool(d, "isArchived", false);
            string reminder = ReadOptionalString(d, "remindAtUtc");
            if (string.IsNullOrEmpty(reminder))
                note.RemindAtUtc = null;
            else
                note.RemindAtUtc = ParseUtc(reminder, "remindAtUtc");
            note.ReminderNotified = ReadBool(d, "reminderNotified", false);
            return note;
        }

        private static string ReadRequiredString(Dictionary<string, object> d, string key)
        {
            string value = ReadOptionalString(d, key);
            if (value == null)
                throw new FormatException("缺少字段 " + key + "。");
            return value;
        }

        private static string ReadOptionalString(Dictionary<string, object> d, string key)
        {
            object value;
            if (!d.TryGetValue(key, out value) || value == null)
                return null;
            string s = value as string;
            if (s == null)
                throw new FormatException("字段 " + key + " 不是字符串。");
            return s;
        }

        private static bool ReadBool(Dictionary<string, object> d, string key, bool fallback)
        {
            object value;
            if (!d.TryGetValue(key, out value) || value == null)
                return fallback;
            if (value is bool)
                return (bool)value;
            throw new FormatException("字段 " + key + " 不是布尔值。");
        }

        private static int? ReadNullableInt(Dictionary<string, object> d, string key)
        {
            object value;
            if (!d.TryGetValue(key, out value) || value == null)
                return null;
            try
            {
                return Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                throw new FormatException("字段 " + key + " 不是整数。", ex);
            }
        }

        private static DateTime ParseUtc(string value, string fieldName)
        {
            DateTime parsed;
            if (!DateTime.TryParse(value, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out parsed))
                throw new FormatException("字段 " + fieldName + " 不是有效时间。");
            if (parsed.Kind == DateTimeKind.Unspecified)
                return DateTime.SpecifyKind(parsed, DateTimeKind.Utc);
            return DateTime.SpecifyKind(parsed.ToUniversalTime(), DateTimeKind.Utc);
        }

        private static string FormatUtc(DateTime value)
        {
            return value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
        }

        private static Dictionary<string, object> SerializeNote(Note note)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["id"] = note.Id;
            d["text"] = note.Text;
            d["createdAtUtc"] = FormatUtc(note.CreatedAtUtc);
            d["updatedAtUtc"] = FormatUtc(note.UpdatedAtUtc);
            d["isPinned"] = note.IsPinned;
            d["stickyX"] = note.StickyX.HasValue ? (object)note.StickyX.Value : null;
            d["stickyY"] = note.StickyY.HasValue ? (object)note.StickyY.Value : null;
            d["isArchived"] = note.IsArchived;
            d["remindAtUtc"] = note.RemindAtUtc.HasValue ? (object)FormatUtc(note.RemindAtUtc.Value) : null;
            d["reminderNotified"] = note.ReminderNotified;
            return d;
        }

        private static List<Note> CloneNotes(List<Note> source)
        {
            List<Note> result = new List<Note>(source.Count);
            for (int i = 0; i < source.Count; i++)
                result.Add(source[i].Clone());
            return result;
        }

        private void SaveLocked()
        {
            Dictionary<string, object> root = new Dictionary<string, object>();
            root["version"] = CurrentSchemaVersion;
            root["savedAtUtc"] = FormatUtc(DateTime.UtcNow);
            object[] serializedNotes = new object[_notes.Count];
            for (int i = 0; i < _notes.Count; i++)
                serializedNotes[i] = SerializeNote(_notes[i]);
            root["notes"] = serializedNotes;

            string json = NewSerializer().Serialize(root);
            string tempPath = FilePath + ".tmp";
            UTF8Encoding utf8 = new UTF8Encoding(false);
            try
            {
                using (FileStream stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    using (StreamWriter writer = new StreamWriter(stream, utf8, 8192, true))
                    {
                        writer.Write(json);
                        writer.Flush();
                    }
                    stream.Flush(true);
                }

                if (File.Exists(FilePath))
                {
                    if (File.Exists(BackupPath))
                        File.Delete(BackupPath);
                    File.Replace(tempPath, FilePath, BackupPath);
                }
                else
                {
                    File.Move(tempPath, FilePath);
                }
                CaptureFileState();
            }
            catch
            {
                try
                {
                    if (File.Exists(tempPath))
                        File.Delete(tempPath);
                }
                catch
                {
                    // 保留原始异常；临时文件清理失败不影响数据。
                }
                throw;
            }
        }

        private void Mutate(Action<List<Note>> mutation)
        {
            bool reloaded = false;
            try
            {
                lock (_gate)
                {
                    // 外部进程可能刚改过文件；先同步，保证下面的修改不会覆盖它。
                    reloaded = TryReloadIfChangedLocked();
                    List<Note> snapshot = CloneNotes(_notes);
                    try
                    {
                        mutation(_notes);
                        SaveLocked();
                    }
                    catch
                    {
                        _notes = snapshot;
                        throw;
                    }
                }
            }
            catch
            {
                // 修改失败不回滚“刚刚从外部重载”这件事；让界面至少能看到外部的新状态。
                if (reloaded)
                    RaiseChanged();
                throw;
            }
            RaiseChanged();
        }

        private static Note FindOrThrow(List<Note> notes, string id)
        {
            for (int i = 0; i < notes.Count; i++)
            {
                if (string.Equals(notes[i].Id, id, StringComparison.Ordinal))
                    return notes[i];
            }
            throw new KeyNotFoundException("找不到这条记录。");
        }

        public static string NormalizeText(string text)
        {
            if (text == null)
                throw new ArgumentNullException("text");
            string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n').TrimEnd();
            if (string.IsNullOrWhiteSpace(normalized))
                throw new ArgumentException("记录内容不能为空。", "text");
            return normalized;
        }

        private static DateTime ToUtc(DateTime value)
        {
            if (value.Kind == DateTimeKind.Utc)
                return value;
            if (value.Kind == DateTimeKind.Local)
                return value.ToUniversalTime();
            return DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }

        private static bool MatchesView(Note note, NoteView view)
        {
            if (view == NoteView.All)
                return !note.IsArchived;
            if (view == NoteView.Pinned)
                return note.IsPinned && !note.IsArchived;
            return note.IsArchived;
        }

        private static bool MatchesQuery(Note note, string query)
        {
            if (string.IsNullOrEmpty(query))
                return true;
            if (note.Text.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0)
                return true;
            DateTime local = note.CreatedAtUtc.ToLocalTime();
            string dateHaystack = local.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                                 + " " + local.ToString("yyyy年M月d日 HH:mm", CultureInfo.InvariantCulture);
            return dateHaystack.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private static int CompareForDisplay(Note a, Note b)
        {
            int cmp = b.IsPinned.CompareTo(a.IsPinned);
            if (cmp != 0)
                return cmp;
            cmp = b.UpdatedAtUtc.CompareTo(a.UpdatedAtUtc);
            if (cmp != 0)
                return cmp;
            cmp = b.CreatedAtUtc.CompareTo(a.CreatedAtUtc);
            if (cmp != 0)
                return cmp;
            return string.CompareOrdinal(a.Id, b.Id);
        }

        /// <summary>按视图和搜索词返回克隆，按置顶优先、最近更新优先排序。</summary>
        public IList<Note> Query(string query, NoteView view)
        {
            string q = query == null ? null : query.Trim();
            if (q != null && q.Length == 0)
                q = null;
            lock (_gate)
            {
                List<Note> result = new List<Note>();
                for (int i = 0; i < _notes.Count; i++)
                {
                    Note note = _notes[i];
                    if (!MatchesView(note, view))
                        continue;
                    if (!MatchesQuery(note, q))
                        continue;
                    result.Add(note.Clone());
                }
                result.Sort(CompareForDisplay);
                return result;
            }
        }

        public int Count(NoteView view)
        {
            lock (_gate)
            {
                int count = 0;
                for (int i = 0; i < _notes.Count; i++)
                {
                    if (MatchesView(_notes[i], view))
                        count++;
                }
                return count;
            }
        }

        public Note Get(string id)
        {
            lock (_gate)
            {
                for (int i = 0; i < _notes.Count; i++)
                {
                    if (string.Equals(_notes[i].Id, id, StringComparison.Ordinal))
                        return _notes[i].Clone();
                }
                return null;
            }
        }

        public Note Add(string text, DateTime? nowUtc = null)
        {
            string normalized = NormalizeText(text);
            DateTime now = nowUtc.HasValue ? ToUtc(nowUtc.Value) : DateTime.UtcNow;
            Note note = new Note();
            note.Id = Guid.NewGuid().ToString("N");
            note.Text = normalized;
            note.CreatedAtUtc = now;
            note.UpdatedAtUtc = now;
            Mutate(delegate(List<Note> notes) { notes.Add(note); });
            return note.Clone();
        }

        public Note Update(string id, string text, DateTime? nowUtc = null)
        {
            string normalized = NormalizeText(text);
            DateTime now = nowUtc.HasValue ? ToUtc(nowUtc.Value) : DateTime.UtcNow;
            Mutate(delegate(List<Note> notes)
            {
                Note note = FindOrThrow(notes, id);
                note.Text = normalized;
                note.UpdatedAtUtc = now;
            });
            return Get(id);
        }

        public void Delete(string id)
        {
            Mutate(delegate(List<Note> notes)
            {
                Note note = FindOrThrow(notes, id);
                notes.Remove(note);
            });
        }

        public void SetPinned(string id, bool pinned)
        {
            Mutate(delegate(List<Note> notes)
            {
                Note note = FindOrThrow(notes, id);
                note.IsPinned = pinned;
            });
        }

        public void SetStickyPosition(string id, int x, int y)
        {
            Mutate(delegate(List<Note> notes)
            {
                Note note = FindOrThrow(notes, id);
                note.StickyX = x;
                note.StickyY = y;
            });
        }

        /// <summary>归档会自动取消桌面便签；恢复后仍保持未贴桌面的状态。</summary>
        public void SetArchived(string id, bool archived)
        {
            Mutate(delegate(List<Note> notes)
            {
                Note note = FindOrThrow(notes, id);
                note.IsArchived = archived;
                if (archived)
                    note.IsPinned = false;
            });
        }

        public void SetReminder(string id, DateTime? remindAtUtc)
        {
            DateTime? value = null;
            if (remindAtUtc.HasValue)
                value = ToUtc(remindAtUtc.Value);
            Mutate(delegate(List<Note> notes)
            {
                Note note = FindOrThrow(notes, id);
                note.RemindAtUtc = value;
                note.ReminderNotified = false;
            });
        }

        public void MarkReminderNotified(string id)
        {
            Mutate(delegate(List<Note> notes)
            {
                Note note = FindOrThrow(notes, id);
                if (note.RemindAtUtc.HasValue)
                    note.ReminderNotified = true;
            });
        }

        /// <summary>返回已经到点、尚未提醒、未归档的记录。</summary>
        public IList<Note> GetDueReminders(DateTime nowUtc)
        {
            DateTime now = ToUtc(nowUtc);
            lock (_gate)
            {
                List<Note> result = new List<Note>();
                for (int i = 0; i < _notes.Count; i++)
                {
                    Note note = _notes[i];
                    if (note.IsArchived || note.ReminderNotified || !note.RemindAtUtc.HasValue)
                        continue;
                    if (note.RemindAtUtc.Value <= now)
                        result.Add(note.Clone());
                }
                result.Sort(delegate(Note a, Note b)
                {
                    int cmp = a.RemindAtUtc.Value.CompareTo(b.RemindAtUtc.Value);
                    if (cmp != 0)
                        return cmp;
                    return string.CompareOrdinal(a.Id, b.Id);
                });
                return result;
            }
        }
    }
}
