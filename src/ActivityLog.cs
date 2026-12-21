using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Windows.Threading;

namespace GridLauncher
{
    internal sealed class ActivityLog
    {
        const int MaxEntries = 100;
        const int MaxDetailLength = 200;
        readonly string directory;
        readonly string path;
        readonly Queue<Entry> entries = new Queue<Entry>();

        bool loaded;
        DispatcherTimer pendingSave;

        sealed record Entry(DateTimeOffset Time, string Key, string[] Details);

        internal ActivityLog(string directory)
        {
            this.directory = directory;
            path = Path.Combine(directory, "activity.json");
        }

        void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                if (File.Exists(path) && new FileInfo(path).Length <= 1024 * 1024)
                {
                    var saved = JsonSerializer.Deserialize<Entry[]>(File.ReadAllText(path)) ?? Array.Empty<Entry>();
                    foreach (var entry in saved.TakeLast(MaxEntries))
                        if (entry?.Key != null && entry.Details != null) entries.Enqueue(entry);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        }

        internal void Record(string key, params object[] details)
        {
            EnsureLoaded();
            string[] cleanDetails = details.Select(detail =>
            {
                string value = Convert.ToString(detail, CultureInfo.InvariantCulture) ?? "";
                value = value.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
                return value.Length <= MaxDetailLength ? value : value[..MaxDetailLength];
            }).ToArray();
            entries.Enqueue(new Entry(DateTimeOffset.Now, key, cleanDetails));
            while (entries.Count > MaxEntries) entries.Dequeue();

            if (pendingSave == null)
            {
                pendingSave = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
                pendingSave.Tick += (_, _) => Flush();
            }
            pendingSave.Start();
        }

        internal void Flush()
        {
            if (pendingSave?.IsEnabled != true) return;
            pendingSave.Stop();

            try
            {
                Directory.CreateDirectory(directory);
                string pending = path + ".tmp";
                File.WriteAllText(pending, JsonSerializer.Serialize(entries));
                File.Move(pending, path, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The viewer can still show this session if the disk is unavailable.
            }
        }

        internal string Render()
        {
            EnsureLoaded();
            if (entries.Count == 0) return "";
            var text = new StringBuilder();
            foreach (var entry in entries.Reverse())
                text.Append(entry.Time.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture))
                    .Append("  |  ").AppendLine(Loc.T(entry.Key, entry.Details));
            return text.ToString();
        }
    }
}
