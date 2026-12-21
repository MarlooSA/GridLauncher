using System.ComponentModel;
using System.Diagnostics;
using System.Windows;

namespace GridLauncher
{
    public partial class MainWindow
    {
        UpdateResult updateResult;

        async void CheckUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (updateResult?.State == UpdateState.Checking) return;
            updateResult = new UpdateResult(UpdateState.Checking);
            RefreshUpdateStatus();

            updateResult = await UpdateCheck.CheckAsync(App.DisplayVersion);
            if (!quitting) RefreshUpdateStatus();
        }

        void RefreshUpdateStatus()
        {
            if (updateResult == null) return;
            CheckUpdateBtn.IsEnabled = updateResult.State != UpdateState.Checking;
            OpenReleaseBtn.Visibility = updateResult.Page == null ? Visibility.Collapsed : Visibility.Visible;
            UpdateFeedback.Visibility = Visibility.Visible;
            UpdateFeedback.Text = updateResult.State switch
            {
                UpdateState.Checking => Loc.T("update_checking"),
                UpdateState.Available => Loc.T("update_available", updateResult.Release),
                UpdateState.Current => Loc.T("update_current"),
                UpdateState.Ahead => Loc.T("update_ahead", updateResult.Release),
                UpdateState.NoRelease => Loc.T("update_no_release"),
                _ => Loc.T("update_unavailable")
            };
        }

        void OpenRelease_Click(object sender, RoutedEventArgs e)
        {
            if (updateResult?.Page == null) return;
            try
            {
                Process.Start(new ProcessStartInfo(updateResult.Page.AbsoluteUri) { UseShellExecute = true })?.Dispose();
            }
            catch (Win32Exception) { Toast(Loc.T("open_release_failed")); }
        }
    }
}
