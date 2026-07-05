using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using NoSignal.Core.Models;
using NoSignal.Core.Services;
using NoSignal.Wpf.Services;
using System.Net.Http;
using System.Text.Json;
using System.IO;

namespace NoSignal.Wpf.ViewModels
{
    public class MainWindowViewModel : ViewModelBase
    {
        private readonly PlaylistManager _playlistManager;
        private readonly MusicDownloader _downloader;
        private readonly AudioPlayer _player;
        private readonly SyncService _syncService;

        public SyncService SyncService => _syncService;
        public string LocalIPAddress => _syncService.GetLocalIPAddress();

        private ObservableCollection<DiscoveredDevice> _discoveredDevices = new();
        public ObservableCollection<DiscoveredDevice> DiscoveredDevices
        {
            get => _discoveredDevices;
            set => SetProperty(ref _discoveredDevices, value);
        }

        private bool _hasDiscoveredDevices;
        public bool HasDiscoveredDevices
        {
            get => _hasDiscoveredDevices;
            set => SetProperty(ref _hasDiscoveredDevices, value);
        }

        private bool _isScanningForDevices;
        public bool IsScanningForDevices
        {
            get => _isScanningForDevices;
            set => SetProperty(ref _isScanningForDevices, value);
        }

        private bool _isSyncing;
        public bool IsSyncing
        {
            get => _isSyncing;
            set => SetProperty(ref _isSyncing, value);
        }

        private double _syncProgress;
        public double SyncProgress
        {
            get => _syncProgress;
            set => SetProperty(ref _syncProgress, value);
        }

        private string _syncStatus = "Ready";
        public string SyncStatus
        {
            get => _syncStatus;
            set => SetProperty(ref _syncStatus, value);
        }

        private string _activeView = "Library";
        public string ActiveView
        {
            get => _activeView;
            set
            {
                if (SetProperty(ref _activeView, value))
                {
                    if (value == "Library")
                    {
                        SelectedPlaylist = null;
                    }
                }
            }
        }

        private bool _isNarrowMode;
        public bool IsNarrowMode
        {
            get => _isNarrowMode;
            set => SetProperty(ref _isNarrowMode, value);
        }

        private string _searchQuery = string.Empty;
        public string SearchQuery
        {
            get => _searchQuery;
            set
            {
                if (SetProperty(ref _searchQuery, value))
                {
                    TriggerSearchDebounce();
                }
            }
        }

        private string _playlistSearchQuery = string.Empty;
        public string PlaylistSearchQuery
        {
            get => _playlistSearchQuery;
            set
            {
                if (SetProperty(ref _playlistSearchQuery, value))
                {
                    FilterPlaylists();
                }
            }
        }

        private string _localTrackSearchQuery = string.Empty;
        public string LocalTrackSearchQuery
        {
            get => _localTrackSearchQuery;
            set
            {
                if (SetProperty(ref _localTrackSearchQuery, value))
                {
                    FilterLibrary();
                }
            }
        }

        private string _playlistTrackSearchQuery = string.Empty;
        public string PlaylistTrackSearchQuery
        {
            get => _playlistTrackSearchQuery;
            set
            {
                if (SetProperty(ref _playlistTrackSearchQuery, value))
                {
                    FilterPlaylistTracks();
                }
            }
        }

        private System.Windows.Threading.DispatcherTimer? _debounceTimer;
        private void TriggerSearchDebounce()
        {
            if (_debounceTimer == null)
            {
                _debounceTimer = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(450)
                };
                _debounceTimer.Tick += async (s, e) =>
                {
                    _debounceTimer.Stop();
                    if (!string.IsNullOrWhiteSpace(SearchQuery))
                    {
                        ActiveView = "Search";
                        await SearchAsync();
                    }
                    else
                    {
                        ActiveView = "Library";
                        SearchResults.Clear();
                    }
                };
            }

            _debounceTimer.Stop();
            _debounceTimer.Start();
        }

        private bool _isSearching;
        public bool IsSearching
        {
            get => _isSearching;
            set => SetProperty(ref _isSearching, value);
        }

        public ObservableCollection<TrackItemViewModel> SearchResults { get; } = new();

        private List<Playlist> _allPlaylists = new();
        private List<Track> _allLibraryTracks = new();
        private List<Track> _allPlaylistTracks = new();

