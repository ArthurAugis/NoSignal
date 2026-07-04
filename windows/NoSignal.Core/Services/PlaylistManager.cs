using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using NoSignal.Core.Models;

namespace NoSignal.Core.Services
{
    public class PlaylistManager
    {
        private readonly string _appDataDir;
        private readonly string _libraryFilePath;
        private readonly string _playlistsFilePath;
        private readonly string _settingsFilePath;

        public PlaylistManager()
        {
            _appDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NoSignal");
            Directory.CreateDirectory(_appDataDir);
            Directory.CreateDirectory(GetDownloadsDirectory());

            _libraryFilePath = Path.Combine(_appDataDir, "library.json");
            _playlistsFilePath = Path.Combine(_appDataDir, "playlists.json");
            _settingsFilePath = Path.Combine(_appDataDir, "settings.json");
        }

        public string GetDownloadsDirectory()
        {
            return Path.Combine(_appDataDir, "Downloads");
        }

        public List<Track> GetLibrary()
        {
            if (!File.Exists(_libraryFilePath))
                return new List<Track>();

            try
            {
                var json = File.ReadAllText(_libraryFilePath);
                return JsonSerializer.Deserialize<List<Track>>(json) ?? new List<Track>();
            }
            catch
            {
                return new List<Track>();
            }
        }

        public void SaveLibrary(List<Track> tracks)
        {
            try
            {
                var json = JsonSerializer.Serialize(tracks, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_libraryFilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving library: {ex.Message}");
            }
        }

        public void AddTrackToLibrary(Track track)
        {
            var library = GetLibrary();
            var existing = library.Find(t => t.Id == track.Id);
            if (existing != null)
            {
                library.Remove(existing);
            }
            library.Add(track);
            SaveLibrary(library);
        }

        public List<Playlist> GetPlaylists()
        {
            if (!File.Exists(_playlistsFilePath))
                return new List<Playlist>();

            try
            {
                var json = File.ReadAllText(_playlistsFilePath);
                return JsonSerializer.Deserialize<List<Playlist>>(json) ?? new List<Playlist>();
            }
            catch
            {
                return new List<Playlist>();
            }
        }

        public void SavePlaylists(List<Playlist> playlists)
        {
            try
            {
                var json = JsonSerializer.Serialize(playlists, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_playlistsFilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving playlists: {ex.Message}");
            }
        }

        public Playlist CreatePlaylist(string name, string description, string coverImagePath = "")
        {
            var playlists = GetPlaylists();
            var playlist = new Playlist { Name = name, Description = description, CoverImagePath = coverImagePath };
            playlists.Add(playlist);
            SavePlaylists(playlists);
            return playlist;
        }

        public void AddTrackToPlaylist(string playlistId, string trackId)
        {
            var playlists = GetPlaylists();
            var playlist = playlists.Find(p => p.Id == playlistId);
            if (playlist != null && !playlist.TrackIds.Contains(trackId))
            {
                playlist.TrackIds.Add(trackId);
                SavePlaylists(playlists);
            }
        }

        public void RemoveTrackFromPlaylist(string playlistId, string trackId)
        {
            var playlists = GetPlaylists();
            var playlist = playlists.Find(p => p.Id == playlistId);
            if (playlist != null && playlist.TrackIds.Contains(trackId))
            {
                playlist.TrackIds.Remove(trackId);
                SavePlaylists(playlists);
            }
        }

        public void DeletePlaylist(string playlistId)
        {
            var playlists = GetPlaylists();
            var playlist = playlists.Find(p => p.Id == playlistId);
            if (playlist != null)
            {
                playlists.Remove(playlist);
                SavePlaylists(playlists);
            }
        }

        public double GetVolume()
        {
            if (!File.Exists(_settingsFilePath))
                return 50;

            try
            {
                var json = File.ReadAllText(_settingsFilePath);
                var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("Volume", out var volProp))
                {
                    return volProp.GetDouble();
                }
            }
            catch {}
            return 50;
        }

        public void SaveVolume(double volume)
        {
            try
            {
                var settings = new Dictionary<string, double> { { "Volume", volume } };
                var json = JsonSerializer.Serialize(settings);
                File.WriteAllText(_settingsFilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving settings: {ex.Message}");
            }
        }
    }
}
