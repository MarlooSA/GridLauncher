using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace GridLauncher
{
    // Snapshot the fields used by the check before leaving the dispatcher. Never
    // run a program, visit a URL, or change a live AppItem on the worker thread.
    internal sealed class ProfileCheck
    {
        internal readonly AppItem App;
        readonly string originalPath, originalProc, candidate;
        string replacementProc;
        internal bool Skipped { get; private set; }
        internal string Error { get; private set; }
        internal bool Ready => Error == null && !Skipped;
        internal bool Unchanged => App.Path == originalPath && App.Proc == originalProc;
        public string Name => App.Name;
        public string Reason => Error == null ? "" : Loc.T(Error);
        public string Draft { get; set; }
        internal bool Edited => Draft != candidate;

        internal ProfileCheck(AppItem app, string draft = null)
        {
            App = app;
            originalPath = app.Path;
            originalProc = app.Proc;
            Draft = candidate = draft?.Trim().Trim('"') ?? originalPath;
        }

        internal static async Task<List<ProfileCheck>> ScanAsync(IEnumerable<ProfileCheck> items, bool manual)
        {
            var rows = items.ToList();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            var token = timeout.Token;
            await Task.Run(() =>
            {
                HashSet<string> running = null;
                foreach (var row in rows)
                {
                    token.ThrowIfCancellationRequested();
                    row.Error = CheckPath(row.candidate);
                    if (row.candidate != row.originalPath)
                    {
                        // Keep a custom process name (e.g. the simulator behind a launcher).
                        if (row.Error == null && (string.IsNullOrWhiteSpace(row.originalProc) ||
                            string.Equals(row.originalProc, ProcessUtil.DeriveProc(row.originalPath), StringComparison.OrdinalIgnoreCase)))
                            row.replacementProc = ProcessUtil.DeriveProc(row.candidate);
                    }
                    else if (!manual && row.Error != null && !string.IsNullOrWhiteSpace(row.originalProc))
                    {
                        running ??= ProcessUtil.RunningNames();
                        row.Skipped = running.Contains(ProcessUtil.NameKey(row.originalProc));
                    }
                }
            }, token).WaitAsync(token);
            return rows;
        }

        internal void ApplyRepair()
        {
            if (!Ready || candidate == originalPath || !Unchanged) return;
            App.Path = candidate;
            if (replacementProc != null && replacementProc != App.Proc)
            {
                App.Proc = replacementProc;
                App.IsRunning = false;
            }
        }

        static string CheckPath(string path)
        {
            if (ProcessUtil.IsUrl(path)) return CheckLink(path);
            if (!File.Exists(path)) return "check_missing";
            try
            {
                switch (Path.GetExtension(path).ToLowerInvariant())
                {
                    case ".lnk":
                        var target = ProcessUtil.ResolveShortcut(path);
                        if (Path.IsPathFullyQualified(target))
                            return File.Exists(target) || Directory.Exists(target) ? null : "check_shortcut";
                        // Store apps and other shell items need not expose a file target.
                        using (var file = File.OpenRead(path))
                            return file.Length >= 76 && file.ReadByte() == 0x4C ? null : "check_shortcut";
                    case ".url":
                        if (new FileInfo(path).Length > 65536) return "check_link";
                        foreach (var line in File.ReadLines(path))
                        {
                            if (line.TrimStart().StartsWith("URL=", StringComparison.OrdinalIgnoreCase))
                                return CheckLink(line[(line.IndexOf('=') + 1)..].Trim());
                        }
                        return "check_link";
                    default:
                        return null;
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return "check_missing";
            }
        }

        static string CheckLink(string link)
        {
            if (!Uri.TryCreate(link, UriKind.Absolute, out var uri) || link.EndsWith("://", StringComparison.Ordinal))
                return "check_link";
            if (uri.IsFile && !File.Exists(uri.LocalPath) && !Directory.Exists(uri.LocalPath)) return "check_shortcut";
            return null;
        }
    }
}
