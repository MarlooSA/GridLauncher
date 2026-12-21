using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace GridLauncher
{
    public partial class ProfileCheckDialog : Window
    {
        readonly bool manual;
        internal List<ProfileCheck> Rows { get; private set; }

        internal ProfileCheckDialog(Window owner, string name, List<ProfileCheck> rows, bool manual)
        {
            this.manual = manual;
            InitializeComponent();
            Owner = owner;
            FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            SourceInitialized += (s, e) => Native.SetDarkTitleBar(new WindowInteropHelper(this).Handle, Theme.IsDark);
            Width = Math.Min(Width, SystemParameters.WorkArea.Width - 40);
            ListScroll.MaxHeight = Math.Max(100, SystemParameters.WorkArea.Height * 0.55);
            ProfileName.Text = name;
            ContinueBtn.Visibility = manual ? Visibility.Collapsed : Visibility.Visible;
            Display(rows);
        }

        void Display(List<ProfileCheck> rows)
        {
            Rows = rows;
            var issues = rows.Where(x => !x.Skipped && !x.Ready).ToList();
            Issues.ItemsSource = issues;
            Hint.Text = Loc.T(issues.Count == 0 ? "check_ready" : "check_hint");
            RetryBtn.Visibility = issues.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            int count = rows.Count(x => x.Ready);
            ContinueBtn.Content = issues.Count == 0 ? Loc.T("run_all") : Loc.T("check_run_valid", count);
            ContinueBtn.IsEnabled = count > 0;
        }

        void Browse_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).DataContext is not ProfileCheck row) return;
            var file = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Programs|*.exe;*.lnk;*.url;*.bat;*.cmd|All files|*.*",
                DereferenceLinks = false
            };
            if (file.ShowDialog(this) != true) return;
            row.Draft = file.FileName;
            Issues.Items.Refresh();
            ContinueBtn.IsEnabled = false;
        }

        void Draft_Changed(object sender, TextChangedEventArgs e)
        {
            if (sender is TextBox field && field.IsLoaded) ContinueBtn.IsEnabled = false;
        }

        async void Recheck_Click(object sender, RoutedEventArgs e)
        {
            ContinueBtn.IsEnabled = RetryBtn.IsEnabled = Issues.IsEnabled = false;
            Hint.Text = Loc.T("check_busy");
            try
            {
                var rows = await ProfileCheck.ScanAsync(Rows.Select(x => new ProfileCheck(x.App, x.Draft)), manual);
                if (!IsVisible) return;
                foreach (var row in rows) row.ApplyRepair();
                Display(rows);
            }
            catch (OperationCanceledException) { Hint.Text = Loc.T("check_timeout"); }
            finally { RetryBtn.IsEnabled = Issues.IsEnabled = true; }
        }

        void Continue_Click(object sender, RoutedEventArgs e)
        {
            if (!manual && Rows.Any(x => x.Ready) && !Rows.Any(x => x.Edited)) DialogResult = true;
        }
    }
}
