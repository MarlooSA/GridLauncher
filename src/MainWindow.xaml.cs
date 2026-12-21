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
        readonly ActivityLog activity = new ActivityLog(ConfigStore.DataDirectory);
        Profile active;
        NotifyCollectionChangedEventHandler appsChanged;
        HotkeyManager hotkeys;
        TextBox shortcutCapture;
        ProfileNotice profileNotice;
        const int RunHotkey = 1, CloseHotkey = 2, NextProfileHotkey = 3, PreviousProfileHotkey = 4, FirstProfileHotkey = 5;

        System.Windows.Forms.NotifyIcon tray;
        System.Windows.Forms.ToolStripMenuItem miShow, miRun, miClose, miQuit;

        readonly DispatcherTimer statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        readonly DispatcherTimer saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        readonly DispatcherTimer progressHideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(3500) };

        CancellationTokenSource runCts;
        Task runFinished = Task.CompletedTask;
        bool running, closingApps, quitting, trayHinted, loadingUi;

        public bool StartMinimized => cfg.Settings.StartMinimized;

        public MainWindow()
        {
            cfg = ConfigStore.Load();
            Loc.SetLang(cfg.Lang);
            Theme.ApplyFonts();
            var initialProfile = cfg.Profiles.First(p => p.Name == cfg.ActiveProfile);
            Theme.Apply(Theme.Selected(cfg, initialProfile));

            InitializeComponent();
            var workArea = SystemParameters.WorkArea;
            Width = Math.Min(Width, workArea.Width);
            Height = Math.Min(Height, workArea.Height);
            // Use the largest frame of the bundled Windows icon for both in-app logos.
            BrandImage.Source = (Icon as System.Windows.Media.Imaging.BitmapFrame)?.Decoder?.Frames
                .OrderByDescending(f => f.PixelWidth).FirstOrDefault() ?? Icon;
            AboutVersion.Text = App.DisplayVersion;
            FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            SourceInitialized += (s, e) => ApplyTitleBar();

            Observable.Persisted += RequestSave;
            saveTimer.Tick += (s, e) => { saveTimer.Stop(); ConfigStore.Save(cfg); };
            statusTimer.Tick += StatusTick;
            IsVisibleChanged += (s, e) => UpdateMonitoring();
            StateChanged += (s, e) => UpdateMonitoring();
            AppsPage.IsVisibleChanged += (s, e) => UpdateMonitoring();
            progressHideTimer.Tick += (s, e) =>
            {
                progressHideTimer.Stop();
                if (!running) ProgressCard.Visibility = Visibility.Collapsed;
            };

            Deactivated += (s, e) => EndHotkeyCapture();
            ProfileCombo.ItemsSource = cfg.Profiles;
            ProfileCombo.SelectedItem = initialProfile;
            ProfileShortcuts.ItemsSource = cfg.Profiles;
            cfg.Profiles.CollectionChanged += (s, e) => ApplyHotkeys();

            LoadSettingsUi();
            if (cfg.Settings.TrayOnClose) BuildTray();

            hotkeys = new HotkeyManager(this);
            hotkeys.Pressed += OnHotkey;
            ApplyHotkeys();

            UpdateThemeIcon();
            UpdateRunButton();
            UpdateTrayLabels();
        }

        // ───────────────────────── عام ─────────────────────────
        void RequestSave()
        {
            if (quitting) return;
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
            var selection = Theme.Selected(cfg, active);
            if (selection.Id == "dark" || selection.Id == "light")
                SelectTheme(selection.IsLight ? "dark" : "light", null);
            else SelectTheme(selection.Id, !selection.IsLight);
        }

        void Lang_Click(object sender, RoutedEventArgs e)
        {
            cfg.Lang = Loc.Lang == "ar" ? "en" : "ar";
            Loc.SetLang(cfg.Lang);
            FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            foreach (var p in cfg.Profiles)
                foreach (var a in p.Apps) a.NotifyLang();
            RefreshEmpty();
            UpdateRunButton();
            UpdateThemeIcon();
            UpdateTrayLabels();
            RefreshAfterCombo();
            RefreshUpdateStatus();
            RefreshThemes();
            RequestSave();
        }

        void Nav_Click(object sender, RoutedEventArgs e)
        {
            EndHotkeyCapture();
            AppsPage.Visibility = NavApps.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            ThemesPage.Visibility = NavThemes.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            RefreshThemes();
            SettingsPage.Visibility = NavSettings.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            AboutPage.Visibility = NavAbout.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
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
            bool changed = active != null;
            if (changed)
            {
                active.IsActive = false;
                activity.Record("activity_profile", p.Name);
            }
            p.IsActive = true;
            if (active != null && appsChanged != null) active.Apps.CollectionChanged -= appsChanged;
            active = p;
            cfg.ActiveProfile = p.Name;
            appsChanged = (s, e) => { RefreshEmpty(); UpdateMonitoring(); RequestSave(); };
            p.Apps.CollectionChanged += appsChanged;
            AppsList.ItemsSource = p.Apps;
            ProfileTitle.Text = p.Name;
            RefreshEmpty();
            if (changed) ApplyCurrentTheme();
            UpdateMonitoring();
        }

        void RefreshEmpty()
        {
            int n = active == null ? 0 : active.Apps.Count;
            EmptyState.Visibility = n == 0 ? Visibility.Visible : Visibility.Collapsed;
            AppsList.Visibility = n == 0 ? Visibility.Collapsed : Visibility.Visible;
            CountText.Text = n == 0 ? "" : Loc.T("n_apps", active.Apps.Count(a => a.Enabled), n);
            CheckProfileBtn.Visibility = n == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        void AppEnabled_Click(object sender, RoutedEventArgs e)
        {
            RefreshEmpty();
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
            var profile = active;
            var dlg = new AppDialog(null, this);
            if (dlg.ShowDialog() == true && dlg.Result != null) profile.Apps.Add(dlg.Result);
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
                app.RelatedProcesses = r.RelatedProcesses;
                app.CloseChildren = r.CloseChildren;
                if (string.IsNullOrWhiteSpace(app.Proc)) app.IsRunning = false;
                UpdateMonitoring();
            }
        }

        void DeleteApp_Click(object sender, RoutedEventArgs e)
        {
            var profile = active;
            var app = ((FrameworkElement)sender).DataContext as AppItem;
            if (app == null) return;
            if (PromptDialog.Confirm(this, Loc.T("confirm_del_app", app.Name), Loc.T("delete")))
                profile.Apps.Remove(app);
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

        bool checkingStatus;

        void UpdateMonitoring()
        {
            bool needed = !quitting && IsVisible && WindowState != WindowState.Minimized &&
                AppsPage.IsVisible && active != null && active.Apps.Any(a => !string.IsNullOrWhiteSpace(a.Proc));
            if (!needed)
            {
                statusTimer.Stop();
                return;
            }
            statusTimer.Start();
            StatusTick(null, EventArgs.Empty);
        }

        async void StatusTick(object sender, EventArgs e)
        {
            if (checkingStatus || !statusTimer.IsEnabled) return;
            checkingStatus = true;
            try
            {
                var names = await Task.Run(ProcessUtil.RunningNames);
                if (!statusTimer.IsEnabled) return;
                foreach (var a in active.Apps)
                {
                    var key = ProcessUtil.NameKey(a.Proc);
                    a.IsRunning = key.Length > 0 && names.Contains(key);
                }
            }
            catch (System.ComponentModel.Win32Exception) { /* Retry on the next visible refresh. */ }
            finally { checkingStatus = false; }
        }

        // ───────────────────────── تشغيل الكل ─────────────────────────
        void UpdateRunButton()
        {
            CheckProfileBtn.IsEnabled = !running && !closingApps && !checkingProfile;
            RunText.Text = Loc.T(running ? "stop" : "run_all");
            RunIcon.Data = (Geometry)FindResource(running ? "IcoStop" : "IcoPlay");
        }

        async void Run_Click(object sender, RoutedEventArgs e) { await ToggleRunAsync(); }

        async Task ToggleRunAsync()
        {
            if (quitting || checkingProfile || closingApps || active == null || OwnedWindows.Count != 0) return;
            if (running)
            {
                if (runCts != null) runCts.Cancel();
                return;
            }
            string profile = active.Name;
            var apps = await CheckProfileAsync(active);
            if (apps == null || quitting) return;
            activity.Record("activity_run_started", profile, apps.Count);

            running = true;
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            runFinished = completion.Task;
            runCts = new CancellationTokenSource();
            var ct = runCts.Token;
            UpdateRunButton();
            progressHideTimer.Stop();
            ProgressCard.Visibility = Visibility.Visible;
            RunBar.Value = 0;
            ProgressTitle.Text = "";
            ProgressSub.Text = "";
            bool completed = true;
            int failures = 0;
            string endEvent = "activity_run_done";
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
                        activity.Record("activity_launch_skipped", profile, a.Name);
                        continue;
                    }
                    ct.ThrowIfCancellationRequested();

                    ProgressTitle.Text = Loc.T("launching", a.Name);
                    ProgressSub.Text = "";
                    RunBar.Value = i * 1000.0 / apps.Count;
                    var result = await Task.Run(() => ProcessUtil.Launch(a, ct));
                    activity.Record(result.Started ? "activity_launch" : "activity_launch_failed", profile, a.Name);
                    if (!result.Started)
                    {
                        failures++;
                        Toast(Loc.T("launch_failed", a.Name));
                        continue;
                    }
                    if (a.Minimized)
                        windowTasks.Add(ReportMinimizeAsync(profile, a.Name, result.WindowReady, ct));

                    if (i < apps.Count - 1 && a.Wait > 0)
                    {
                        var end = DateTime.UtcNow.AddSeconds(a.Wait);
                        while (true)
                        {
                            double left = (end - DateTime.UtcNow).TotalSeconds;
                            if (left <= 0) break;
                            bool visible = AppsPage.IsVisible && WindowState != WindowState.Minimized;
                            if (visible)
                            {
                                ProgressSub.Text = Loc.T("next_in", (int)Math.Ceiling(left));
                                RunBar.Value = (i + 1 - left / a.Wait) * 1000.0 / apps.Count;
                            }
                            await Task.Delay(Math.Clamp((int)(left * 1000), 1, visible ? 150 : 1000), ct);
                        }
                        ProgressSub.Text = "";
                    }
                }
                if (cfg.Settings.AfterFinish == "close")
                    await Task.WhenAll(windowTasks).WaitAsync(ct);
                ct.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException) { completed = false; endEvent = "activity_run_stopped"; }
            catch (Exception) { completed = false; endEvent = "activity_run_error"; }
            finally
            {
                running = false;
                if (runCts != null) { runCts.Dispose(); runCts = null; }
                completion.TrySetResult();
            }
            activity.Record(endEvent, profile);

            ProgressSub.Text = "";
            ProgressTitle.Text = !completed ? Loc.T("run_stopped") :
                failures == 0 ? Loc.T("run_done") : Loc.T("run_with_errors", failures);
            if (completed) RunBar.Value = 1000;
            UpdateRunButton();
            progressHideTimer.Stop();
            progressHideTimer.Start();
            StatusTick(null, EventArgs.Empty);
            if (completed && failures == 0) AfterRun();
        }

        async Task ReportMinimizeAsync(string profile, string name, Task<bool> result, CancellationToken ct)
        {
            if (!await result && !ct.IsCancellationRequested && !quitting)
            {
                activity.Record("activity_min_unconfirmed", profile, name);
                Toast(Loc.T("min_unconfirmed", name));
            }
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
            if (quitting || checkingProfile || closingApps || active == null || OwnedWindows.Count != 0) return;
            string profile = active.Name;
            var apps = active.Apps.Select(a => a.Clone()).ToList();
            closingApps = true;
            CheckProfileBtn.IsEnabled = false;
            CloseBtn.IsEnabled = false;
            RunBtn.IsEnabled = false;
            try
            {
                runCts?.Cancel();
                await runFinished;
                var result = await Task.Run(() => ProcessClosing.CloseAsync(apps));
                if (result.Configured) activity.Record("activity_close_result", profile, result.Matched, result.Remaining);
                else activity.Record("activity_close_empty", profile);
                if (!result.Configured) Toast(Loc.T("no_proc"));
                else if (result.Remaining > 0) Toast(Loc.T("close_remaining", result.Remaining));
                else Toast(Loc.T(result.Matched == 0 ? "close_none_running" : "closed"));
            }
            catch (Exception)
            {
                activity.Record("activity_close_error", profile);
                Toast(Loc.T("close_failed"));
            }
            finally
            {
                closingApps = false;
                CheckProfileBtn.IsEnabled = true;
                CloseBtn.IsEnabled = true;
                RunBtn.IsEnabled = true;
            }
            StatusTick(null, EventArgs.Empty);
        }

        // ───────────────────────── الإعدادات ─────────────────────────
        void ShowActivityLog_Click(object sender, RoutedEventArgs e)
        {
            new ActivityLogDialog(this, activity.Render()).ShowDialog();
        }

        void LoadSettingsUi()
        {
            loadingUi = true;
            RefreshShortcutFields();
            StartMinSw.IsChecked = cfg.Settings.StartMinimized;
            // An installer can move the launcher or remove its startup entry.
            cfg.Settings.Autostart = Autostart.IsEnabled(cfg.Settings.Autostart);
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
            if (!Autostart.Set(AutoSw.IsChecked == true))
            {
                AutoSw.IsChecked = cfg.Settings.Autostart;
                Toast(Loc.T("autostart_error"));
                return;
            }
            cfg.Settings.Autostart = AutoSw.IsChecked == true;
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
            if (cfg.Settings.TrayOnClose)
            {
                BuildTray();
                UpdateTrayLabels();
            }
            else DisposeTray();
            RequestSave();
        }

        // — اختصارات الكيبورد —
        void EndHotkeyCapture()
        {
            if (shortcutCapture == null) return;
            shortcutCapture = null;
            FocusManager.SetFocusedElement(this, LayoutRoot);
            Keyboard.Focus(LayoutRoot);
            ApplyHotkeys();
        }

        void Window_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (shortcutCapture != null && !shortcutCapture.IsMouseOver) EndHotkeyCapture();
        }

        void Hk_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (!ReferenceEquals(shortcutCapture, sender)) return;
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.ImeProcessed) key = e.ImeProcessedKey;
            var mods = Keyboard.Modifiers;
            if (key == Key.Tab && (mods == ModifierKeys.None || mods == ModifierKeys.Shift)) return;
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
            var field = (TextBox)sender;
            object target = field.Tag;
            if (target == null)
                target = field == HkRun ? RunHotkey : field == HkClose ? CloseHotkey :
                    field == HkPreviousProfile ? PreviousProfileHotkey : NextProfileHotkey;
            SetHotkey(target, value);
            EndHotkeyCapture();
        }

        void SetHotkey(object target, string value)
        {
            var profile = target as Profile;
            if (profile != null && !cfg.Profiles.Contains(profile)) return;
            int id = profile == null ? Convert.ToInt32(target) : FirstProfileHotkey + cfg.Profiles.IndexOf(profile);

            ApplyHotkeys(id);
            if (!hotkeys.Register(id, value))
            {
                ApplyHotkeys();
                Toast(Loc.T("hk_busy"));
                return;
            }

            if (profile != null) profile.Shortcut = value;
            else if (id == RunHotkey) cfg.Settings.HotkeyRun = value;
            else if (id == CloseHotkey) cfg.Settings.HotkeyClose = value;
            else if (id == PreviousProfileHotkey) cfg.Settings.HotkeyPreviousProfile = value;
            else cfg.Settings.HotkeyNextProfile = value;
            RefreshShortcutFields();
            RequestSave();
        }

        void RefreshShortcutFields()
        {
            HkRun.Text = HotkeyUtil.Format(cfg.Settings.HotkeyRun);
            HkClose.Text = HotkeyUtil.Format(cfg.Settings.HotkeyClose);
            HkNextProfile.Text = HotkeyUtil.Format(cfg.Settings.HotkeyNextProfile);
            HkPreviousProfile.Text = HotkeyUtil.Format(cfg.Settings.HotkeyPreviousProfile);
        }

        void HkClear_Click(object sender, RoutedEventArgs e)
        {
            SetHotkey(((Button)sender).Tag, "");
        }

        void Hk_GotFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            shortcutCapture = (TextBox)sender;
            hotkeys?.UnregisterAll();
        }

        void Hk_LostFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (!ReferenceEquals(shortcutCapture, sender)) return;
            shortcutCapture = null;
            ApplyHotkeys();
        }

        void ApplyHotkeys(int skipId = 0)
        {
            if (hotkeys == null) return;
            hotkeys.UnregisterAll();
            if (skipId != RunHotkey) hotkeys.Register(RunHotkey, cfg.Settings.HotkeyRun);
            if (skipId != CloseHotkey) hotkeys.Register(CloseHotkey, cfg.Settings.HotkeyClose);
            if (skipId != PreviousProfileHotkey) hotkeys.Register(PreviousProfileHotkey, cfg.Settings.HotkeyPreviousProfile);
            if (skipId != NextProfileHotkey) hotkeys.Register(NextProfileHotkey, cfg.Settings.HotkeyNextProfile);
            for (int i = 0; i < cfg.Profiles.Count; i++)
            {
                int id = FirstProfileHotkey + i;
                if (id != skipId) hotkeys.Register(id, cfg.Profiles[i].Shortcut);
            }
        }

        void OnHotkey(int id)
        {
            int profileIndex = id - FirstProfileHotkey;
            var profile = profileIndex >= 0 && profileIndex < cfg.Profiles.Count ? cfg.Profiles[profileIndex] : null;
            Dispatcher.BeginInvoke(new Action(async () =>
            {
                if (quitting || checkingProfile || shortcutCapture != null || OwnedWindows.Count != 0) return;
                if (id == RunHotkey) await ToggleRunAsync();
                else if (id == CloseHotkey) await CloseAllAsync();
                else if (id == NextProfileHotkey || id == PreviousProfileHotkey)
                {
                    int count = cfg.Profiles.Count;
                    int delta = id == NextProfileHotkey ? 1 : -1;
                    if (count != 0) SelectProfileFromShortcut(cfg.Profiles[(cfg.Profiles.IndexOf(active) + count + delta) % count]);
                }
                else if (profile != null && cfg.Profiles.Contains(profile))
                    SelectProfileFromShortcut(profile);
            }));
        }

        void SelectProfileFromShortcut(Profile profile)
        {
            if (draggedApp != null) return;
            ProfileCombo.SelectedItem = profile;
            profileNotice ??= new ProfileNotice();
            profileNotice.ShowProfile(profile.Name);
        }

        // ───────────────────────── شريط المهام (System Tray) ─────────────────────────
        void BuildTray()
        {
            if (tray != null) return;
            tray = new System.Windows.Forms.NotifyIcon { Text = AppName };
            var sri = Application.GetResourceStream(new Uri("pack://application:,,,/GridLauncher;component/Assets/icon.ico"));
            if (sri != null)
            {
                using var stream = sri.Stream;
                tray.Icon = new System.Drawing.Icon(stream, 32, 32);
            }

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

        void DisposeTray()
        {
            if (tray == null) return;
            tray.Visible = false;
            tray.ContextMenuStrip?.Dispose();
            tray.Icon?.Dispose();
            tray.Dispose();
            tray = null;
            miShow = miRun = miClose = miQuit = null;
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
            profileNotice?.Close();
            DisposeTray();
            Observable.Persisted -= RequestSave;
            progressHideTimer.Stop();
            activity.Flush();
            statusTimer.Stop();
            if (saveTimer.IsEnabled)
            {
                saveTimer.Stop();
                ConfigStore.Save(cfg);
            }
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
