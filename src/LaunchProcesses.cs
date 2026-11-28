using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace GridLauncher
{
    // Keep handles to discovered processes so Windows cannot recycle their IDs
    // while a bootstrapper exits and its child continues to start.
    internal sealed class LaunchProcesses : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Entry
        {
            public uint Size, Usage;
            public int Id;
            public UIntPtr Heap;
            public uint Module, Threads;
            public int Parent, Priority;
            public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name;
        }

        [DllImport("kernel32.dll")]
        static extern SafeFileHandle CreateToolhelp32Snapshot(uint flags, uint id);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern bool Process32FirstW(SafeFileHandle snapshot, ref Entry entry);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern bool Process32NextW(SafeFileHandle snapshot, ref Entry entry);
        [DllImport("kernel32.dll")]
        static extern SafeFileHandle OpenProcess(uint access, bool inherit, int id);

        static List<Entry> Snapshot()
        {
            const uint processSnapshot = 2;
            using var snapshot = CreateToolhelp32Snapshot(processSnapshot, 0);
            var rows = new List<Entry>();
            var row = new Entry { Size = (uint)Marshal.SizeOf<Entry>() };
            if (!snapshot.IsInvalid && Process32FirstW(snapshot, ref row))
            {
                do { rows.Add(row); } while (Process32NextW(snapshot, ref row));
            }
            return rows;
        }

        readonly HashSet<int> existing = new HashSet<int>();
        readonly Dictionary<int, SafeFileHandle> handles = new Dictionary<int, SafeFileHandle>();
        readonly string expected;
        readonly bool haveBaseline;

        public LaunchProcesses(string processName)
        {
            expected = processName.Length == 0 ? null : processName + ".exe";
            foreach (var row in Snapshot()) existing.Add(row.Id);
            haveBaseline = existing.Count > 0;
        }

        public HashSet<int> Current(int root)
        {
            var rows = Snapshot();
            var parents = new HashSet<int>(handles.Keys);
            if (root > 0 && !existing.Contains(root)) parents.Add(root);
            var current = new HashSet<int>();
            bool added;
            do
            {
                added = false;
                foreach (var row in rows)
                {
                    if (existing.Contains(row.Id) || current.Contains(row.Id)) continue;
                    if (!parents.Contains(row.Id) && !(haveBaseline &&
                        (parents.Contains(row.Parent) || string.Equals(row.Name, expected, StringComparison.OrdinalIgnoreCase)))) continue;
                    current.Add(row.Id);
                    if (parents.Contains(row.Id)) continue;
                    const uint queryLimitedInformation = 0x1000;
                    var handle = OpenProcess(queryLimitedInformation, false, row.Id);
                    if (handle.IsInvalid) { handle.Dispose(); continue; }
                    handles.Add(row.Id, handle);
                    parents.Add(row.Id);
                    added = true;
                }
            } while (added);
            if (root > 0 && rows.Count == 0) current.Add(root);
            return current;
        }

        public void Dispose()
        {
            foreach (var handle in handles.Values) handle.Dispose();
        }
    }
}
