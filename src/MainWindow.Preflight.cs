using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace GridLauncher
{
    public partial class MainWindow
    {
        bool checkingProfile;

        async void CheckProfile_Click(object sender, RoutedEventArgs e)
        {
            await CheckProfileAsync(active, manual: true);
        }

        async Task<List<AppItem>> CheckProfileAsync(Profile profile, bool manual = false)
        {
            if (profile == null || checkingProfile || running || closingApps || quitting) return null;
            var enabled = profile.Apps.Where(a => a.Enabled).ToList();
            if (enabled.Count == 0)
            {
                if (!manual) activity.Record("activity_run_empty", profile.Name);
                Toast(Loc.T("no_enabled"));
                return null;
            }

            checkingProfile = true;
            CheckProfileBtn.Tag = "Busy";
            CheckProfileBtn.IsEnabled = RunBtn.IsEnabled = CloseBtn.IsEnabled = false;
            try
            {
                var rows = await ProfileCheck.ScanAsync(enabled.Select(a => new ProfileCheck(a)), manual);
                if (quitting) return null;
                if (active != profile || !enabled.SequenceEqual(profile.Apps.Where(a => a.Enabled)) ||
                    rows.Any(x => !x.Unchanged))
                {
                    Toast(Loc.T("check_changed"));
                    return null;
                }
                if (rows.Any(x => !x.Skipped && !x.Ready))
                {
                    if (!IsVisible || WindowState == WindowState.Minimized) ShowFromTray();
                    var dialog = new ProfileCheckDialog(this, profile.Name, rows, manual);
                    bool confirmed = dialog.ShowDialog() == true;
                    UpdateMonitoring();
                    if (!confirmed || manual || quitting || active != profile) return null;
                    rows = dialog.Rows;
                }
                else if (manual)
                {
                    Toast(Loc.T("check_ready"));
                    return null;
                }

                foreach (var row in rows.Where(x => !x.Ready))
                    activity.Record(row.Skipped ? "activity_launch_skipped" : "activity_check_skipped", profile.Name, row.Name);
                var apps = rows.Where(x => x.Ready).Select(x => x.App.Clone()).ToList();
                if (apps.Count > 0) return apps;
                Toast(Loc.T("check_running"));
            }
            catch (OperationCanceledException) { Toast(Loc.T("check_timeout")); }
            finally
            {
                checkingProfile = false;
                CheckProfileBtn.Tag = null;
                CheckProfileBtn.IsEnabled = RunBtn.IsEnabled = CloseBtn.IsEnabled = true;
            }
            return null;
        }
    }
}
