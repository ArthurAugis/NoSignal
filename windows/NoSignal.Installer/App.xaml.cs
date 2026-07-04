using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Diagnostics;

namespace NoSignal.Installer
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            if (e.Args.Contains("/uninstall", StringComparer.OrdinalIgnoreCase))
            {
                PerformSilentUninstall();
                Shutdown();
                return;
            }

            base.OnStartup(e);
        }

        private void PerformSilentUninstall()
        {
            try
            {
                var installDir = AppDomain.CurrentDomain.BaseDirectory;
                var exePath = Path.Combine(installDir, "NoSignal.Wpf.exe");
                var icoPath = Path.Combine(installDir, "app_logo.ico");

                foreach (var process in Process.GetProcessesByName("NoSignal.Wpf"))
                {
                    try { process.Kill(); process.WaitForExit(2000); } catch {}
                }

                var desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                var desktopLink = Path.Combine(desktopDir, "NoSignal.lnk");
                if (File.Exists(desktopLink)) File.Delete(desktopLink);

                var startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft\\Windows\\Start Menu\\Programs");
                var startMenuLink = Path.Combine(startMenuDir, "NoSignal.lnk");
                if (File.Exists(startMenuLink)) File.Delete(startMenuLink);

                if (File.Exists(exePath)) File.Delete(exePath);
                if (File.Exists(icoPath)) File.Delete(icoPath);

                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall", true))
                {
                    if (key != null)
                    {
                        key.DeleteSubKeyTree("NoSignal", false);
                    }
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c timeout /t 1 /nobreak >nul & del /f /q \"{Path.Combine(installDir, "Uninstall.exe")}\" & rmdir /s /q \"{installDir.TrimEnd('\\')}\"",
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
        }
    }
}
