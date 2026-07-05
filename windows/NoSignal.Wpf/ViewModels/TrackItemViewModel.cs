using System;
using System.Threading.Tasks;
using System.Windows.Input;
using NoSignal.Core.Models;
using NoSignal.Core.Services;

namespace NoSignal.Wpf.ViewModels
{
    public class TrackItemViewModel : ViewModelBase
    {
        private readonly MusicDownloader _downloader;
        private readonly Action<TrackItemViewModel> _onDownloadComplete;
        private readonly Action<string>? _onLoadPlaylist;

        public Track Track { get; }

        private double _downloadProgress;
        public double DownloadProgress
        {
            get => _downloadProgress;
            set
            {
                if (SetProperty(ref _downloadProgress, value))
                {
                    OnPropertyChanged(nameof(DownloadProgressPercentage));
                }
            }
        }

        public string DownloadProgressPercentage => $"{Math.Round(DownloadProgress * 100)}%";

        private bool _isDownloading;
        public bool IsDownloading
        {
            get => _isDownloading;
            set => SetProperty(ref _isDownloading, value);
        }

        public bool IsDownloaded => Track.IsDownloaded;
        public bool IsPlaylist => Track.IsPlaylist;

        public ICommand DownloadCommand { get; }
        public ICommand ViewPlaylistCommand { get; }

        public TrackItemViewModel(Track track, MusicDownloader downloader, Action<TrackItemViewModel> onDownloadComplete, Action<string>? onLoadPlaylist = null)
        {
            Track = track;
            _downloader = downloader;
            _onDownloadComplete = onDownloadComplete;
            _onLoadPlaylist = onLoadPlaylist;

            DownloadCommand = new RelayCommand(async _ => await DownloadAsync(), _ => !IsDownloading && !IsDownloaded && !IsPlaylist);
            ViewPlaylistCommand = new RelayCommand(_ => _onLoadPlaylist?.Invoke(Track.Id), _ => IsPlaylist);
        }

        public async Task DownloadAsync()
        {
            if (IsDownloading || IsDownloaded) return;

            IsDownloading = true;
            DownloadProgress = 0;

            try
            {
                var progress = new Progress<double>(p => DownloadProgress = p);
                await _downloader.DownloadTrackAsync(Track, progress);
                OnPropertyChanged(nameof(IsDownloaded));
                _onDownloadComplete(this);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Failed to download track: {ex.Message}", "Download Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
            finally
            {
                IsDownloading = false;
            }
        }
    }
}
