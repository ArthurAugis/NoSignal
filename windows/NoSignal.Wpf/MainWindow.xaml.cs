using System;
using System.Windows;
using System.Windows.Input;
using NoSignal.Wpf.ViewModels;

namespace NoSignal.Wpf
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            var vm = new MainWindowViewModel();
            DataContext = vm;
            vm.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == "IsWindowFullscreen")
                {
                    UpdateWindowFullscreen(vm.IsWindowFullscreen);
                }
            };
            SizeChanged += MainWindow_SizeChanged;
        }

        private WindowStyle _previousWindowStyle = WindowStyle.SingleBorderWindow;
        private WindowState _previousWindowState = WindowState.Normal;
        private ResizeMode _previousResizeMode = ResizeMode.CanResize;
        private System.Windows.Shell.WindowChrome? _savedWindowChrome;

        private void UpdateWindowFullscreen(bool isFullscreen)
        {
            if (isFullscreen)
            {
                _previousWindowStyle = WindowStyle;
                _previousWindowState = WindowState;
                _previousResizeMode = ResizeMode;
                _savedWindowChrome = System.Windows.Shell.WindowChrome.GetWindowChrome(this);

                System.Windows.Shell.WindowChrome.SetWindowChrome(this, null);
                WindowStyle = WindowStyle.None;
                ResizeMode = ResizeMode.NoResize;
                WindowState = WindowState.Normal; 
                WindowState = WindowState.Maximized;
            }
            else
            {
                WindowStyle = _previousWindowStyle;
                ResizeMode = _previousResizeMode;
                WindowState = _previousWindowState;
                if (_savedWindowChrome != null)
                {
                    System.Windows.Shell.WindowChrome.SetWindowChrome(this, _savedWindowChrome);
                }
            }
        }

        private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (DataContext is MainWindowViewModel vm)
            {
                vm.IsNarrowMode = e.NewSize.Width < 680;
            }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}