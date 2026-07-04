using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;

namespace NoSignal.Core.Services
{
    public class SyncService
    {
        private readonly PlaylistManager _playlistManager;
        private TcpListener? _listener;
        private CancellationTokenSource? _cts;
        private readonly int _port = 8085;

        public string DeviceName { get; } = Environment.MachineName;

        public event Action<string>? OnSyncLog;

        public SyncService(PlaylistManager playlistManager)
        {
            _playlistManager = playlistManager;
        }

        public void StartServer()
        {
            try
            {
                _listener = new TcpListener(IPAddress.Any, _port);
                _listener.Start();
                _cts = new CancellationTokenSource();
                Task.Run(() => ListenLoop(_cts.Token));
                OnSyncLog?.Invoke($"Server started on port {_port}.");
            }
            catch (Exception ex)
            {
                OnSyncLog?.Invoke($"Error starting server: {ex.Message}");
            }
        }

        public void StopServer()
        {
            _cts?.Cancel();
            _listener?.Stop();
        }

        private async Task ListenLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var client = await _listener!.AcceptTcpClientAsync(token);
                    _ = Task.Run(() => HandleClientAsync(client), token);
                }
                catch
                {
                    break;
                }
            }
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            using (client)
            using (var stream = client.GetStream())
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                try
                {
                    string? headerLine = await reader.ReadLineAsync();
                    if (string.IsNullOrEmpty(headerLine)) return;

                    var parts = headerLine.Split(' ');
                    if (parts.Length < 2) return;

                    var method = parts[0];
                    var url = parts[1];

                    while (!string.IsNullOrEmpty(await reader.ReadLineAsync())) { }

                    if (method == "GET")
                    {
                        if (url.StartsWith("/handshake"))
                        {
                            var responseJson = $"{{\"DeviceName\": \"{DeviceName}\", \"Port\": {_port}}}";
                            await SendJsonResponse(stream, responseJson);
                        }
                        else if (url.StartsWith("/library"))
                        {
                            var appDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NoSignal");
                            var libraryJson = File.Exists(Path.Combine(appDataDir, "library.json"))
                                ? File.ReadAllText(Path.Combine(appDataDir, "library.json"))
                                : "[]";
                            var playlistsJson = File.Exists(Path.Combine(appDataDir, "playlists.json"))
                                ? File.ReadAllText(Path.Combine(appDataDir, "playlists.json"))
                                : "[]";
                            
                            var responseJson = $"{{\"Library\": {libraryJson}, \"Playlists\": {playlistsJson}}}";
                            await SendJsonResponse(stream, responseJson);
                        }
                        else if (url.StartsWith("/file"))
                        {
                            var uri = new Uri("http://localhost" + url);
                            var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
                            var id = query["id"];
                            if (!string.IsNullOrEmpty(id))
                            {
                                var filePath = Path.Combine(_playlistManager.GetDownloadsDirectory(), $"{id}.mp3");
                                if (File.Exists(filePath))
                                {
                                    await SendFileResponse(stream, filePath);
                                }
                                else
                                {
                                    await Send404Response(stream);
                                }
                            }
                            else
                            {
                                await Send400Response(stream);
                            }
                        }
                        else
                        {
                            await Send404Response(stream);
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error handling client: {ex.Message}");
                }
            }
        }

        private async Task SendJsonResponse(NetworkStream stream, string json)
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            var header = $"HTTP/1.1 200 OK\r\nContent-Type: application/json; charset=utf-8\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n";
            var headerBytes = Encoding.UTF8.GetBytes(header);
            await stream.WriteAsync(headerBytes, 0, headerBytes.Length);
            await stream.WriteAsync(bytes, 0, bytes.Length);
        }

        private async Task SendFileResponse(NetworkStream stream, string filePath)
        {
            var fileBytes = await File.ReadAllBytesAsync(filePath);
            var header = $"HTTP/1.1 200 OK\r\nContent-Type: audio/mpeg\r\nContent-Length: {fileBytes.Length}\r\nConnection: close\r\n\r\n";
            var headerBytes = Encoding.UTF8.GetBytes(header);
            await stream.WriteAsync(headerBytes, 0, headerBytes.Length);
            await stream.WriteAsync(fileBytes, 0, fileBytes.Length);
        }

        private async Task Send404Response(NetworkStream stream)
        {
            var header = "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n";
            var headerBytes = Encoding.UTF8.GetBytes(header);
            await stream.WriteAsync(headerBytes, 0, headerBytes.Length);
        }

        private async Task Send400Response(NetworkStream stream)
        {
            var header = "HTTP/1.1 400 Bad Request\r\nContent-Length: 0\r\nConnection: close\r\n\r\n";
            var headerBytes = Encoding.UTF8.GetBytes(header);
            await stream.WriteAsync(headerBytes, 0, headerBytes.Length);
        }

        public async Task<List<DiscoveredDevice>> DiscoverDevicesAsync()
        {
            var discovered = new List<DiscoveredDevice>();
            var localIp = GetLocalIPAddress();
            if (string.IsNullOrEmpty(localIp)) return discovered;

            var lastDot = localIp.LastIndexOf('.');
            if (lastDot == -1) return discovered;
            var baseSubnet = localIp.Substring(0, lastDot + 1);

            var tasks = new List<Task<DiscoveredDevice?>>();
            for (int i = 1; i <= 254; i++)
            {
                var targetIp = baseSubnet + i;
                if (targetIp == localIp) continue;

                tasks.Add(Task.Run(async () =>
                {
                    try
                    {
                        using (var client = new TcpClient())
                        {
                            var connectTask = client.ConnectAsync(targetIp, _port);
                            var delayTask = Task.Delay(150);
                            var completedTask = await Task.WhenAny(connectTask, delayTask);
                            if (completedTask == connectTask && client.Connected)
                            {
                                using (var stream = client.GetStream())
                                using (var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true })
                                using (var reader = new StreamReader(stream, Encoding.UTF8))
                                {
                                    await writer.WriteLineAsync("GET /handshake HTTP/1.1\r\nHost: local\r\nConnection: close\r\n\r\n");
                                    var responseHeader = await reader.ReadLineAsync();
                                    if (responseHeader != null && responseHeader.Contains("200 OK"))
                                    {
                                        while (!string.IsNullOrEmpty(await reader.ReadLineAsync())) { }
                                        var body = await reader.ReadToEndAsync();
                                        var deviceData = System.Text.Json.JsonSerializer.Deserialize<DiscoveredDevice>(body);
                                        if (deviceData != null)
                                        {
                                            deviceData.IPAddress = targetIp;
                                            return deviceData;
                                        }
                                    }
                                }
                            }
                        }
                    }
                    catch {}
                    return null;
                }));
            }

            var results = await Task.WhenAll(tasks);
            foreach (var r in results)
            {
                if (r != null) discovered.Add(r);
            }
            return discovered;
        }

        public async Task<bool> TriggerSyncAsync(string targetIp, Action<double, string> onProgress)
        {
            try
            {
                onProgress?.Invoke(10, "Connecting to remote device...");
                using (var client = new TcpClient())
                {
                    await client.ConnectAsync(targetIp, _port);
                    onProgress?.Invoke(30, "Downloading remote library database...");
                    
                    using (var stream = client.GetStream())
                    using (var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true })
                    using (var reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        await writer.WriteLineAsync("GET /library HTTP/1.1\r\nHost: local\r\nConnection: close\r\n\r\n");
                        var responseHeader = await reader.ReadLineAsync();
                        if (responseHeader == null || !responseHeader.Contains("200 OK"))
                        {
                            throw new Exception("Invalid response from remote device");
                        }
                        
                        while (!string.IsNullOrEmpty(await reader.ReadLineAsync())) { }
                        var body = await reader.ReadToEndAsync();
                        var payload = System.Text.Json.JsonSerializer.Deserialize<SyncPayload>(body);
                        if (payload == null) throw new Exception("Failed to parse remote database");

                        onProgress?.Invoke(50, "Merging playlists and tracks...");
                        var localLibrary = _playlistManager.GetLibrary();
                        var localPlaylists = _playlistManager.GetPlaylists();

                        var trackMap = new Dictionary<string, Models.Track>();
                        foreach (var track in localLibrary) trackMap[track.Id] = track;
                        foreach (var track in payload.Library)
                        {
                            if (!trackMap.ContainsKey(track.Id))
                            {
                                trackMap[track.Id] = track;
                            }
                        }

                        var mergedLibrary = new List<Models.Track>(trackMap.Values);
                        _playlistManager.SaveLibrary(mergedLibrary);

                        var playlistMap = new Dictionary<string, Models.Playlist>();
                        foreach (var p in localPlaylists) playlistMap[p.Id] = p;
                        foreach (var p in payload.Playlists)
                        {
                            if (!playlistMap.ContainsKey(p.Id))
                            {
                                playlistMap[p.Id] = p;
                            }
                            else
                            {
                                var mergedTrackIds = new HashSet<string>(playlistMap[p.Id].TrackIds);
                                foreach (var tid in p.TrackIds) mergedTrackIds.Add(tid);
                                playlistMap[p.Id].TrackIds = new List<string>(mergedTrackIds);
                            }
                        }
                        _playlistManager.SavePlaylists(new List<Models.Playlist>(playlistMap.Values));

                        onProgress?.Invoke(70, "Checking for missing audio files...");
                        var missingTracks = new List<Models.Track>();
                        foreach (var track in mergedLibrary)
                        {
                            var localFilePath = Path.Combine(_playlistManager.GetDownloadsDirectory(), $"{track.Id}.mp3");
                            if (!File.Exists(localFilePath))
                            {
                                var remoteTrack = payload.Library.Find(t => t.Id == track.Id);
                                if (remoteTrack != null)
                                {
                                    missingTracks.Add(track);
                                }
                            }
                        }

                        int totalToDownload = missingTracks.Count;
                        for (int i = 0; i < totalToDownload; i++)
                        {
                            var track = missingTracks[i];
                            onProgress?.Invoke(70 + (i * 25.0 / totalToDownload), $"Downloading track {i + 1}/{totalToDownload}: {track.Title}...");

                            try
                            {
                                using (var downloadClient = new TcpClient())
                                {
                                    await downloadClient.ConnectAsync(targetIp, _port);
                                    using (var dStream = downloadClient.GetStream())
                                    using (var dWriter = new StreamWriter(dStream, Encoding.UTF8) { AutoFlush = true })
                                    using (var dReader = new StreamReader(dStream, Encoding.UTF8))
                                    {
                                        await dWriter.WriteLineAsync($"GET /file?id={track.Id} HTTP/1.1\r\nHost: local\r\nConnection: close\r\n\r\n");
                                        var dHeader = await dReader.ReadLineAsync();
                                        if (dHeader != null && dHeader.Contains("200 OK"))
                                        {
                                            long contentLength = 0;
                                            string? line;
                                            while (!string.IsNullOrEmpty(line = await dReader.ReadLineAsync()))
                                            {
                                                if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                                                {
                                                    long.TryParse(line.Substring("Content-Length:".Length).Trim(), out contentLength);
                                                }
                                            }

                                            var targetPath = Path.Combine(_playlistManager.GetDownloadsDirectory(), $"{track.Id}.mp3");
                                            using (var fileStream = File.Create(targetPath))
                                            {
                                                await dStream.CopyToAsync(fileStream);
                                            }
                                        }
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"Failed to copy audio for {track.Title}: {ex.Message}");
                            }
                        }
                    }
                }
                onProgress?.Invoke(100, "Synchronization completed successfully!");
                return true;
            }
            catch (Exception ex)
            {
                onProgress?.Invoke(100, $"Sync failed: {ex.Message}");
                return false;
            }
        }

        public string GetLocalIPAddress()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork && !ip.ToString().StartsWith("127."))
                {
                    return ip.ToString();
                }
            }
            return "";
        }
    }

    public class DiscoveredDevice
    {
        public string DeviceName { get; set; } = "";
        public int Port { get; set; }
        public string IPAddress { get; set; } = "";
    }

    public class SyncPayload
    {
        public List<Models.Track> Library { get; set; } = new List<Models.Track>();
        public List<Models.Playlist> Playlists { get; set; } = new List<Models.Playlist>();
    }
}
