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

        public ICommand DownloadCommand { get; }

        public TrackItemViewModel(Track track, MusicDownloader downloader, Action<TrackItemViewModel> onDownloadComplete)
        {
            Track = track;
            _downloader = downloader;
            _onDownloadComplete = onDownloadComplete;

            DownloadCommand = new RelayCommand(async _ => await DownloadAsync(), _ => !IsDownloading && !IsDownloaded);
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