        public ObservableCollection<Track> LibraryTracks { get; } = new();
        public ObservableCollection<Playlist> Playlists { get; } = new();

        private Playlist? _selectedPlaylist;
        public Playlist? SelectedPlaylist
        {
            get => _selectedPlaylist;
            set
            {
                if (SetProperty(ref _selectedPlaylist, value))
                {
                    LoadPlaylistTracks();
                    if (value != null)
                    {
                        ActiveView = "Playlist";
                    }
                }
            }
        }

        public ObservableCollection<Track> PlaylistTracks { get; } = new();

        private string _newPlaylistName = string.Empty;
        public string NewPlaylistName
        {
            get => _newPlaylistName;
            set => SetProperty(ref _newPlaylistName, value);
        }

        private Track? _currentTrack;
        public Track? CurrentTrack
        {
            get => _currentTrack;
            set
            {
                if (SetProperty(ref _currentTrack, value))
                {
                    OnPropertyChanged(nameof(HasCurrentTrack));
                }
            }
        }

        public bool HasCurrentTrack => CurrentTrack != null;

        private bool _isPlaying;
        public bool IsPlaying
        {
            get => _isPlaying;
            set => SetProperty(ref _isPlaying, value);
        }

        private TimeSpan _currentTime;
        public TimeSpan CurrentTime
        {
            get => _currentTime;
            set
            {
                if (SetProperty(ref _currentTime, value))
                {
                    OnPropertyChanged(nameof(CurrentPositionSeconds));
                    OnPropertyChanged(nameof(FormattedCurrentTime));
                }
            }
        }

        private TimeSpan _totalTime;
        public TimeSpan TotalTime
        {
            get => _totalTime;
            set
            {
                if (SetProperty(ref _totalTime, value))
                {
                    OnPropertyChanged(nameof(TotalPositionSeconds));
                    OnPropertyChanged(nameof(FormattedTotalTime));
                }
            }
        }

        public double CurrentPositionSeconds
        {
            get => CurrentTime.TotalSeconds;
            set
            {
                if (Math.Abs(_player.Position.TotalSeconds - value) > 1.0)
                {
                    _player.Position = TimeSpan.FromSeconds(value);
                }
            }
        }

        public double TotalPositionSeconds => TotalTime.TotalSeconds;

        public string FormattedCurrentTime => CurrentTime.ToString(@"m\:ss");
        public string FormattedTotalTime => TotalTime.ToString(@"m\:ss");

        private bool _isShuffle;
        public bool IsShuffle
        {
            get => _isShuffle;
            set
            {
                if (SetProperty(ref _isShuffle, value))
                {
                    ApplyShuffle();
                }
            }
        }

        private bool _isRepeat;
        public bool IsRepeat
        {
            get => _isRepeat;
            set => SetProperty(ref _isRepeat, value);
        }

        private bool _isFullscreen;
        public bool IsFullscreen
        {
            get => _isFullscreen;
            set => SetProperty(ref _isFullscreen, value);
        }

        private bool _isWindowFullscreen;
        public bool IsWindowFullscreen
        {
            get => _isWindowFullscreen;
            set => SetProperty(ref _isWindowFullscreen, value);
        }

        private string? _currentPlaylistId;
        private string? _currentPlaylistTitle;
        private string? _currentPlaylistCoverUrl;

        private string _lyrics = string.Empty;
        public string Lyrics
        {
            get => _lyrics;
            set => SetProperty(ref _lyrics, value);
        }

        public double Volume
        {
            get => _player.Volume * 100;
            set
            {
                _player.Volume = (float)(value / 100.0);
                _playlistManager.SaveVolume(value);
                OnPropertyChanged();
            }
        }

        private List<Track> _playQueue = new();
        private List<Track> _originalPlayQueue = new();
        private int _playQueueIndex = -1;

        private bool _isBatchDownloading;
        public bool IsBatchDownloading
        {
            get => _isBatchDownloading;
            set => SetProperty(ref _isBatchDownloading, value);
        }

        private string _batchStatus = string.Empty;
        public string BatchStatus
        {
            get => _batchStatus;
            set => SetProperty(ref _batchStatus, value);
        }

