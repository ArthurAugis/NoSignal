using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace NoSignal.Installer
{
    public partial class MainWindow : Window
    {
        private string _targetDirectory;

        public MainWindow()
        {
            InitializeComponent();
            
            _targetDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NoSignalApp");
            PathTextBox.Text = _targetDirectory;
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                DragMove();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Browse_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog
            {
                Title = "Select Installation Folder",
                InitialDirectory = _targetDirectory
            };

            if (dialog.ShowDialog() == true)
            {
                _targetDirectory = dialog.FolderName;
                PathTextBox.Text = _targetDirectory;
            }
        }

        private async void Install_Click(object sender, RoutedEventArgs e)
        {
            _targetDirectory = PathTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(_targetDirectory))
            {
                MessageBox.Show("Please enter a valid path.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            OptionsGrid.Visibility = Visibility.Collapsed;
            OptionsButtonsGrid.Visibility = Visibility.Collapsed;
            ProgressGrid.Visibility = Visibility.Visible;

            try
            {
                await Task.Run(() => PerformInstallation());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Installation error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                ProgressGrid.Visibility = Visibility.Collapsed;
                OptionsGrid.Visibility = Visibility.Visible;
                OptionsButtonsGrid.Visibility = Visibility.Visible;
            }
        }

        private void UpdateProgress(double percentage, string status)
        {
            Dispatcher.Invoke(() =>
            {
                StatusTextBlock.Text = status;
                ProgressBarFill.Width = (percentage / 100.0) * 536;
            });
        }

        private void PerformInstallation()
        {
            UpdateProgress(10, "Preparing installation...");
            System.Threading.Thread.Sleep(500);

            if (!Directory.Exists(_targetDirectory))
            {
                Directory.CreateDirectory(_targetDirectory);
            }

            var exePath = Path.Combine(_targetDirectory, "NoSignal.Wpf.exe");
            var icoPath = Path.Combine(_targetDirectory, "app_logo.ico");

            var assembly = Assembly.GetExecutingAssembly();
            var resources = assembly.GetManifestResourceNames();

            var exeResource = resources.FirstOrDefault(r => r.EndsWith("NoSignal.Wpf.exe", StringComparison.OrdinalIgnoreCase));
            var icoResource = resources.FirstOrDefault(r => r.EndsWith("app_logo.ico", StringComparison.OrdinalIgnoreCase));

            if (exeResource == null || icoResource == null)
            {
                throw new Exception("Installation resources were not found in the installer package.");
            }

            UpdateProgress(30, "Copying application files...");
            using (var stream = assembly.GetManifestResourceStream(exeResource))
            using (var fileStream = File.Create(exePath))
            {
                stream!.CopyTo(fileStream);
            }

            UpdateProgress(60, "Copying graphic resources...");
            using (var stream = assembly.GetManifestResourceStream(icoResource))
            using (var fileStream = File.Create(icoPath))
            {
                stream!.CopyTo(fileStream);
            }

            var uninstallExePath = Path.Combine(_targetDirectory, "Uninstall.exe");
            try
            {
                var currentInstallerExe = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
                if (!string.IsNullOrEmpty(currentInstallerExe) && File.Exists(currentInstallerExe))
                {
                    File.Copy(currentInstallerExe, uninstallExePath, true);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to copy self as uninstaller: {ex.Message}");
            }

            UpdateProgress(80, "Creating shortcuts...");

            bool createDesktop = false;
            bool createStartMenu = false;
            Dispatcher.Invoke(() =>
            {
                createDesktop = DesktopShortcutCheckBox.IsChecked == true;
                createStartMenu = StartMenuShortcutCheckBox.IsChecked == true;
            });

            if (createDesktop)
            {
                var desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                var linkPath = Path.Combine(desktopDir, "NoSignal.lnk");
                CreateShortcut(linkPath, exePath, icoPath, _targetDirectory);
            }

            if (createStartMenu)
            {
                var startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft\\Windows\\Start Menu\\Programs");
                var linkPath = Path.Combine(startMenuDir, "NoSignal.lnk");
                CreateShortcut(linkPath, exePath, icoPath, _targetDirectory);
            }

            try
            {
                var registryPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\NoSignal";
                using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(registryPath))
                {
                    key.SetValue("DisplayName", "NoSignal");
                    key.SetValue("DisplayVersion", "1.1.0");
                    key.SetValue("Publisher", "NoSignal");
                    key.SetValue("DisplayIcon", icoPath);
                    key.SetValue("UninstallString", "\"" + uninstallExePath + "\" /uninstall");
                    key.SetValue("InstallLocation", _targetDirectory);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to write uninstall registry key: {ex.Message}");
            }

            UpdateProgress(100, "Installation complete!");
            System.Threading.Thread.Sleep(500);

            Dispatcher.Invoke(() =>
            {
                ProgressGrid.Visibility = Visibility.Collapsed;
                FinishedGrid.Visibility = Visibility.Visible;
                FinishedButtonsGrid.Visibility = Visibility.Visible;
            });
        }

        private void CreateShortcut(string shortcutPath, string targetPath, string iconPath, string workingDir)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell")!;
                dynamic shell = Activator.CreateInstance(t)!;
                dynamic shortcut = shell.CreateShortcut(shortcutPath);
                shortcut.TargetPath = targetPath;
                shortcut.IconLocation = iconPath;
                shortcut.WorkingDirectory = workingDir;
                shortcut.Save();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to create shortcut: {ex.Message}");
            }
        }

        private void Finish_Click(object sender, RoutedEventArgs e)
        {
            if (LaunchCheckBox.IsChecked == true)
            {
                var exePath = Path.Combine(_targetDirectory, "NoSignal.Wpf.exe");
                if (File.Exists(exePath))
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = exePath,
                        WorkingDirectory = _targetDirectory
                    });
                }
            }
            Close();
        }
    }
}