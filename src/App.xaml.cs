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
            // The Windows Run entry passes --startup; manual launches remain visible.
            if (win.StartMinimized && Array.Exists(e.Args, arg =>
                    string.Equals(arg, "--startup", StringComparison.OrdinalIgnoreCase)))
                win.WindowState = WindowState.Minimized;
            win.Show();
        }
    }
}