        public bool CanDownloadAll => SearchResults.Count > 0 && SearchResults.Any(r => !r.IsDownloaded && !r.IsPlaylist);

        public ICommand DownloadAllCommand { get; }
        public ICommand SearchCommand { get; }
        public ICommand PlayTrackCommand { get; }
        public ICommand PlayPauseCommand { get; }
        public ICommand NextCommand { get; }
        public ICommand PreviousCommand { get; }
        public ICommand NavigateCommand { get; }
        public ICommand CreatePlaylistCommand { get; }
        public ICommand DeletePlaylistCommand { get; }
        public ICommand AddTrackToPlaylistCommand { get; }
        public ICommand RemoveTrackFromPlaylistCommand { get; }
        public ICommand DeleteTrackCommand { get; }
        public ICommand EditPlaylistCommand { get; }
        public ICommand ToggleShuffleCommand { get; }
        public ICommand ToggleRepeatCommand { get; }
        public ICommand ToggleMuteCommand { get; }
        public ICommand ToggleFullscreenCommand { get; }
        public ICommand ExitFullscreenCommand { get; }
        public ICommand ToggleWindowFullscreenCommand { get; }
        public ICommand ExitWindowFullscreenCommand { get; }
        public ICommand ScanDevicesCommand { get; }
        public ICommand StartSyncCommand { get; }

        public MainWindowViewModel()
        {
            _playlistManager = new PlaylistManager();
            _downloader = new MusicDownloader(_playlistManager);
            _player = new AudioPlayer();
            _syncService = new SyncService(_playlistManager);
            _syncService.StartServer();

            Volume = _playlistManager.GetVolume();

            _player.PositionChanged += pos => CurrentTime = pos;
            _player.PlaybackFinished += PlayNext;

            SearchCommand = new RelayCommand(async _ => await SearchAsync(), _ => !string.IsNullOrWhiteSpace(SearchQuery));
            DownloadAllCommand = new RelayCommand(async _ => await DownloadAllAsync(), _ => CanDownloadAll && !IsBatchDownloading);
            PlayTrackCommand = new RelayCommand(PlayTrack);
            PlayPauseCommand = new RelayCommand(_ => TogglePlayPause(), _ => HasCurrentTrack);
            NextCommand = new RelayCommand(_ => PlayNext(), _ => _playQueue.Count > 0);
            PreviousCommand = new RelayCommand(_ => PlayPrevious(), _ => _playQueue.Count > 0);
            NavigateCommand = new RelayCommand(view => ActiveView = view?.ToString() ?? "Library");
            CreatePlaylistCommand = new RelayCommand(_ => CreatePlaylist());
            DeletePlaylistCommand = new RelayCommand(p => DeletePlaylist((Playlist)p!));
            AddTrackToPlaylistCommand = new RelayCommand(p => AddTrackToPlaylist((Track)p!));
            RemoveTrackFromPlaylistCommand = new RelayCommand(t => RemoveTrackFromPlaylist((Track)t!));
            DeleteTrackCommand = new RelayCommand(t => DeleteTrack((Track)t!));
            EditPlaylistCommand = new RelayCommand(_ => EditPlaylist());
            ToggleShuffleCommand = new RelayCommand(_ => IsShuffle = !IsShuffle);
            ToggleRepeatCommand = new RelayCommand(_ => IsRepeat = !IsRepeat);
            ToggleMuteCommand = new RelayCommand(_ => ToggleMute());
            ToggleFullscreenCommand = new RelayCommand(_ => IsFullscreen = !IsFullscreen);
            ExitFullscreenCommand = new RelayCommand(_ => IsFullscreen = false);
            ToggleWindowFullscreenCommand = new RelayCommand(_ => IsWindowFullscreen = !IsWindowFullscreen);
            ExitWindowFullscreenCommand = new RelayCommand(_ => { IsWindowFullscreen = false; IsFullscreen = false; });
            ScanDevicesCommand = new RelayCommand(async _ => await ScanDevicesAsync());
            StartSyncCommand = new RelayCommand(async d => await StartSyncAsync((DiscoveredDevice)d!));

            LoadLibrary();
            LoadPlaylists();
        }

        private void LoadLibrary()
        {
            _allLibraryTracks = _playlistManager.GetLibrary();
            FilterLibrary();
        }

