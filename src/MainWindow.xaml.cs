using System;
using System.Collections.Generic;
using System.IO;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace GridLauncher
{
    public partial class MainWindow : Window
    {
        const string AppName = "Grid Launcher";
        const string DiscordUser = "v.nn";

        readonly Config cfg;
        Profile active;
        NotifyCollectionChangedEventHandler appsChanged;
        HotkeyManager hotkeys;

        System.Windows.Forms.NotifyIcon tray;
        System.Windows.Forms.ToolStripMenuItem miShow, miRun, miClose, miQuit;

        readonly DispatcherTimer statusTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2500) };
        readonly DispatcherTimer saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        readonly DispatcherTimer progressHideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(3500) };

        CancellationTokenSource runCts;
        bool running, quitting, trayHinted, loadingUi;

        public bool StartMinimized => cfg.Settings.StartMinimized;

        public MainWindow()
        {
            cfg = ConfigStore.Load();
            Loc.SetLang(cfg.Lang);
            Theme.ApplyFonts(cfg.Lang);
            Theme.Apply(cfg.Theme);

            InitializeComponent();
            FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            SourceInitialized += (s, e) => ApplyTitleBar();

            Observable.Persisted += RequestSave;
            saveTimer.Tick += (s, e) => { saveTimer.Stop(); ConfigStore.Save(cfg); };
            statusTimer.Tick += StatusTick;
            statusTimer.Start();
            progressHideTimer.Tick += (s, e) =>
            {
                progressHideTimer.Stop();
                if (!running) ProgressCard.Visibility = Visibility.Collapsed;
            };

            Deactivated += (s, e) => EndHotkeyCapture();
            ProfileCombo.ItemsSource = cfg.Profiles;
            ProfileCombo.SelectedItem = cfg.Profiles.FirstOrDefault(p => p.Name == cfg.ActiveProfile) ?? cfg.Profiles[0];

            LoadSettingsUi();
            BuildTray();

            hotkeys = new HotkeyManager(this);
            hotkeys.Pressed += OnHotkey;
            ApplyHotkeys(false);

            UpdateThemeIcon();
            UpdateRunButton();
            UpdateTrayLabels();
        }

        // ───────────────────────── عام ─────────────────────────
        void RequestSave()
        {
            saveTimer.Stop();
            saveTimer.Start();
        }

        void ApplyTitleBar()
        {
            Native.SetDarkTitleBar(new WindowInteropHelper(this).Handle, Theme.IsDark);
        }

        public void Toast(string msg)
        {
            ToastText.Text = msg;
            var a = new DoubleAnimationUsingKeyFrames();
            a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(140))));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1700))));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2000))));
            ToastBox.BeginAnimation(OpacityProperty, a);
        }

        // ───────────────────────── الثيم واللغة ─────────────────────────
        void UpdateThemeIcon()
        {
            ThemeIcon.Data = (Geometry)FindResource(Theme.IsDark ? "IcoSun" : "IcoMoon");
            ThemeBtn.ToolTip = Loc.T(Theme.IsDark ? "theme_light" : "theme_dark");
            AddProfileBtn.ToolTip = Loc.T("new_profile");
            DelProfileBtn.ToolTip = Loc.T("del_profile");
        }

        void Theme_Click(object sender, RoutedEventArgs e)
        {
            cfg.Theme = Theme.IsDark ? "light" : "dark";
            Theme.Apply(cfg.Theme);
            UpdateThemeIcon();
            ApplyTitleBar();
            RequestSave();
        }

        void Lang_Click(object sender, RoutedEventArgs e)
        {
            cfg.Lang = Loc.Lang == "ar" ? "en" : "ar";
            Loc.SetLang(cfg.Lang);
            Theme.ApplyFonts(cfg.Lang);
            FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            foreach (var p in cfg.Profiles)
                foreach (var a in p.Apps) a.NotifyLang();
            RefreshEmpty();
            UpdateRunButton();
            UpdateThemeIcon();
            UpdateTrayLabels();
            RefreshAfterCombo();
            RequestSave();
        }

        void Nav_Click(object sender, RoutedEventArgs e)
        {
            bool apps = NavApps.IsChecked == true;
            AppsPage.Visibility = apps ? Visibility.Visible : Visibility.Collapsed;
            SettingsPage.Visibility = apps ? Visibility.Collapsed : Visibility.Visible;
        }

        void ServerInvite_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://discord.gg/3sim") { UseShellExecute = true });
            }
            catch (System.ComponentModel.Win32Exception ex) { Toast(ex.Message); }
        }

        void Discord_Click(object sender, RoutedEventArgs e)
        {
            try { Clipboard.SetDataObject(DiscordUser, true); } catch { }
            Toast(Loc.T("copied"));
        }

        // ───────────────────────── البروفايلات ─────────────────────────
        void Profile_Changed(object sender, SelectionChangedEventArgs e)
        {
            var p = ProfileCombo.SelectedItem as Profile;
            if (p != null && p != active) SwitchProfile(p);
        }

        void SwitchProfile(Profile p)
        {
            if (active != null && appsChanged != null) active.Apps.CollectionChanged -= appsChanged;
            active = p;
            cfg.ActiveProfile = p.Name;
            appsChanged = (s, e) => { RefreshEmpty(); RequestSave(); };
            p.Apps.CollectionChanged += appsChanged;
            AppsList.ItemsSource = p.Apps;
            ProfileTitle.Text = p.Name;
            RefreshEmpty();
            RequestSave();
            StatusTick(null, EventArgs.Empty);
        }

        void RefreshEmpty()
        {
            int n = active == null ? 0 : active.Apps.Count;
            EmptyState.Visibility = n == 0 ? Visibility.Visible : Visibility.Collapsed;
            AppsList.Visibility = n == 0 ? Visibility.Collapsed : Visibility.Visible;
            CountText.Text = n == 0 ? "" : Loc.T("n_apps", n);
        }

        void AddProfile_Click(object sender, RoutedEventArgs e)
        {
            var name = PromptDialog.AskText(this, Loc.T("new_profile"), Loc.T("profile_name"));
            if (string.IsNullOrWhiteSpace(name)) return;
            if (cfg.Profiles.Any(p => p.Name == name)) { Toast(Loc.T("profile_exists")); return; }
            var prof = new Profile { Name = name };
            cfg.Profiles.Add(prof);
            ProfileCombo.SelectedItem = prof;
            NavApps.IsChecked = true;
            Nav_Click(null, null);
            RequestSave();
        }

        void DelProfile_Click(object sender, RoutedEventArgs e)
        {
            if (cfg.Profiles.Count <= 1) { Toast(Loc.T("last_profile")); return; }
            var old = active;
            if (!PromptDialog.Confirm(this, Loc.T("confirm_del_profile", old.Name), Loc.T("delete"))) return;
            cfg.Profiles.Remove(old);
            ProfileCombo.SelectedItem = cfg.Profiles[0];
            RequestSave();
        }

        // ───────────────────────── إضافة / تعديل / حذف تطبيق ─────────────────────────
        void AddApp_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new AppDialog(null, this);
            if (dlg.ShowDialog() == true && dlg.Result != null) active.Apps.Add(dlg.Result);
        }

        void EditApp_Click(object sender, RoutedEventArgs e)
        {
            var app = ((FrameworkElement)sender).DataContext as AppItem;
            if (app == null) return;
            var dlg = new AppDialog(app, this);
            if (dlg.ShowDialog() == true && dlg.Result != null)
            {
                var r = dlg.Result;
                app.Name = r.Name;
                app.Path = r.Path;
                app.Wait = r.Wait;
                app.Admin = r.Admin;
                app.Minimized = r.Minimized;
                app.Proc = r.Proc;
            }
        }

        void DeleteApp_Click(object sender, RoutedEventArgs e)
        {
            var app = ((FrameworkElement)sender).DataContext as AppItem;
            if (app == null) return;
            if (PromptDialog.Confirm(this, Loc.T("confirm_del_app", app.Name), Loc.T("delete")))
                active.Apps.Remove(app);
        }

        void Digits_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        // ───────────────────────── السحب والإفلات لإعادة الترتيب ─────────────────────────
        static readonly HashSet<string> DropExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".exe", ".lnk", ".url", ".bat", ".cmd" };

        void Files_DragOver(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop, false)) return;
            var paths = e.Data.GetData(DataFormats.FileDrop, false) as string[];
            e.Effects = paths != null && paths.Any(p => DropExtensions.Contains(Path.GetExtension(p)))
                ? e.AllowedEffects & DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        void Files_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop, false)) return;
            e.Handled = true;
            e.Effects = DragDropEffects.None;
            if ((e.AllowedEffects & DragDropEffects.Copy) == 0) return;
            var paths = e.Data.GetData(DataFormats.FileDrop, false) as string[];
            if (paths == null || active == null) return;

            var existing = new HashSet<string>(active.Apps.Select(a => a.Path), StringComparer.OrdinalIgnoreCase);
            int added = 0;
            foreach (var path in paths)
            {
                if (!DropExtensions.Contains(Path.GetExtension(path)) || !File.Exists(path) || !existing.Add(path))
                    continue;
                active.Apps.Add(new AppItem
                {
                    Path = path,
                    Name = ProcessUtil.DefaultName(path),
                    Proc = ProcessUtil.DeriveProc(path)
                });
                added++;
            }
            if (added > 0) e.Effects = DragDropEffects.Copy;
            Toast(Loc.T("drop_result", added, paths.Length - added));
        }

        void Grip_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            var fe = sender as FrameworkElement;
            if (e.LeftButton == MouseButtonState.Pressed && fe != null && fe.DataContext is AppItem)
            {
                DragDrop.DoDragDrop(fe, new DataObject(typeof(AppItem), fe.DataContext), DragDropEffects.Move);
            }
        }

        void Row_DragEnter(object sender, DragEventArgs e)
        {
            var item = sender as ListBoxItem;
            if (item != null && item.DataContext is AppItem && e.Data.GetDataPresent(typeof(AppItem)))
                ((AppItem)item.DataContext).DropHint = true;
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
        }

        void Row_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(typeof(AppItem)) ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        }

        void Row_DragLeave(object sender, DragEventArgs e)
        {
            var item = sender as ListBoxItem;
            if (item != null && item.DataContext is AppItem) ((AppItem)item.DataContext).DropHint = false;
        }

        void Row_Drop(object sender, DragEventArgs e)
        {
            var item = sender as ListBoxItem;
            var target = item == null ? null : item.DataContext as AppItem;
            if (target != null) target.DropHint = false;
            var dragged = e.Data.GetData(typeof(AppItem)) as AppItem;
            if (dragged != null && target != null && active != null)
            {
                int from = active.Apps.IndexOf(dragged);
                int to = active.Apps.IndexOf(target);
                if (from >= 0 && to >= 0 && from != to) active.Apps.Move(from, to);
            }
            e.Handled = true;
        }

        // ───────────────────────── حالة البرامج (النقطة الخضراء) ─────────────────────────
        async void StatusTick(object sender, EventArgs e)
        {
            try
            {
                if (active == null || !IsVisible || WindowState == WindowState.Minimized) return;
                var names = await Task.Run(() => ProcessUtil.RunningNames());
                foreach (var a in active.Apps.ToList())
                {
                    var key = ProcessUtil.NameKey(a.Proc);
                    a.IsRunning = key.Length > 0 && names.Contains(key);
                }
            }
            catch { }
        }

        // ───────────────────────── تشغيل الكل ─────────────────────────
        void UpdateRunButton()
        {
            RunText.Text = Loc.T(running ? "stop" : "run_all");
            RunIcon.Data = (Geometry)FindResource(running ? "IcoStop" : "IcoPlay");
        }

        async void Run_Click(object sender, RoutedEventArgs e) { await ToggleRunAsync(); }

        async Task ToggleRunAsync()
        {
            if (running)
            {
                if (runCts != null) runCts.Cancel();
                return;
            }
            var apps = active.Apps.Where(a => a.Enabled).Select(a => a.Clone()).ToList();
            if (apps.Count == 0) { Toast(Loc.T("no_enabled")); return; }

            running = true;
            runCts = new CancellationTokenSource();
            var ct = runCts.Token;
            UpdateRunButton();
            progressHideTimer.Stop();
            ProgressCard.Visibility = Visibility.Visible;
            RunBar.Value = 0;
            ProgressTitle.Text = "";
            ProgressSub.Text = "";
            bool completed = true;
            var windowTasks = new List<Task>();

            try
            {
                for (int i = 0; i < apps.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var a = apps[i];

                    if (!string.IsNullOrWhiteSpace(a.Proc) && await Task.Run(() => ProcessUtil.IsRunning(a.Proc), ct))
                    {
                        ProgressTitle.Text = Loc.T("skipped", a.Name);      // يعمل مسبقًا: نتخطاه بدون انتظار
                        continue;
                    }

                    ProgressTitle.Text = Loc.T("launching", a.Name);
                    ProgressSub.Text = "";
                    RunBar.Value = i * 1000.0 / apps.Count;
                    var result = await Task.Run(() => ProcessUtil.Launch(a, ct));
                    if (!result.Started) Toast(Loc.T("launch_failed", a.Name));
                    if (result.Started && a.Minimized)
                        windowTasks.Add(ReportMinimizeAsync(a.Name, result.WindowReady, ct));

                    if (i < apps.Count - 1 && a.Wait > 0)
                    {
                        var end = DateTime.UtcNow.AddSeconds(a.Wait);
                        while (true)
                        {
                            double left = (end - DateTime.UtcNow).TotalSeconds;
                            if (left <= 0) break;
                            ProgressSub.Text = Loc.T("next_in", (int)Math.Ceiling(left));
                            RunBar.Value = (i + 1 - left / a.Wait) * 1000.0 / apps.Count;
                            await Task.Delay(100, ct);
                        }
                        ProgressSub.Text = "";
                    }
                }
                if (cfg.Settings.AfterFinish == "close")
                    await Task.WhenAll(windowTasks).WaitAsync(ct);
            }
            catch (OperationCanceledException) { completed = false; }
            catch (Exception) { completed = false; }
            finally
            {
                running = false;
                if (runCts != null) { runCts.Dispose(); runCts = null; }
            }

            ProgressSub.Text = "";
            ProgressTitle.Text = Loc.T(completed ? "run_done" : "run_stopped");
            if (completed) RunBar.Value = 1000;
            UpdateRunButton();
            progressHideTimer.Stop();
            progressHideTimer.Start();
            if (completed) AfterRun();
        }

        async Task ReportMinimizeAsync(string name, Task<bool> result, CancellationToken ct)
        {
            if (!await result && !ct.IsCancellationRequested && !quitting)
                Toast(Loc.T("min_unconfirmed", name));
        }

        void AfterRun()
        {
            var mode = cfg.Settings.AfterFinish;
            if (mode == "minimize")
            {
                WindowState = WindowState.Minimized;
            }
            else if (mode == "close")
            {
                var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
                tm.Tick += (s, e) => { tm.Stop(); Quit(); };
                tm.Start();
            }
        }

        // ───────────────────────── إغلاق الكل ─────────────────────────
        async void CloseAll_Click(object sender, RoutedEventArgs e) { await CloseAllAsync(); }

        async Task CloseAllAsync()
        {
            var names = active.Apps.Select(a => ProcessUtil.NameKey(a.Proc))
                                   .Where(n => n.Length > 0)
                                   .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (names.Count == 0) { Toast(Loc.T("no_proc")); return; }
            CloseBtn.IsEnabled = false;
            try { await Task.Run(() => ProcessUtil.CloseByNames(names)); }
            catch { }
            CloseBtn.IsEnabled = true;
            Toast(Loc.T("closed"));
            StatusTick(null, EventArgs.Empty);
        }

        // ───────────────────────── الإعدادات ─────────────────────────
        void LoadSettingsUi()
        {
            loadingUi = true;
            HkRun.Text = HotkeyUtil.Format(cfg.Settings.HotkeyRun);
            HkClose.Text = HotkeyUtil.Format(cfg.Settings.HotkeyClose);
            StartMinSw.IsChecked = cfg.Settings.StartMinimized;
            AutoSw.IsChecked = cfg.Settings.Autostart;
            TraySw.IsChecked = cfg.Settings.TrayOnClose;
            RefreshAfterCombo();
            loadingUi = false;
        }

        void RefreshAfterCombo()
        {
            bool was = loadingUi;
            loadingUi = true;
            int idx = 0;
            for (int i = 0; i < AfterCombo.Items.Count; i++)
            {
                var it = AfterCombo.Items[i] as ComboBoxItem;
                if (it != null && (string)it.Tag == cfg.Settings.AfterFinish) idx = i;
            }
            AfterCombo.SelectedIndex = -1;
            AfterCombo.SelectedIndex = idx;      // يعيد بناء النص المعروض باللغة الحالية
            loadingUi = was;
        }

        void After_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (loadingUi) return;
            var it = AfterCombo.SelectedItem as ComboBoxItem;
            if (it == null) return;
            cfg.Settings.AfterFinish = (string)it.Tag;
            RequestSave();
        }

        void Autostart_Click(object sender, RoutedEventArgs e)
        {
            cfg.Settings.Autostart = AutoSw.IsChecked == true;
            Autostart.Set(cfg.Settings.Autostart);
            RequestSave();
        }

        void StartMin_Click(object sender, RoutedEventArgs e)
        {
            cfg.Settings.StartMinimized = StartMinSw.IsChecked == true;
            RequestSave();
        }

        void Tray_Click(object sender, RoutedEventArgs e)
        {
            cfg.Settings.TrayOnClose = TraySw.IsChecked == true;
            if (tray != null) tray.Visible = cfg.Settings.TrayOnClose;
            RequestSave();
        }

        // — اختصارات الكيبورد —
        void EndHotkeyCapture()
        {
            if (HkRun.IsKeyboardFocusWithin || HkClose.IsKeyboardFocusWithin)
                Keyboard.Focus(LayoutRoot);
        }

        void Window_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!HkRun.IsMouseOver && !HkClose.IsMouseOver) EndHotkeyCapture();
        }

        void Hk_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.ImeProcessed) key = e.ImeProcessedKey;
            var mods = Keyboard.Modifiers;
            if (key == Key.Tab && mods == ModifierKeys.None) return;      // السماح بالتنقل
            e.Handled = true;
            if (key == Key.LeftCtrl || key == Key.RightCtrl || key == Key.LeftAlt || key == Key.RightAlt ||
                key == Key.LeftShift || key == Key.RightShift || key == Key.LWin || key == Key.RWin || key == Key.None)
                return;

            if (key == Key.Escape && mods == ModifierKeys.None)
            {
                EndHotkeyCapture();
                return;
            }

            string value;
            if ((key == Key.Back || key == Key.Delete) && mods == ModifierKeys.None) value = "";
            else value = HotkeyUtil.Build(mods, key);
            SetHotkey(ReferenceEquals(sender, HkRun), value);
            EndHotkeyCapture();
        }

        void SetHotkey(bool run, string value)
        {
            if (run) { cfg.Settings.HotkeyRun = value; HkRun.Text = HotkeyUtil.Format(value); }
            else { cfg.Settings.HotkeyClose = value; HkClose.Text = HotkeyUtil.Format(value); }
            RequestSave();
        }

        void HkRunClear_Click(object sender, RoutedEventArgs e) { SetHotkey(true, ""); ApplyHotkeys(true); }
        void HkCloseClear_Click(object sender, RoutedEventArgs e) { SetHotkey(false, ""); ApplyHotkeys(true); }

        // أثناء تسجيل اختصار جديد نفكّ الاختصارات حتى لا تبلع الضغطة
        void Hk_GotFocus(object sender, KeyboardFocusChangedEventArgs e) { if (hotkeys != null) hotkeys.UnregisterAll(); }
        void Hk_LostFocus(object sender, KeyboardFocusChangedEventArgs e) { ApplyHotkeys(true); }

        void ApplyHotkeys(bool warn)
        {
            if (hotkeys == null) return;
            bool a = hotkeys.Register(1, cfg.Settings.HotkeyRun);
            bool b = hotkeys.Register(2, cfg.Settings.HotkeyClose);
            if (warn && (!a || !b)) Toast(Loc.T("hk_busy"));
        }

        void OnHotkey(int id)
        {
            Dispatcher.BeginInvoke(new Action(async () =>
            {
                if (id == 1) await ToggleRunAsync();
                else if (id == 2) await CloseAllAsync();
            }));
        }

        // ───────────────────────── شريط المهام (System Tray) ─────────────────────────
        void BuildTray()
        {
            tray = new System.Windows.Forms.NotifyIcon { Text = AppName };
            var sri = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/icon.ico"));
            if (sri != null) tray.Icon = new System.Drawing.Icon(sri.Stream);

            miShow = new System.Windows.Forms.ToolStripMenuItem();
            miRun = new System.Windows.Forms.ToolStripMenuItem();
            miClose = new System.Windows.Forms.ToolStripMenuItem();
            miQuit = new System.Windows.Forms.ToolStripMenuItem();
            miShow.Click += (s, e) => ShowFromTray();
            miRun.Click += async (s, e) => await ToggleRunAsync();
            miClose.Click += async (s, e) => await CloseAllAsync();
            miQuit.Click += (s, e) => Quit();

            var menu = new System.Windows.Forms.ContextMenuStrip();
            menu.Items.Add(miShow);
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add(miRun);
            menu.Items.Add(miClose);
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add(miQuit);
            tray.ContextMenuStrip = menu;
            tray.MouseClick += (s, e) =>
            {
                if (e.Button == System.Windows.Forms.MouseButtons.Left) ShowFromTray();
            };
            tray.Visible = cfg.Settings.TrayOnClose && tray.Icon != null;
        }

        void UpdateTrayLabels()
        {
            if (miShow == null) return;
            miShow.Text = Loc.T("tray_show");
            miRun.Text = Loc.T("run_all");
            miClose.Text = Loc.T("close_all");
            miQuit.Text = Loc.T("tray_quit");
        }

        void ShowFromTray()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        // ───────────────────────── الإغلاق ─────────────────────────
        void Quit()
        {
            if (quitting) return;
            quitting = true;
            try { if (runCts != null) runCts.Cancel(); } catch { }
            if (hotkeys != null) hotkeys.Dispose();
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            statusTimer.Stop();
            saveTimer.Stop();
            ConfigStore.Save(cfg);
            Application.Current.Shutdown();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!quitting && cfg.Settings.TrayOnClose && tray != null && tray.Visible)
            {
                e.Cancel = true;
                Hide();
                if (!trayHinted)
                {
                    trayHinted = true;
                    tray.ShowBalloonTip(2500, AppName, Loc.T("tray_msg"), System.Windows.Forms.ToolTipIcon.Info);
                }
                return;
            }
            base.OnClosing(e);
            if (!quitting) Quit();
        }
    }
}
