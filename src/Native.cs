using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GridLauncher
{
    public static class Native
    {
        public const int WM_HOTKEY = 0x0312;

        public const int SW_SHOWMINNOACTIVE = 7;

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hwnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindowAsync(IntPtr hwnd, int command);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

        delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr state);
        [DllImport("user32.dll")]
        static extern bool EnumWindows(EnumWindowsProc callback, IntPtr state);
        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        static extern int SetWindowLong(IntPtr hwnd, int index, int value);

        internal static void MakeOverlay(IntPtr hwnd)
        {
            const int extendedStyle = -20, transparent = 0x20, noActivate = 0x08000000;
            SetWindowLong(hwnd, extendedStyle, GetWindowLong(hwnd, extendedStyle) | transparent | noActivate);
        }

        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(IntPtr hwnd, uint command);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetWindowTextLength(IntPtr hwnd);
        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [StructLayout(LayoutKind.Sequential)]
        struct LastInputInfo { public uint Size, Tick; }
        [DllImport("user32.dll")]
        static extern bool GetLastInputInfo(ref LastInputInfo info);
        public static uint LastInputTick()
        {
            var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
            return GetLastInputInfo(ref info) ? info.Tick : 0;
        }

        public static List<IntPtr> AppWindows(HashSet<int> processIds)
        {
            // Some launchers own their main form through a hidden tray window.
            const int styleIndex = -16, extendedStyleIndex = -20, minimizeBox = 0x20000;
            const int toolWindow = 0x80, noActivate = 0x08000000, getOwner = 4;
            var found = new List<IntPtr>();
            EnumWindows((hwnd, _) =>
            {
                GetWindowThreadProcessId(hwnd, out uint owner);
                if (!processIds.Contains((int)owner) || !IsWindowVisible(hwnd)) return true;
                int extended = GetWindowLong(hwnd, extendedStyleIndex);
                bool standalone = GetWindow(hwnd, getOwner) == IntPtr.Zero &&
                    ((extended & toolWindow) == 0 || GetWindowTextLength(hwnd) > 0);
                if ((extended & noActivate) == 0 &&
                    (standalone || (GetWindowLong(hwnd, styleIndex) & minimizeBox) != 0))
                    found.Add(hwnd);
                return true;
            }, IntPtr.Zero);
            return found;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        /// <summary>شريط عنوان داكن/فاتح (ويندوز 10 النسخة 1809 وما فوق).</summary>
        public static void SetDarkTitleBar(IntPtr hwnd, bool dark)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int v = dark ? 1 : 0;
                DwmSetWindowAttribute(hwnd, 20, ref v, sizeof(int));
                DwmSetWindowAttribute(hwnd, 19, ref v, sizeof(int));
            }
            catch { }
        }
    }
}
