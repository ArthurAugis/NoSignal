using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using NoSignal.Core.Models;

namespace NoSignal.Wpf
{
    public partial class PlaylistPickerWindow : Window
    {
        public Playlist? SelectedPlaylist { get; private set; }

        public PlaylistPickerWindow(IEnumerable<Playlist> playlists)
        {
            InitializeComponent();
            PlaylistsListBox.ItemsSource = playlists;

            MouseDown += PlaylistPickerWindow_MouseDown;
        }

        private void PlaylistPickerWindow_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (PlaylistsListBox.SelectedItem is Playlist selected)
            {
                SelectedPlaylist = selected;
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show("Please select a playlist.", "Selection Required", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
