using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ShouJi.App
{
    internal sealed class LaunchOptions
    {
        public bool Capture { get; private set; }
        public bool Background { get; private set; }
        public string DataDirectory { get; private set; }

        private LaunchOptions()
        {
        }

        public static LaunchOptions Parse(string[] args)
        {
            LaunchOptions options = new LaunchOptions();
            string dataDirectory = Environment.GetEnvironmentVariable("SHOUJI_DATA_DIR");
            bool capture = false;
            bool background = false;

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string arg = args[i] ?? string.Empty;
                    if (string.Equals(arg, "--capture", StringComparison.OrdinalIgnoreCase))
                    {
                        capture = true;
                    }
                    else if (string.Equals(arg, "--background", StringComparison.OrdinalIgnoreCase))
                    {
                        background = true;
                    }
                    else if (string.Equals(arg, "--data-dir", StringComparison.OrdinalIgnoreCase))
                    {
                        if (i + 1 >= args.Length)
                            throw new ArgumentException("--data-dir 后面需要一个目录路径。");
                        dataDirectory = args[++i];
                    }
                    else if (arg.StartsWith("--data-dir=", StringComparison.OrdinalIgnoreCase))
                    {
                        dataDirectory = arg.Substring("--data-dir=".Length);
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(dataDirectory))
            {
                dataDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ShouJi");
            }
            else
            {
                dataDirectory = Environment.ExpandEnvironmentVariables(dataDirectory.Trim());
            }

            options.Capture = capture;
            options.Background = background;
            options.DataDirectory = Path.GetFullPath(dataDirectory);
            return options;
        }
    }

    /// <summary>同一数据目录只允许一个实例；用数据目录的哈希隔离不同测试实例。</summary>
    internal sealed class InstanceIdentity
    {
        public string MutexName { get; private set; }
        public string ShowMainEventName { get; private set; }
        public string ShowCaptureEventName { get; private set; }

        public static InstanceIdentity Create(string dataDirectory)
        {
            string normalized = Path.GetFullPath(dataDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .ToLowerInvariant();
            string hex;
            using (SHA1 sha = SHA1.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(normalized));
                hex = BitConverter.ToString(hash).Replace("-", string.Empty).Substring(0, 16);
            }

            InstanceIdentity identity = new InstanceIdentity();
            identity.MutexName = "Local\\ShouJiNote_" + hex + "_Mutex";
            identity.ShowMainEventName = "Local\\ShouJiNote_" + hex + "_ShowMain";
            identity.ShowCaptureEventName = "Local\\ShouJiNote_" + hex + "_ShowCapture";
            return identity;
        }
    }
}
