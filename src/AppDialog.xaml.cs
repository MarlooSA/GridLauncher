using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace GridLauncher
{
    public partial class AppDialog : Window
    {
        readonly AppItem editing;
        public AppItem Result { get; private set; }

        public AppDialog(AppItem existing, Window owner)
        {
            editing = existing;
            InitializeComponent();
            if (owner != null) Owner = owner;
            FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            Title = Loc.T(existing != null ? "edit_app" : "add_app");
            SaveBtn.Content = Loc.T("save");
            CancelBtn.Content = Loc.T("cancel");

            if (existing != null)
            {
                PathBox.Text = existing.Path;
                NameBox.Text = existing.Name;
                WaitBox.Text = existing.Wait.ToString();
                ProcBox.Text = existing.Proc;
                AdminSw.IsChecked = existing.Admin;
                MinSw.IsChecked = existing.Minimized;
            }
            else
            {
                WaitBox.Text = "5";
            }
            SourceInitialized += (s, e) => Native.SetDarkTitleBar(new WindowInteropHelper(this).Handle, Theme.IsDark);
        }

        void Browse_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Programs|*.exe;*.lnk;*.url;*.bat;*.cmd|All files|*.*",
            };
            if (dlg.ShowDialog(this) == true)
            {
                PathBox.Text = dlg.FileName;
                AutoFill();
            }
        }

        void PathBox_LostFocus(object sender, RoutedEventArgs e) { AutoFill(); }

        void AutoFill()
        {
            var path = PathBox.Text.Trim().Trim('"');
            if (path.Length == 0) return;
            if (NameBox.Text.Trim().Length == 0) NameBox.Text = ProcessUtil.DefaultName(path);
            if (ProcBox.Text.Trim().Length == 0 && path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                ProcBox.Text = System.IO.Path.GetFileName(path);
        }

        void Digits_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        void Save_Click(object sender, RoutedEventArgs e)
        {
            var path = PathBox.Text.Trim().Trim('"');
            if (path.Length == 0) { ErrorText.Text = Loc.T("err_path"); return; }

            bool url = ProcessUtil.IsUrl(path);
            if (!url && !File.Exists(path)) { ErrorText.Text = Loc.T("err_missing"); return; }

            var proc = ProcBox.Text.Trim();
            if (proc.Length == 0 && !url)
            {
                Mouse.OverrideCursor = Cursors.Wait;
                try { proc = ProcessUtil.DeriveProc(path); }
                finally { Mouse.OverrideCursor = null; }
            }

            int wait;
            if (!int.TryParse(WaitBox.Text, out wait)) wait = 5;

            Result = new AppItem
            {
                Id = editing != null ? editing.Id : Guid.NewGuid().ToString("N"),
                Name = NameBox.Text.Trim().Length > 0 ? NameBox.Text.Trim() : ProcessUtil.DefaultName(path),
                Path = url ? path : System.IO.Path.GetFullPath(path),
                Wait = wait,
                Enabled = editing == null || editing.Enabled,
                Admin = AdminSw.IsChecked == true,
                Minimized = MinSw.IsChecked == true,
                Proc = proc,
            };
            DialogResult = true;
        }
    }
}