        private void FilterLibrary()
        {
            LibraryTracks.Clear();
            var query = LocalTrackSearchQuery.Trim();
            foreach (var track in _allLibraryTracks)
            {
                if (string.IsNullOrEmpty(query) ||
                    track.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    track.Author.Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    LibraryTracks.Add(track);
                }
            }
        }

        private void LoadPlaylists()
        {
            _allPlaylists = _playlistManager.GetPlaylists();
            FilterPlaylists();
        }

        private void FilterPlaylists()
        {
            Playlists.Clear();
            var query = PlaylistSearchQuery.Trim();
            foreach (var playlist in _allPlaylists)
            {
                if (string.IsNullOrEmpty(query) ||
                    playlist.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    Playlists.Add(playlist);
                }
            }
        }

        private void LoadPlaylistTracks()
        {
            _allPlaylistTracks.Clear();
            PlaylistTrackSearchQuery = string.Empty;

            if (SelectedPlaylist != null)
            {
                var library = _playlistManager.GetLibrary();
                foreach (var trackId in SelectedPlaylist.TrackIds)
                {
                    var track = library.FirstOrDefault(t => t.Id == trackId);
                    if (track != null)
                    {
                        _allPlaylistTracks.Add(track);
                    }
                }
            }
            FilterPlaylistTracks();
        }

        private void FilterPlaylistTracks()
        {
            PlaylistTracks.Clear();
            var query = PlaylistTrackSearchQuery.Trim();
            foreach (var track in _allPlaylistTracks)
            {
                if (string.IsNullOrEmpty(query) ||
                    track.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    track.Author.Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    PlaylistTracks.Add(track);
                }
            }
        }

        private async Task SearchAsync()
        {
            if (IsSearching) return;
            IsSearching = true;
            ActiveView = "Search";
            SearchResults.Clear();

            try
            {
                var playlistId = YoutubeExplode.Playlists.PlaylistId.TryParse(SearchQuery);
                if (playlistId != null)
                {
                    try
                    {
                        var youtube = new YoutubeExplode.YoutubeClient();
                        var playlist = await youtube.Playlists.GetAsync(playlistId.Value);
                        _currentPlaylistId = playlistId.Value;
                        _currentPlaylistTitle = playlist.Title;
                        _currentPlaylistCoverUrl = playlist.Thumbnails.OrderByDescending(t => t.Resolution.Area).FirstOrDefault()?.Url ?? string.Empty;
                    }
                    catch
                    {
                        _currentPlaylistId = null;
                        _currentPlaylistTitle = null;
                        _currentPlaylistCoverUrl = null;
                    }
                }
                else
                {
                    _currentPlaylistId = null;
                    _currentPlaylistTitle = null;
                    _currentPlaylistCoverUrl = null;
                }

                var results = await _downloader.SearchTracksAsync(SearchQuery);
                var library = _playlistManager.GetLibrary();

                foreach (var res in results)
                {
                    var existing = library.FirstOrDefault(t => t.Id == res.Id);
                    var trackToUse = existing ?? res;

                    SearchResults.Add(new TrackItemViewModel(trackToUse, _downloader, OnDownloadComplete, OnLoadPlaylist));
                }
                OnPropertyChanged(nameof(CanDownloadAll));
            }
            finally
            {
                IsSearching = false;
            }
        }

        private void OnLoadPlaylist(string playlistId)
        {
            SearchQuery = "https://www.youtube.com/playlist?list=" + playlistId;
            if (_debounceTimer != null)
            {
                _debounceTimer.Stop();
            }
            _ = SearchAsync();
        }

