using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace NoSignal.Wpf
{
    public partial class CreatePlaylistWindow : Window
    {
        public string ResultPlaylistName { get; private set; } = string.Empty;
        public string ResultCoverImagePath { get; private set; } = string.Empty;

        public static readonly DependencyProperty CoverImagePathProperty =
            DependencyProperty.Register(nameof(CoverImagePath), typeof(string), typeof(CreatePlaylistWindow),
                new PropertyMetadata(string.Empty, OnCoverImagePathChanged));

        public string CoverImagePath
        {
            get => (string)GetValue(CoverImagePathProperty);
            set => SetValue(CoverImagePathProperty, value);
        }

        public static readonly DependencyProperty HasCoverImageProperty =
            DependencyProperty.Register(nameof(HasCoverImage), typeof(bool), typeof(CreatePlaylistWindow),
                new PropertyMetadata(false));

        public bool HasCoverImage
        {
            get => (bool)GetValue(HasCoverImageProperty);
            set => SetValue(HasCoverImageProperty, value);
        }

        private static void OnCoverImagePathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CreatePlaylistWindow window)
            {
                window.HasCoverImage = !string.IsNullOrWhiteSpace(e.NewValue as string);
            }
        }

        public CreatePlaylistWindow()
        {
            InitializeComponent();
            PlaylistNameInput.Focus();
        }

        public CreatePlaylistWindow(string initialName, string initialCoverPath) : this()
        {
            PlaylistNameInput.Text = initialName;
            PlaylistNameInput.SelectionStart = PlaylistNameInput.Text.Length;
            CoverImagePath = initialCoverPath;
            ResultCoverImagePath = initialCoverPath;
            TitleText.Text = "Edit Playlist";
            CreateBtn.Content = "Save";
        }

        private void PlaylistNameInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            CreateBtn.IsEnabled = !string.IsNullOrWhiteSpace(PlaylistNameInput.Text);
        }

        private void PlaylistNameInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && CreateBtn.IsEnabled)
            {
                Create_Click(sender, e);
            }
        }

        private void SelectCover_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Image files (*.png;*.jpeg;*.jpg)|*.png;*.jpeg;*.jpg",
                Title = "Select Playlist Cover Image"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                CoverImagePath = openFileDialog.FileName;
            }
        }

        private void Create_Click(object sender, RoutedEventArgs e)
        {
            ResultPlaylistName = PlaylistNameInput.Text.Trim();

            if (!string.IsNullOrWhiteSpace(CoverImagePath) && File.Exists(CoverImagePath))
            {
                if (CoverImagePath.Contains("Covers", StringComparison.OrdinalIgnoreCase))
                {
                    ResultCoverImagePath = CoverImagePath;
                }
                else
                {
                    try
                    {
                        var appDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NoSignal", "Covers");
                        Directory.CreateDirectory(appDataDir);

                        var extension = Path.GetExtension(CoverImagePath);
                        var uniqueFileName = $"{Guid.NewGuid()}{extension}";
                        var targetPath = Path.Combine(appDataDir, uniqueFileName);

                        File.Copy(CoverImagePath, targetPath, true);
                        ResultCoverImagePath = targetPath;
                    }
                    catch
                    {
                        ResultCoverImagePath = CoverImagePath;
                    }
                }
            }

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
