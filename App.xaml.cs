using System;
using System.Threading;
using System.Windows;

namespace GridLauncher
{
    public partial class App : Application
    {
        Mutex _single;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            bool created;
            _single = new Mutex(true, "3ArabSim.GridLauncher.SingleInstance", out created);
            if (!created)
            {
                Shutdown();
                return;
            }

            var win = new MainWindow();
            MainWindow = win;
            if (win.StartMinimized) win.WindowState = WindowState.Minimized;
            win.Show();
        }
    }
}
