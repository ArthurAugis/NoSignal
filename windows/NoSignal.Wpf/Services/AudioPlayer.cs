using System;
using System.Windows.Threading;
using NAudio.Wave;

namespace NoSignal.Wpf.Services
{
    public class AudioPlayer : IDisposable
    {
        private WaveOutEvent? _outputDevice;
        private AudioFileReader? _audioFile;
        private readonly DispatcherTimer _positionTimer;

        public event Action? PlaybackFinished;
        public event Action<TimeSpan>? PositionChanged;

        public bool IsPlaying => _outputDevice?.PlaybackState == PlaybackState.Playing;

        public TimeSpan Duration => _audioFile?.TotalTime ?? TimeSpan.Zero;

        public TimeSpan Position
        {
            get => _audioFile?.CurrentTime ?? TimeSpan.Zero;
            set
            {
                if (_audioFile != null)
                {
                    _audioFile.CurrentTime = value;
                    PositionChanged?.Invoke(value);
                }
            }
        }

        private float _volume = 0.5f;
        public float Volume
        {
            get => _volume;
            set
            {
                _volume = Math.Clamp(value, 0f, 1f);
                if (_audioFile != null)
                {
                    _audioFile.Volume = _volume;
                }
            }
        }

        public AudioPlayer()
        {
            _positionTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(200)
            };
            _positionTimer.Tick += PositionTimer_Tick;
        }

        private void PositionTimer_Tick(object? sender, EventArgs e)
        {
            if (IsPlaying)
            {
                PositionChanged?.Invoke(Position);
            }
        }

        public void Play(string filePath)
        {
            Stop();

            try
            {
                _audioFile = new AudioFileReader(filePath)
                {
                    Volume = _volume
                };

                _outputDevice = new WaveOutEvent();
                _outputDevice.PlaybackStopped += OnPlaybackStopped;
                _outputDevice.Init(_audioFile);
                _outputDevice.Play();
                _positionTimer.Start();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error playing file: {ex.Message}");
                CleanUp();
            }
        }

        public void Pause()
        {
            if (_outputDevice != null && _outputDevice.PlaybackState == PlaybackState.Playing)
            {
                _outputDevice.Pause();
                _positionTimer.Stop();
            }
        }

        public void Resume()
        {
            if (_outputDevice != null && _outputDevice.PlaybackState == PlaybackState.Paused)
            {
                _outputDevice.Play();
                _positionTimer.Start();
            }
        }

        public void Stop()
        {
            _positionTimer.Stop();
            _outputDevice?.Stop();
            CleanUp();
        }

        private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
        {
            if (_audioFile != null && _audioFile.Position >= _audioFile.Length)
            {
                PlaybackFinished?.Invoke();
            }
        }

        private void CleanUp()
        {
            _outputDevice?.Dispose();
            _outputDevice = null;
            _audioFile?.Dispose();
            _audioFile = null;
        }

        public void Dispose()
        {
            Stop();
            GC.SuppressFinalize(this);
        }
    }
}
