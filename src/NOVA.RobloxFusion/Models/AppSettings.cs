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
        private int _maxHistoryEntries = 200;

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
        public int MaxHistoryEntries { get => _maxHistoryEntries; set { _maxHistoryEntries = value; OnPropertyChanged(); } }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