        private async Task DownloadAllAsync()
        {
            if (IsBatchDownloading || !CanDownloadAll) return;
            IsBatchDownloading = true;

            try
            {
                var tracksToDownload = SearchResults.Where(r => !r.IsDownloaded && !r.IsPlaylist).ToList();
                int total = tracksToDownload.Count;
                int current = 0;

                Playlist? localPlaylist = null;
                if (!string.IsNullOrEmpty(_currentPlaylistId) && !string.IsNullOrEmpty(_currentPlaylistTitle))
                {
                    string localCoverPath = string.Empty;
                    if (!string.IsNullOrEmpty(_currentPlaylistCoverUrl))
                    {
                        localCoverPath = await DownloadPlaylistCoverAsync(_currentPlaylistCoverUrl, _currentPlaylistId);
                    }
                    localPlaylist = _playlistManager.CreatePlaylist(_currentPlaylistTitle, string.Empty, localCoverPath);
                }

                foreach (var vm in tracksToDownload)
                {
                    current++;
                    BatchStatus = $"Downloading {current} of {total}...";
                    try
                    {
                        await vm.DownloadAsync();
                        if (localPlaylist != null)
                        {
                            _playlistManager.AddTrackToPlaylist(localPlaylist.Id, vm.Track.Id);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Batch download error for track {vm.Track.Id}: {ex.Message}");
                    }
                }

                if (localPlaylist != null)
                {
                    LoadPlaylists();
                }
            }
            finally
            {
                IsBatchDownloading = false;
                BatchStatus = string.Empty;
                OnPropertyChanged(nameof(CanDownloadAll));
            }
        }

        private async Task<string> DownloadPlaylistCoverAsync(string url, string playlistId)
        {
            try
            {
                using var client = new HttpClient();
                var bytes = await client.GetByteArrayAsync(url);
                var coversDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NoSignal", "Covers");
                Directory.CreateDirectory(coversDir);
                var targetPath = Path.Combine(coversDir, $"playlist_{playlistId}.jpg");
                await File.WriteAllBytesAsync(targetPath, bytes);
                return targetPath;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to download cover image: {ex.Message}");
                return string.Empty;
            }
        }

        private void OnDownloadComplete(TrackItemViewModel trackVm)
        {
            LoadLibrary();
            LoadPlaylistTracks();
            OnPropertyChanged(nameof(CanDownloadAll));
        }

        private void PlayTrack(object? parameter)
        {
            Track? track = null;

            if (parameter is Track t)
            {
                track = t;
            }
            else if (parameter is TrackItemViewModel vm)
            {
                track = vm.Track;
            }

            if (track == null) return;

            if (!track.IsDownloaded)
            {
                System.Windows.MessageBox.Show("Please download this track first to play it.", "Track Not Downloaded", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                return;
            }

            if (CurrentTrack?.Id == track.Id)
            {
                if (IsPlaying)
                {
                    _player.Pause();
                    IsPlaying = false;
                }
                else
                {
                    _player.Resume();
                    IsPlaying = true;
                }
                return;
            }

            DetermineQueue(track);

            CurrentTrack = track;
            _player.Play(track.LocalFilePath);
            TotalTime = _player.Duration;
            IsPlaying = true;
            _ = FetchLyricsAsync(track.Id);
        }

        private void ApplyShuffle()
        {
            if (IsShuffle)
            {
                var current = CurrentTrack;
                var list = _originalPlayQueue.ToList();
                if (current != null)
                {
                    list.Remove(current);
                }

                var rng = new Random();
                int n = list.Count;
                while (n > 1)
                {
                    n--;
                    int k = rng.Next(n + 1);
                    var value = list[k];
                    list[k] = list[n];
                    list[n] = value;
                }

                if (current != null)
                {
                    list.Insert(0, current);
                }

                _playQueue = list;
                _playQueueIndex = 0;
            }
            else
            {
                _playQueue = _originalPlayQueue.ToList();
                if (CurrentTrack != null)
                {
                    _playQueueIndex = _playQueue.FindIndex(t => t.Id == CurrentTrack.Id);
                }
            }
        }

        private void DetermineQueue(Track activeTrack)
        {
            _originalPlayQueue.Clear();
            if (ActiveView == "Library")
            {
                _originalPlayQueue = LibraryTracks.ToList();
            }
            else if (ActiveView == "Playlist" && SelectedPlaylist != null)
            {
                _originalPlayQueue = PlaylistTracks.ToList();
            }
            else
            {
                _originalPlayQueue = new List<Track> { activeTrack };
            }

            if (IsShuffle)
            {
                ApplyShuffle();
            }
            else
            {
                _playQueue = _originalPlayQueue.ToList();
                _playQueueIndex = _playQueue.FindIndex(t => t.Id == activeTrack.Id);
            }
        }

        private void TogglePlayPause()
        {
            if (IsPlaying)
            {
                _player.Pause();
                IsPlaying = false;
            }
            else
            {
                _player.Resume();
                IsPlaying = true;
            }
        }

        private double _previousVolume = 50;
        private void ToggleMute()
        {
            if (Volume > 0)
            {
                _previousVolume = Volume;
                Volume = 0;
            }
            else
            {
                Volume = _previousVolume > 0 ? _previousVolume : 50;
            }
        }

        private void PlayNext()
        {
            if (_playQueue.Count == 0) return;

            _playQueueIndex++;
            if (_playQueueIndex >= _playQueue.Count)
            {
                if (IsRepeat)
                {
                    _playQueueIndex = 0;
                }
                else
                {
                    _playQueueIndex = _playQueue.Count - 1;
                    IsPlaying = false;
                    _player.Stop();
                    return;
                }
            }

            var nextTrack = _playQueue[_playQueueIndex];
            if (nextTrack.IsDownloaded)
            {
                CurrentTrack = nextTrack;
                _player.Play(nextTrack.LocalFilePath);
                TotalTime = _player.Duration;
                IsPlaying = true;
                _ = FetchLyricsAsync(nextTrack.Id);
            }
            else
            {
                PlayNext();
            }
        }

        private void PlayPrevious()
        {
            if (_playQueue.Count == 0) return;

            _playQueueIndex--;
            if (_playQueueIndex < 0)
            {
                if (IsRepeat)
                {
                    _playQueueIndex = _playQueue.Count - 1;
                }
                else
                {
                    _playQueueIndex = 0;
                    return;
                }
            }

            var prevTrack = _playQueue[_playQueueIndex];
            if (prevTrack.IsDownloaded)
            {
                CurrentTrack = prevTrack;
                _player.Play(prevTrack.LocalFilePath);
                TotalTime = _player.Duration;
                IsPlaying = true;
                _ = FetchLyricsAsync(prevTrack.Id);
            }
            else
            {
                PlayPrevious();
            }
        }

        private async Task FetchLyricsAsync(string trackId)
        {
            Lyrics = "Loading subtitles...";
            try
            {
                var youtube = new YoutubeExplode.YoutubeClient();
                var trackManifest = await youtube.Videos.ClosedCaptions.GetManifestAsync(trackId);
                var trackInfo = trackManifest.Tracks.FirstOrDefault(t => t.Language.Code == "en")
                                ?? trackManifest.Tracks.FirstOrDefault(t => t.Language.Code == "fr")
                                ?? trackManifest.Tracks.FirstOrDefault();

                if (trackInfo != null)
                {
                    var track = await youtube.Videos.ClosedCaptions.GetAsync(trackInfo);
                    var lines = track.Captions
                                     .Select(c => c.Text)
                                     .Where(t => !string.IsNullOrWhiteSpace(t))
                                     .ToList();
                    
                    if (lines.Count > 0)
                    {
                        Lyrics = string.Join("\n", lines);
                    }
                    else
                    {
                        Lyrics = "Subtitles are empty.";
                    }
                }
                else
                {
                    Lyrics = "No subtitles found for this track.";
                }
            }
            catch
            {
                Lyrics = "Subtitles not available for this track.";
            }
        }

        private void CreatePlaylist()
        {
            var activeWindow = System.Windows.Application.Current.Windows.OfType<System.Windows.Window>().FirstOrDefault(w => w.IsActive) 
                                ?? System.Windows.Application.Current.MainWindow;
            
            var dialog = new CreatePlaylistWindow { Owner = activeWindow };
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.ResultPlaylistName))
            {
                _playlistManager.CreatePlaylist(dialog.ResultPlaylistName, string.Empty, dialog.ResultCoverImagePath);
                LoadPlaylists();
            }
        }

