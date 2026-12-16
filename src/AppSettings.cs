using System;
using System.IO;
using System.Text.RegularExpressions;

namespace CamMgr
{
    public class AppSettings
    {
        public string Camera { get; set; }
        public bool TopMost { get; set; }
        public bool MinimizeToTray { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public bool Expanded { get; set; }

        public static string AppDataFolder
        {
            get
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CamMgr");
                if (!Directory.Exists(folder))
                {
                    try { Directory.CreateDirectory(folder); } catch { }
                }
                return folder;
            }
        }

        public static string SettingsFilePath
        {
            get { return Path.Combine(AppDataFolder, "settings.json"); }
        }

        public static string LogFilePath
        {
            get { return Path.Combine(AppDataFolder, "last_reset.log"); }
        }

        public AppSettings()
        {
            Camera = "";
            TopMost = false;
            MinimizeToTray = false;
            Width = 440;
            Height = 360;
            Expanded = false;
        }

        public static AppSettings Load()
        {
            var settings = new AppSettings();

            // Check if legacy settings.txt exists in app folder and migrate it
            string legacyPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.txt");
            if (File.Exists(legacyPath) && !File.Exists(SettingsFilePath))
            {
                try
                {
                    MigrateLegacy(legacyPath, settings);
                    settings.Save();
                    try { File.Delete(legacyPath); } catch { }
                    string legacyLog = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "last_reset.log");
                    if (File.Exists(legacyLog)) { try { File.Delete(legacyLog); } catch { } }
                    return settings;
                }
                catch { }
            }

            if (!File.Exists(SettingsFilePath))
            {
                return settings;
            }

            try
            {
                string json = File.ReadAllText(SettingsFilePath);
                settings.Camera = ExtractJsonString(json, "camera");
                settings.TopMost = ExtractJsonBool(json, "topMost", false);
                settings.MinimizeToTray = ExtractJsonBool(json, "minimizeToTray", false);
                settings.Width = ExtractJsonInt(json, "width", 440);
                settings.Height = ExtractJsonInt(json, "height", 360);
                settings.Expanded = ExtractJsonBool(json, "expanded", false);
            }
            catch { }

            return settings;
        }

        public void Save()
        {
            try
            {
                string json = string.Format(
                    "{{\n  \"camera\": \"{0}\",\n  \"topMost\": {1},\n  \"minimizeToTray\": {2},\n  \"width\": {3},\n  \"height\": {4},\n  \"expanded\": {5}\n}}\n",
                    EscapeJson(Camera ?? ""),
                    TopMost.ToString().ToLowerInvariant(),
                    MinimizeToTray.ToString().ToLowerInvariant(),
                    Width,
                    Height,
                    Expanded.ToString().ToLowerInvariant()
                );
                File.WriteAllText(SettingsFilePath, json);

                // Clean up any legacy settings.txt if still in app directory
                string legacyPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.txt");
                if (File.Exists(legacyPath)) { try { File.Delete(legacyPath); } catch { } }
                string legacyLog = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "last_reset.log");
                if (File.Exists(legacyLog)) { try { File.Delete(legacyLog); } catch { } }
            }
            catch { }
        }

        private static void MigrateLegacy(string path, AppSettings settings)
        {
            string[] lines = File.ReadAllLines(path);
            foreach (string line in lines)
            {
                if (line.StartsWith("Camera="))
                {
                    settings.Camera = line.Substring(7).Trim();
                }
                else if (line.StartsWith("TopMost="))
                {
                    bool b;
                    if (bool.TryParse(line.Substring(8).Trim(), out b)) settings.TopMost = b;
                }
                else if (line.StartsWith("MinimizeToTray="))
                {
                    bool b;
                    if (bool.TryParse(line.Substring(15).Trim(), out b)) settings.MinimizeToTray = b;
                }
                else if (line.StartsWith("Width="))
                {
                    int w;
                    if (int.TryParse(line.Substring(6).Trim(), out w) && w >= 380) settings.Width = w;
                }
                else if (line.StartsWith("Height="))
                {
                    int h;
                    if (int.TryParse(line.Substring(7).Trim(), out h) && h >= 280) settings.Height = h;
                }
                else if (line.StartsWith("Expanded="))
                {
                    bool b;
                    if (bool.TryParse(line.Substring(9).Trim(), out b)) settings.Expanded = b;
                }
            }
        }

        private static string ExtractJsonString(string json, string key)
        {
            string pattern = "\"" + key + "\":\\s*\"([^\"]*)\"";
            Match match = Regex.Match(json, pattern);
            return match.Success ? match.Groups[1].Value : "";
        }

        private static bool ExtractJsonBool(string json, string key, bool defaultVal)
        {
            string pattern = "\"" + key + "\":\\s*(true|false)";
            Match match = Regex.Match(json, pattern, RegexOptions.IgnoreCase);
            return match.Success ? bool.Parse(match.Groups[1].Value) : defaultVal;
        }

        private static int ExtractJsonInt(string json, string key, int defaultVal)
        {
            string pattern = "\"" + key + "\":\\s*(\\d+)";
            Match match = Regex.Match(json, pattern);
            return match.Success ? int.Parse(match.Groups[1].Value) : defaultVal;
        }

        private static string EscapeJson(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
