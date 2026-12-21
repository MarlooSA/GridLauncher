using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;

namespace GridLauncher
{
    public partial class ActivityLogDialog : Window
    {
        readonly string exportText;

        internal ActivityLogDialog(Window owner, string activity)
        {
            InitializeComponent();
            Owner = owner;
            FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            bool hasActivity = activity.Length > 0;
            LogText.Text = hasActivity ? activity : Loc.T("activity_empty");
            CopyBtn.IsEnabled = ExportBtn.IsEnabled = hasActivity;
            exportText = $"Grid Launcher {App.DisplayVersion}{Environment.NewLine}{Environment.NewLine}{activity}";
            SourceInitialized += (s, e) => Native.SetDarkTitleBar(new WindowInteropHelper(this).Handle, Theme.IsDark);
        }

        void Copy_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(exportText, TextDataFormat.UnicodeText);
                Feedback.Text = Loc.T("copied");
            }
            catch (ExternalException) { Feedback.Text = Loc.T("activity_copy_failed"); }
        }

        void Export_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = "GridLauncher-activity.txt",
                DefaultExt = ".txt",
                Filter = Loc.T("activity_text_filter")
            };
            if (dialog.ShowDialog(this) != true) return;
            try
            {
                File.WriteAllText(dialog.FileName, exportText, new UTF8Encoding(true));
                Feedback.Text = Loc.T("activity_exported");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Feedback.Text = Loc.T("activity_export_failed");
            }
        }
    }
}
