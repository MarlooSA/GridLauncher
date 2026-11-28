using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GridLauncher
{
    // ───────────── العمليات: تشغيل / فحص / إغلاق ─────────────
    public static class ProcessUtil
    {
        static readonly Regex UrlRe = new Regex(@"^[a-zA-Z][a-zA-Z0-9+.\-]*://", RegexOptions.Compiled);

        public static bool IsUrl(string s) { return !string.IsNullOrEmpty(s) && UrlRe.IsMatch(s); }

        /// <summary>اسم العملية بدون الامتداد (AssettoCorsa.exe → AssettoCorsa).</summary>
        public static string NameKey(string proc)
        {
            if (string.IsNullOrWhiteSpace(proc)) return "";
            string name = Path.GetFileName(proc.Trim());
            return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name.Substring(0, name.Length - 4) : name;
        }

        public static HashSet<string> RunningNames()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in Process.GetProcesses())
            {
                try { set.Add(p.ProcessName); } catch { } finally { p.Dispose(); }
            }
            return set;
        }

        public static bool IsRunning(string proc)
        {
            var key = NameKey(proc);
            return key.Length > 0 && RunningNames().Contains(key);
        }

        public static (bool Started, Task<bool> WindowReady) Launch(AppItem a, CancellationToken cancel = default)
        {
            try
            {
                bool url = IsUrl(a.Path);
                var psi = new ProcessStartInfo { FileName = a.Path, UseShellExecute = true };
                if (!url)
                {
                    var dir = Path.GetDirectoryName(a.Path);
                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir)) psi.WorkingDirectory = dir;
                    if (a.Admin) psi.Verb = "runas";
                }
                if (a.Minimized) psi.WindowStyle = ProcessWindowStyle.Minimized;
                string expected = a.Minimized ? NameKey(a.Proc) : "";
                string target = a.Path;
                if (a.Minimized && !url && target.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                    target = ResolveShortcut(target);
                string ext = url ? "" : Path.GetExtension(target).ToLowerInvariant();
                bool direct = ext == ".exe" || ext == ".bat" || ext == ".cmd";
                if (a.Minimized && expected.Length == 0 && ext == ".exe") expected = Path.GetFileNameWithoutExtension(target);
                var tracking = a.Minimized ? new LaunchProcesses(expected) : null;
                var process = Process.Start(psi);
                if (a.Minimized && ((direct && process != null) || expected.Length > 0))
                    return (true, MinimizeWhenReadyAsync(process, direct, tracking, cancel));
                tracking?.Dispose();
                process?.Dispose();
                return (true, Task.FromResult(!a.Minimized));
            }
            catch (Exception)
            {
                return (false, Task.FromResult(false));      // منها إلغاء المستخدم لنافذة UAC
            }
        }

        static async Task<bool> MinimizeWhenReadyAsync(Process launched, bool direct, LaunchProcesses tracking, CancellationToken cancel)
        {
            using (launched)
            using (tracking)
            {
                var confirmed = new Dictionary<IntPtr, uint>();
                var timer = Stopwatch.StartNew();
                bool seenProcess = false;
                bool allMinimized = false;
                int root = direct && launched != null ? launched.Id : 0;
                while (timer.Elapsed < TimeSpan.FromSeconds(30))
                {
                    if (cancel.IsCancellationRequested) return false;
                    var ids = tracking.Current(root);
                    if (ids.Count > 0) seenProcess = true;
                    else if (seenProcess && confirmed.Count > 0) return allMinimized;

                    var windows = Native.AppWindows(ids);
                    if (windows.Count > 0) allMinimized = true;
                    foreach (var window in windows)
                    {
                        Native.GetWindowThreadProcessId(window, out uint owner);
                        if (!ids.Contains((int)owner)) continue;
                        if (Native.IsIconic(window))
                        {
                            confirmed[window] = Native.LastInputTick();
                            continue;
                        }
                        if (confirmed.TryGetValue(window, out uint input) &&
                            Native.GetForegroundWindow() == window && Native.LastInputTick() != input)
                            return true; // The user brought this minimized window back.
                        allMinimized = false;
                        Native.ShowWindowAsync(window, Native.SW_SHOWMINNOACTIVE);
                    }
                    await Task.Delay(250).ConfigureAwait(false);
                }
                return confirmed.Count > 0 && allMinimized;
            }
        }

        public static void CloseByNames(IEnumerable<string> names)
        {
            var list = new List<string>(names);
            foreach (var n in list)       // إغلاق لطيف أولًا
            {
                foreach (var p in Process.GetProcessesByName(n))
                {
                    try { p.CloseMainWindow(); } catch { } finally { p.Dispose(); }
                }
            }
            System.Threading.Thread.Sleep(2500);
            foreach (var n in list)       // ثم إجباري لما تبقّى
            {
                foreach (var p in Process.GetProcessesByName(n))
                {
                    try { if (!p.HasExited) p.Kill(true); } catch { } finally { p.Dispose(); }
                }
            }
        }

        static string ResolveShortcut(string path)
        {
            try
            {
                var t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return "";
                dynamic shell = Activator.CreateInstance(t);
                dynamic lnk = shell.CreateShortcut(path);
                return (string)lnk.TargetPath ?? "";
            }
            catch { return ""; }
        }

        public static string DeriveProc(string path)
        {
            var low = path.ToLowerInvariant();
            if (low.EndsWith(".exe")) return Path.GetFileName(path);
            if (low.EndsWith(".lnk"))
            {
                var target = ResolveShortcut(path);
                if (target.ToLowerInvariant().EndsWith(".exe")) return Path.GetFileName(target);
            }
            return "";
        }

        public static string DefaultName(string path)
        {
            if (IsUrl(path)) return path.StartsWith("steam://", StringComparison.OrdinalIgnoreCase) ? "Steam" : path;
            var n = Path.GetFileNameWithoutExtension(path);
            return string.IsNullOrEmpty(n) ? path : n;
        }
    }

    // ───────────── أيقونات البرامج ─────────────
    public static class IconHelper
    {
        static readonly string[] Palette = { "#E0382E", "#2D7FF9", "#18A999", "#8B5CF6", "#F59E0B", "#EC4899", "#10B981" };

        public static ImageSource Load(string path, string name)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && !ProcessUtil.IsUrl(path) && File.Exists(path))
                {
                    using (var ic = System.Drawing.Icon.ExtractAssociatedIcon(path))
                    {
                        if (ic != null)
                        {
                            var src = Imaging.CreateBitmapSourceFromHIcon(ic.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                            src.Freeze();
                            return src;
                        }
                    }
                }
            }
            catch { }
            return LetterIcon(name);
        }

        static ImageSource LetterIcon(string name)
        {
            int sum = 0;
            foreach (var ch in (name ?? "?")) sum += ch;
            var color = (Color)ColorConverter.ConvertFromString(Palette[sum % Palette.Length]);
            var letter = string.IsNullOrWhiteSpace(name) ? "?" : name.Trim().Substring(0, 1).ToUpperInvariant();

            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRoundedRectangle(new SolidColorBrush(color), null, new Rect(0, 0, 64, 64), 15, 15);
                var ft = new FormattedText(letter, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                    32, Brushes.White, 1.0);
                dc.DrawText(ft, new Point((64 - ft.Width) / 2, (64 - ft.Height) / 2));
            }
            var bmp = new RenderTargetBitmap(64, 64, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(dv);
            bmp.Freeze();
            return bmp;
        }
    }

    // ───────────── الاختصارات ─────────────
    public static class HotkeyUtil
    {
        public const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_WIN = 8, MOD_NOREPEAT = 0x4000;

        public static string Build(ModifierKeys mods, Key key)
        {
            var parts = new List<string>();
            if ((mods & ModifierKeys.Control) != 0) parts.Add("Ctrl");
            if ((mods & ModifierKeys.Alt) != 0) parts.Add("Alt");
            if ((mods & ModifierKeys.Shift) != 0) parts.Add("Shift");
            if ((mods & ModifierKeys.Windows) != 0) parts.Add("Win");
            parts.Add(key.ToString());
            return string.Join("+", parts);
        }

        public static bool TryParse(string s, out uint mods, out uint vk)
        {
            mods = 0; vk = 0;
            if (string.IsNullOrWhiteSpace(s)) return false;
            foreach (var raw in s.Split('+'))
            {
                var part = raw.Trim();
                switch (part.ToLowerInvariant())
                {
                    case "ctrl": mods |= MOD_CONTROL; break;
                    case "alt": mods |= MOD_ALT; break;
                    case "shift": mods |= MOD_SHIFT; break;
                    case "win": mods |= MOD_WIN; break;
                    default:
                        Key k;
                        if (!Enum.TryParse<Key>(part, true, out k) || k == Key.None) return false;
                        vk = (uint)KeyInterop.VirtualKeyFromKey(k);
                        break;
                }
            }
            return vk != 0;
        }

        /// <summary>نص للعرض: D1 → 1</summary>
        public static string Format(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            var parts = s.Split('+');
            for (int i = 0; i < parts.Length; i++)
            {
                var p = parts[i].Trim();
                if (p.Length == 2 && p[0] == 'D' && char.IsDigit(p[1])) p = p.Substring(1);
                else if (p.StartsWith("NumPad", StringComparison.Ordinal)) p = "Num" + p.Substring(6);
                parts[i] = p;
            }
            return string.Join(" + ", parts);
        }
    }

    public sealed class HotkeyManager : IDisposable
    {
        readonly IntPtr _hwnd;
        readonly HwndSource _src;
        public event Action<int> Pressed;

        public HotkeyManager(Window w)
        {
            _hwnd = new WindowInteropHelper(w).EnsureHandle();
            _src = HwndSource.FromHwnd(_hwnd);
            _src.AddHook(Hook);
        }

        IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Native.WM_HOTKEY)
            {
                var h = Pressed;
                if (h != null) h(wParam.ToInt32());
                handled = true;
            }
            return IntPtr.Zero;
        }

        /// <summary>يرجع false إذا الاختصار مستخدم في برنامج آخر.</summary>
        public bool Register(int id, string hotkey)
        {
            Native.UnregisterHotKey(_hwnd, id);
            uint mods, vk;
            if (!HotkeyUtil.TryParse(hotkey, out mods, out vk)) return true;
            return Native.RegisterHotKey(_hwnd, id, mods | HotkeyUtil.MOD_NOREPEAT, vk);
        }

        public void UnregisterAll()
        {
            Native.UnregisterHotKey(_hwnd, 1);
            Native.UnregisterHotKey(_hwnd, 2);
        }

        public void Dispose()
        {
            UnregisterAll();
            _src.RemoveHook(Hook);
        }
    }

    // ───────────── التشغيل مع ويندوز ─────────────
    public static class Autostart
    {
        const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName = "GridLauncher";

        public static bool Set(bool on)
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(KeyPath, true))
                {
                    if (k == null) return false;
                    if (on) k.SetValue(ValueName, "\"" + Environment.ProcessPath + "\" --startup");
                    else k.DeleteValue(ValueName, false);
                }
                return true;
            }
            catch { return false; }
        }
    }
}
