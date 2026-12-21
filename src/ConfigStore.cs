using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace GridLauncher
{
    public static class ConfigStore
    {
        internal static readonly string DataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GridLauncher");
        static string FilePath => Path.Combine(DataDirectory, "config.json");

        static readonly JsonSerializerOptions Opts = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };

        public static Config Load()
        {
            var path = File.Exists(FilePath) ? FilePath : Path.Combine(AppContext.BaseDirectory, "config.json");
            try
            {
                if (File.Exists(path))
                {
                    var cfg = JsonSerializer.Deserialize<Config>(File.ReadAllText(path, Encoding.UTF8), Opts);
                    if (cfg != null)
                    {
                        Normalize(cfg);
                        if (path != FilePath) Save(cfg);
                        return cfg;
                    }
                }
            }
            catch
            {
                try { File.Copy(path, path + ".bak", true); } catch { }
            }
            return Normalize(new Config());
        }

        static Config Normalize(Config c)
        {
            if (c.Lang != "en") c.Lang = "ar";
            if (c.Settings == null) c.Settings = new Settings();
            if (c.Settings.AfterFinish != "minimize" && c.Settings.AfterFinish != "close") c.Settings.AfterFinish = "none";
            if (c.Profiles == null) c.Profiles = new System.Collections.ObjectModel.ObservableCollection<Profile>();
            for (int i = c.Profiles.Count - 1; i >= 0; i--)
            {
                if (c.Profiles[i] == null || string.IsNullOrWhiteSpace(c.Profiles[i].Name)) { c.Profiles.RemoveAt(i); continue; }
                if (c.Profiles[i].Apps == null)
                    c.Profiles[i].Apps = new System.Collections.ObjectModel.ObservableCollection<AppItem>();
                var apps = c.Profiles[i].Apps;
                for (int j = apps.Count - 1; j >= 0; --j)
                    if (apps[j] == null) apps.RemoveAt(j);
            }
            if (c.Version < 1)
            {
                foreach (var p in c.Profiles.Where(p => p.Apps.Count == 0 &&
                    (p.Name == "iRacing" || p.Name == "Assetto Corsa")).ToList())
                    c.Profiles.Remove(p);
                c.Version = 1;
            }
            if (c.Profiles.Count == 0)
            {
                c.Profiles.Add(new Profile { Name = "Default" });
            }
            if (!c.Profiles.Any(p => p.Name == c.ActiveProfile)) c.ActiveProfile = c.Profiles[0].Name;
            Theme.Normalize(c);
            return c;
        }

        public static void Save(Config c)
        {
            try
            {
                Directory.CreateDirectory(DataDirectory);
                var tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(c, Opts), new UTF8Encoding(false));
                File.Move(tmp, FilePath, true);
            }
            catch { }
        }
    }
}
