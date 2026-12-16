using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace ShouJi.Core
{
    /// <summary>应用级设置（与记录数据分开保存）。</summary>
    public class AppSettings
    {
        public const string DefaultHotkeyPreset = "Ctrl+Alt+N";

        public string HotkeyPreset { get; set; }
        public bool TrayHintShown { get; set; }
        public string LastExportDirectory { get; set; }

        public AppSettings()
        {
            HotkeyPreset = DefaultHotkeyPreset;
        }

        public static AppSettings Load(string path, out string warning)
        {
            warning = null;
            AppSettings settings = new AppSettings();
            if (!File.Exists(path))
                return settings;

            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                serializer.MaxJsonLength = int.MaxValue;
                Dictionary<string, object> root = serializer.DeserializeObject(
                    File.ReadAllText(path, new UTF8Encoding(false))) as Dictionary<string, object>;
                if (root == null)
                    throw new FormatException("设置文件的根节点不是对象。");

                object value;
                if (root.TryGetValue("hotkeyPreset", out value) && value != null)
                {
                    string hotkey = value as string;
                    if (!string.IsNullOrWhiteSpace(hotkey))
                        settings.HotkeyPreset = hotkey.Trim();
                }
                if (root.TryGetValue("trayHintShown", out value) && value is bool)
                    settings.TrayHintShown = (bool)value;
                if (root.TryGetValue("lastExportDirectory", out value) && value is string)
                    settings.LastExportDirectory = (string)value;
            }
            catch (Exception ex)
            {
                settings = new AppSettings();
                warning = "设置文件无法读取，已使用默认设置。原因：" + ex.Message;
            }
            return settings;
        }

        public void Save(string path)
        {
            Dictionary<string, object> root = new Dictionary<string, object>();
            root["hotkeyPreset"] = HotkeyPreset;
            root["trayHintShown"] = TrayHintShown;
            root["lastExportDirectory"] = LastExportDirectory;
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;
            string json = serializer.Serialize(root);
            string directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(path, json, new UTF8Encoding(false));
        }
    }
}
