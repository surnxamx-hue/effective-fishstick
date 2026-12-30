using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace NOVA.RobloxFusion.Models
{
    public class AppSettings : INotifyPropertyChanged
    {
        private bool _startWithWindows;
        private bool _minimizeToTray = true;
        private bool _closeToTray;
        private string _theme = "Dark";
        private string _language = "th-TH";
        private double _windowWidth = 1280;
        private double _windowHeight = 800;
        private bool _autoBackup = true;
        private int _autoBackupIntervalHours = 24;
        private int _refreshIntervalSeconds = 5;
        private string _loggingLevel = "Info";
        private string? _robloxInstallPath;
        private bool _confirmBeforeLaunch = true;
        private bool _checkForUpdates = true;
        private int _maxHistoryEntries = 200;

        // Graphics (stored preference only; does not inject into Roblox client)
        private int _graphicsQuality = 5;
        private string _preferredFps = "60";
        private bool _vsyncEnabled = true;
        private string _displayMode = "Windowed";
        private double _uiScale = 1.0;
        private bool _enableAnimations = true;
        private bool _showFpsOverlay;
        private string _renderPriority = "Balanced";

        public bool StartWithWindows { get => _startWithWindows; set { _startWithWindows = value; OnPropertyChanged(); } }
        public bool MinimizeToTray { get => _minimizeToTray; set { _minimizeToTray = value; OnPropertyChanged(); } }
        public bool CloseToTray { get => _closeToTray; set { _closeToTray = value; OnPropertyChanged(); } }
        public string Theme { get => _theme; set { _theme = value; OnPropertyChanged(); } }
        public string Language { get => _language; set { _language = value; OnPropertyChanged(); } }
        public double WindowWidth { get => _windowWidth; set { _windowWidth = value; OnPropertyChanged(); } }
        public double WindowHeight { get => _windowHeight; set { _windowHeight = value; OnPropertyChanged(); } }
        public bool AutoBackup { get => _autoBackup; set { _autoBackup = value; OnPropertyChanged(); } }
        public int AutoBackupIntervalHours { get => _autoBackupIntervalHours; set { _autoBackupIntervalHours = value; OnPropertyChanged(); } }
        public int RefreshIntervalSeconds { get => _refreshIntervalSeconds; set { _refreshIntervalSeconds = value; OnPropertyChanged(); } }
        public string LoggingLevel { get => _loggingLevel; set { _loggingLevel = value; OnPropertyChanged(); } }
        public string? RobloxInstallPath { get => _robloxInstallPath; set { _robloxInstallPath = value; OnPropertyChanged(); } }
        public bool ConfirmBeforeLaunch { get => _confirmBeforeLaunch; set { _confirmBeforeLaunch = value; OnPropertyChanged(); } }
        public bool CheckForUpdates { get => _checkForUpdates; set { _checkForUpdates = value; OnPropertyChanged(); } }
        public int MaxHistoryEntries { get => _maxHistoryEntries; set { _maxHistoryEntries = value; OnPropertyChanged(); } }

        public int GraphicsQuality
        {
            get => _graphicsQuality;
            set
            {
                var v = value < 1 ? 1 : (value > 10 ? 10 : value);
                if (_graphicsQuality == v) return;
                _graphicsQuality = v;
                OnPropertyChanged();
            }
        }

        public string PreferredFps { get => _preferredFps; set { _preferredFps = value ?? "60"; OnPropertyChanged(); } }
        public bool VsyncEnabled { get => _vsyncEnabled; set { _vsyncEnabled = value; OnPropertyChanged(); } }
        public string DisplayMode { get => _displayMode; set { _displayMode = value ?? "Windowed"; OnPropertyChanged(); } }

        public double UiScale
        {
            get => _uiScale;
            set
            {
                var v = value < 0.75 ? 0.75 : (value > 2.0 ? 2.0 : value);
                if (Math.Abs(_uiScale - v) < 0.001) return;
                _uiScale = v;
                OnPropertyChanged();
            }
        }

        public bool EnableAnimations { get => _enableAnimations; set { _enableAnimations = value; OnPropertyChanged(); } }
        public bool ShowFpsOverlay { get => _showFpsOverlay; set { _showFpsOverlay = value; OnPropertyChanged(); } }
        public string RenderPriority { get => _renderPriority; set { _renderPriority = value ?? "Balanced"; OnPropertyChanged(); } }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
