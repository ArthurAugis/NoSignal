using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using YoutubeExplode;
using YoutubeExplode.Search;
using YoutubeExplode.Videos.Streams;
using NoSignal.Core.Models;

namespace NoSignal.Core.Services
{
    public class MusicDownloader
    {
        private readonly YoutubeClient _youtube;
        private readonly PlaylistManager _playlistManager;

        public MusicDownloader(PlaylistManager playlistManager)
        {
            _youtube = new YoutubeClient();
            _playlistManager = playlistManager;
        }

        public async Task<List<Track>> SearchTracksAsync(string query)
        {
            var results = new List<Track>();
            try
            {
                var searchResults = _youtube.Search.GetResultsAsync(query);
                int count = 0;
                await foreach (var result in searchResults)
                {
                    if (result is VideoSearchResult video)
                    {
                        var track = new Track
                        {
                            Id = video.Id.Value,
                            Title = video.Title,
                            Author = video.Author.ChannelTitle,
                            Duration = video.Duration,
                            ThumbnailUrl = video.Thumbnails.OrderByDescending(t => t.Resolution.Area).FirstOrDefault()?.Url ?? string.Empty
                        };
                        results.Add(track);
                        count++;
                        if (count >= 20)
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Search failed: {ex.Message}");
            }
            return results;
        }

        public async Task<Track> DownloadTrackAsync(Track track, IProgress<double>? progress = null)
        {
            try
            {
                var downloadsDir = _playlistManager.GetDownloadsDirectory();
                var safeTitle = string.Concat(track.Title.Split(Path.GetInvalidFileNameChars()));
                var safeAuthor = string.Concat(track.Author.Split(Path.GetInvalidFileNameChars()));
                var fileName = $"{safeAuthor} - {safeTitle}.mp3";
                var filePath = Path.Combine(downloadsDir, fileName);

                var streamManifest = await _youtube.Videos.Streams.GetManifestAsync(track.Id);
                var streamInfo = streamManifest.GetAudioOnlyStreams().GetWithHighestBitrate();

                if (streamInfo == null)
                {
                    throw new Exception("No audio stream found.");
                }

                var extension = streamInfo.Container.Name;
                fileName = $"{safeAuthor} - {safeTitle}.{extension}";
                filePath = Path.Combine(downloadsDir, fileName);

                if (File.Exists(filePath))
                {
                    track.LocalFilePath = filePath;
                    _playlistManager.AddTrackToLibrary(track);
                    progress?.Report(1.0);
                    return track;
                }

                await _youtube.Videos.Streams.DownloadAsync(streamInfo, filePath, progress);

                track.LocalFilePath = filePath;
                _playlistManager.AddTrackToLibrary(track);
                return track;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Download failed for track {track.Id}: {ex.Message}");
                throw;
            }
        }
    }
}
