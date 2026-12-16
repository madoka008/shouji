using System;
using System.IO;
using System.Text;

namespace ShouJi.App
{
    internal static class AppLog
    {
        private static readonly object Gate = new object();
        private static string _path;

        public static void Init(string dataDirectory)
        {
            _path = Path.Combine(dataDirectory, "app.log");
        }

        public static void Info(string message)
        {
            Write("INFO", message, null);
        }

        public static void Error(string message, Exception error)
        {
            Write("ERROR", message, error);
        }

        private static void Write(string level, string message, Exception error)
        {
            if (string.IsNullOrEmpty(_path))
                return;
            try
            {
                lock (Gate)
                {
                    FileInfo info = new FileInfo(_path);
                    if (info.Exists && info.Length > 1024 * 1024)
                    {
                        try { File.Delete(_path); } catch { }
                    }
                    StringBuilder line = new StringBuilder();
                    line.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                    line.Append(" [");
                    line.Append(level);
                    line.Append("] ");
                    line.Append(message);
                    if (error != null)
                    {
                        line.Append(" | ");
                        line.Append(error.GetType().FullName);
                        line.Append(": ");
                        line.Append(error.Message);
                        line.Append(" | ");
                        line.Append(error.StackTrace);
                    }
                    line.Append(Environment.NewLine);
                    File.AppendAllText(_path, line.ToString(), new UTF8Encoding(false));
                }
            }
            catch
            {
                // 日志失败不能影响应用。
            }
        }
    }
}