        private void DeletePlaylist(Playlist playlist)
        {
            System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                _playlistManager.DeletePlaylist(playlist.Id);
                if (SelectedPlaylist?.Id == playlist.Id)
                {
                    SelectedPlaylist = null;
                    ActiveView = "Library";
                }
                LoadPlaylists();
            }), System.Windows.Threading.DispatcherPriority.Background);
        }

        private void AddTrackToPlaylist(Track track)
        {
            if (track == null) return;

            var playlists = _playlistManager.GetPlaylists();
            if (playlists.Count == 0)
            {
                System.Windows.MessageBox.Show("Please create a playlist first.", "No Playlists", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                return;
            }

            var picker = new PlaylistPickerWindow(playlists);
            if (picker.ShowDialog() == true && picker.SelectedPlaylist != null)
            {
                _playlistManager.AddTrackToPlaylist(picker.SelectedPlaylist.Id, track.Id);
                
                bool isViewingSelected = SelectedPlaylist?.Id == picker.SelectedPlaylist.Id;
                
                LoadPlaylists();
                
                if (isViewingSelected)
                {
                    SelectedPlaylist = Playlists.FirstOrDefault(p => p.Id == picker.SelectedPlaylist.Id);
                }
            }
        }

        private void RemoveTrackFromPlaylist(Track track)
        {
            if (track == null || SelectedPlaylist == null) return;

            System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                _playlistManager.RemoveTrackFromPlaylist(SelectedPlaylist.Id, track.Id);
                LoadPlaylistTracks();
            }), System.Windows.Threading.DispatcherPriority.Background);
        }

        private void DeleteTrack(Track track)
        {
            if (track == null) return;

            System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (CurrentTrack?.Id == track.Id)
                {
                    _player.Stop();
                    CurrentTrack = null;
                    IsPlaying = false;
                }

                if (System.IO.File.Exists(track.LocalFilePath))
                {
                    try
                    {
                        System.IO.File.Delete(track.LocalFilePath);
                    }
                    catch (Exception ex)
                    {
                        System.Windows.MessageBox.Show($"Failed to delete file: {ex.Message}");
                    }
                }

                var library = _playlistManager.GetLibrary();
                var existing = library.Find(t => t.Id == track.Id);
                if (existing != null)
                {
                    library.Remove(existing);
                    _playlistManager.SaveLibrary(library);
                }

                var playlists = _playlistManager.GetPlaylists();
                bool modified = false;
                foreach (var p in playlists)
                {
                    if (p.TrackIds.Contains(track.Id))
                    {
                        p.TrackIds.Remove(track.Id);
                        modified = true;
                    }
                }
                if (modified)
                {
                    _playlistManager.SavePlaylists(playlists);
                }

                LoadLibrary();
                LoadPlaylists();
                LoadPlaylistTracks();
            }), System.Windows.Threading.DispatcherPriority.Background);
        }

        private void EditPlaylist()
        {
            if (SelectedPlaylist == null) return;

            var activeWindow = System.Windows.Application.Current.Windows.OfType<System.Windows.Window>().FirstOrDefault(w => w.IsActive) 
                                ?? System.Windows.Application.Current.MainWindow;

            var dialog = new CreatePlaylistWindow(SelectedPlaylist.Name, SelectedPlaylist.CoverImagePath) { Owner = activeWindow };
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.ResultPlaylistName))
            {
                var playlists = _playlistManager.GetPlaylists();
                var existing = playlists.Find(p => p.Id == SelectedPlaylist.Id);
                if (existing != null)
                {
                    existing.Name = dialog.ResultPlaylistName;
                    existing.CoverImagePath = dialog.ResultCoverImagePath;
                    _playlistManager.SavePlaylists(playlists);

                    SelectedPlaylist.Name = dialog.ResultPlaylistName;
                    SelectedPlaylist.CoverImagePath = dialog.ResultCoverImagePath;

                    OnPropertyChanged(nameof(SelectedPlaylist));
                    LoadPlaylists();
                }
            }
        }

        private async Task ScanDevicesAsync()
        {
            IsScanningForDevices = true;
            DiscoveredDevices.Clear();
            var devices = await _syncService.DiscoverDevicesAsync();
            foreach (var d in devices)
            {
                DiscoveredDevices.Add(d);
            }
            HasDiscoveredDevices = DiscoveredDevices.Count > 0;
            IsScanningForDevices = false;
        }

        private async Task StartSyncAsync(DiscoveredDevice device)
        {
            IsSyncing = true;
            SyncProgress = 0;
            SyncStatus = "Connecting...";

            bool success = await _syncService.TriggerSyncAsync(device.IPAddress, (progress, status) =>
            {
                SyncProgress = progress;
                SyncStatus = status;
            });

            if (success)
            {
                LoadLibrary();
                LoadPlaylists();
            }
            IsSyncing = false;
        }
    }
}
