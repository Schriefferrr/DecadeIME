using System;
using System.Linq;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace WinImeNext.Settings
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            if (e.Args.Any(arg => string.Equals(arg, "--install-ui", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(arg, "--uninstall-ui", StringComparison.OrdinalIgnoreCase)))
            {
                var uninstall = e.Args.Any(arg =>
                    string.Equals(arg, "--uninstall-ui", StringComparison.OrdinalIgnoreCase));
                if (!MaintenanceService.IsAdministrator())
                {
                    MessageBox.Show(
                        "请通过安装包中的“安装十年输入法.exe”或“卸载十年输入法.exe”启动。",
                        "十年输入法",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    Shutdown(2);
                    return;
                }
                var maintenance = new MaintenanceWindow(uninstall);
                MainWindow = maintenance;
                maintenance.Show();
                return;
            }
            if (e.Args.Any(arg => string.Equals(arg, "--translator", StringComparison.OrdinalIgnoreCase)))
            {
                // The translator is launched through pythonw.exe by the
                // installer; this switch documents and reserves the entry
                // point without opening a settings window.
                Shutdown(0);
                return;
            }
            if (e.Args.Any(arg => string.Equals(arg, "--mode-overlay", StringComparison.OrdinalIgnoreCase)))
            {
                BundledAssetInstaller.EnsureFontsAvailable();
                TranslatorWorkerLauncher.EnsureStarted();
                var overlay = new ModeOverlayWindow();
                MainWindow = overlay;
                overlay.Show();
                return;
            }
            BundledAssetInstaller.InstallForCurrentUser();
            TranslatorWorkerLauncher.EnsureStarted();
            var window = new MainWindow();
            MainWindow = window;
            window.Show();
        }
    }
}
