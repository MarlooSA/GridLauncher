using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace GridLauncher
{
    internal static class ProcessClosing
    {
        const uint QueryLimitedInformation = 0x1000;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern bool QueryFullProcessImageName(SafeFileHandle process, int flags, StringBuilder name, ref int size);

        internal sealed record RunningApp(string Title, string Target);

        internal static IEnumerable<string> TargetLines(string text) =>
            (text ?? "").Split('\n').Select(line => line.Trim().Trim('"').Trim()).Where(line => line.Length > 0);

        static string ExecutablePath(SafeFileHandle handle)
        {
            if (handle.IsInvalid) return "";
            var path = new StringBuilder(32768);
            int length = path.Capacity;
            return QueryFullProcessImageName(handle, 0, path, ref length) ? path.ToString() : "";
        }

        internal static RunningApp[] RunningApps()
        {
            using var self = Process.GetCurrentProcess();
            var entries = new Dictionary<string, RunningApp>(StringComparer.OrdinalIgnoreCase);
            foreach (var process in Process.GetProcesses())
            {
                using (process)
                {
                    try
                    {
                        if (process.Id == self.Id || process.SessionId != self.SessionId ||
                            process.MainWindowHandle == IntPtr.Zero) continue;
                        using var handle = LaunchProcesses.OpenProcess(QueryLimitedInformation, false, process.Id);
                        string target = ExecutablePath(handle);
                        if (target.Length == 0) target = process.ProcessName + ".exe";
                        string title = process.MainWindowTitle.Trim();
                        entries.TryAdd(target, new RunningApp(title.Length > 0 ? title : process.ProcessName, target));
                    }
                    catch (Exception ex) when (ProcessUnavailable(ex)) { }
                }
            }
            return entries.Values.OrderBy(app => app.Title, StringComparer.CurrentCultureIgnoreCase).ToArray();
        }

        static string RootName(AppItem app) => ProcessUtil.NameKey(
            string.IsNullOrWhiteSpace(app.Proc) ? ProcessUtil.DeriveProc(app.Path) : app.Proc);

        internal static async Task<(bool Configured, int Matched, int Remaining)> CloseAsync(IReadOnlyList<AppItem> apps)
        {
            using var self = Process.GetCurrentProcess();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var rootsWithChildren = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var app in apps)
            {
                string root = RootName(app);
                if (root.Length > 0)
                {
                    names.Add(root);
                    if (app.CloseChildren) rootsWithChildren.Add(root);
                }
                foreach (string target in TargetLines(app.RelatedProcesses))
                {
                    if (Path.IsPathFullyQualified(target)) paths.Add(target);
                    else if (ProcessUtil.NameKey(target) is { Length: > 0 } name) names.Add(name);
                }
            }
            if (names.Count == 0 && paths.Count == 0) return (false, 0, 0);

            var pathNames = new HashSet<string>(paths.Select(ProcessUtil.NameKey), StringComparer.OrdinalIgnoreCase);
            var parents = rootsWithChildren.Count > 0 ? LaunchProcesses.ParentIds() : new Dictionary<int, int>();
            var processes = Process.GetProcesses();
            var byId = new Dictionary<int, Process>();
            var targets = new Dictionary<Process, SafeFileHandle>();
            var childRoots = new Queue<Process>();

            try
            {
                foreach (var process in processes)
                {
                    try
                    {
                        if (process.Id == self.Id || process.SessionId != self.SessionId) continue;
                        byId[process.Id] = process;
                        string name = process.ProcessName;
                        if (!names.Contains(name) && !pathNames.Contains(name)) continue;

                        var handle = LaunchProcesses.OpenProcess(QueryLimitedInformation, false, process.Id);
                        if (names.Contains(name) || paths.Contains(ExecutablePath(handle)))
                        {
                            targets.Add(process, handle);
                            if (rootsWithChildren.Contains(name) && !handle.IsInvalid) childRoots.Enqueue(process);
                        }
                        else handle.Dispose();
                    }
                    catch (Exception ex) when (ProcessUnavailable(ex)) { }
                }

                // Take the tree snapshot before closing a launcher. Its children can outlive its window.
                var byParent = parents.ToLookup(entry => entry.Value, entry => entry.Key);
                var visited = new HashSet<int>();
                while (childRoots.TryDequeue(out var parent))
                {
                    if (!visited.Add(parent.Id)) continue;
                    foreach (int childId in byParent[parent.Id])
                    {
                        if (!byId.TryGetValue(childId, out var child)) continue;
                        try
                        {
                            // A stale parent ID can point to a different process after Windows reuses it.
                            if (child.StartTime < parent.StartTime) continue;
                            // Windows releases its console host when the application exits.
                            if (child.ProcessName.Equals("conhost", StringComparison.OrdinalIgnoreCase)) continue;
                            if (!targets.ContainsKey(child))
                                targets.Add(child, LaunchProcesses.OpenProcess(QueryLimitedInformation, false, childId));
                            if (!targets[child].IsInvalid) childRoots.Enqueue(child);
                        }
                        catch (Exception ex) when (ProcessUnavailable(ex)) { }
                    }
                }

                foreach (var (process, handle) in targets)
                {
                    if (handle.IsInvalid) continue;
                    try { process.CloseMainWindow(); }
                    catch (Exception ex) when (ProcessUnavailable(ex)) { }
                }

                await WaitForExit(targets.Keys, 2500).ConfigureAwait(false);
                foreach (var (process, handle) in targets)
                {
                    if (handle.IsInvalid || !StillRunning(process)) continue;
                    try { process.Kill(); }
                    catch (Exception ex) when (ProcessUnavailable(ex)) { }
                }
                await WaitForExit(targets.Keys, 1000).ConfigureAwait(false);
                return (true, targets.Count, targets.Keys.Count(StillRunning));
            }
            finally
            {
                foreach (var handle in targets.Values) handle.Dispose();
                foreach (var process in processes) process.Dispose();
            }
        }

        static async Task WaitForExit(IEnumerable<Process> processes, int milliseconds)
        {
            var elapsed = Stopwatch.StartNew();
            while (elapsed.ElapsedMilliseconds < milliseconds && processes.Any(StillRunning))
                await Task.Delay(100).ConfigureAwait(false);
        }

        static bool StillRunning(Process process)
        {
            try { return !process.HasExited; }
            catch (Win32Exception) { return true; }
            catch (InvalidOperationException) { return false; }
        }

        static bool ProcessUnavailable(Exception ex) => ex is Win32Exception or InvalidOperationException;
    }
}
