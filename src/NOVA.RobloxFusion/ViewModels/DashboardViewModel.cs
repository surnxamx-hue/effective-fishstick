using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NOVA.RobloxFusion.Models;
using NOVA.RobloxFusion.Repositories;
using NOVA.RobloxFusion.Services;

namespace NOVA.RobloxFusion.ViewModels
{
    public partial class DashboardViewModel : ViewModelBase
    {
        private readonly IProfileRepository _profileRepo;
        private readonly IHistoryRepository _historyRepo;
        private readonly IRobloxService _robloxService;
        private readonly IProcessMonitorService _processMonitor;
        private readonly ISystemInfoService _systemInfoService;
        private readonly IToastService _toast;
        private readonly ISettingsRepository _settingsRepo;
        private readonly IBackupService _backupService;

        [ObservableProperty] private int _totalProfiles;
        [ObservableProperty] private int _favoriteProfiles;
        [ObservableProperty] private int _runningInstances;
        [ObservableProperty] private bool _isRobloxInstalled;
        [ObservableProperty] private string _robloxStatus = "Checking...";
        [ObservableProperty] private string _lastPlayed = "-";
        [ObservableProperty] private string _cpuInfo = "-";
        [ObservableProperty] private string _ramInfo = "-";
        [ObservableProperty] private string _gpuInfo = "-";
        [ObservableProperty] private string _windowsVersion = "-";
        [ObservableProperty] private string _resolution = "-";

        public ObservableCollection<AccountProfile> RecentProfiles { get; } = new();
        public ObservableCollection<LaunchHistoryEntry> RecentActivities { get; } = new();

        public DashboardViewModel(
            IProfileRepository profileRepo,
            IHistoryRepository historyRepo,
            IRobloxService robloxService,
            IProcessMonitorService processMonitor,
            ISystemInfoService systemInfoService,
            IToastService toast,
            IBackupService backupService,
            ISettingsRepository settingsRepo)
        {
            _profileRepo = profileRepo;
            _historyRepo = historyRepo;
            _robloxService = robloxService;
            _processMonitor = processMonitor;
            _systemInfoService = systemInfoService;
            _toast = toast;
            _backupService = backupService;
            _settingsRepo = settingsRepo;
        }

        [RelayCommand]
        public async Task RefreshAsync()
        {
            IsBusy = true;
            try
            {
                var profiles = await _profileRepo.GetAllAsync();
                TotalProfiles = profiles.Count;
                FavoriteProfiles = profiles.Count(p => p.IsFavorite);

                RecentProfiles.Clear();
                foreach (var p in profiles.OrderByDescending(p => p.LastLaunchDate ?? DateTime.MinValue).Take(6))
                    RecentProfiles.Add(p);

                var last = profiles.Where(p => p.LastLaunchDate.HasValue).OrderByDescending(p => p.LastLaunchDate).FirstOrDefault();
                LastPlayed = last != null ? $"{last.DisplayName} ({last.LastLaunchDate:g})" : "-";

                var history = await _historyRepo.GetAllAsync();
                RecentActivities.Clear();
                foreach (var h in history.Take(8))
                    RecentActivities.Add(h);

                var processes = await _processMonitor.GetRobloxProcessesAsync();
                RunningInstances = processes.Count;

                IsRobloxInstalled = await _robloxService.IsInstalledAsync();
                RobloxStatus = IsRobloxInstalled ? "Installed" : "Not Detected";

                var sys = await _systemInfoService.GetSystemInfoAsync();
                CpuInfo = $"{sys.ProcessorCount} logical processors";
                RamInfo = $"{sys.AvailableRamText} / {sys.TotalRamText}";
                GpuInfo = "-";
                WindowsVersion = sys.OsVersion;
                Resolution = sys.ScreenResolution;
            }
            catch (Exception ex)
            {
                _toast.Error($"Dashboard refresh failed: {ex.Message}");
            }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task QuickLaunchAsync(AccountProfile? profile)
        {
            if (profile == null) return;
            var settings = await _settingsRepo.LoadAsync();
            if (settings.ConfirmBeforeLaunch && MessageBox.Show(
                $"Launch Roblox for profile '{profile.DisplayName}'?",
                "Confirm Launch", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            var result = await _robloxService.LaunchAsync(profile);
            if (result.Success)
            {
                profile.LastLaunchDate = DateTime.UtcNow;
                profile.LaunchCount++;
                await _profileRepo.UpdateAsync(profile);
                await _historyRepo.AddAsync(new LaunchHistoryEntry
                {
                    ProfileId = profile.Id,
                    ProfileName = profile.DisplayName,
                    Success = true,
                    Message = result.Message
                });
                _toast.Success(result.Message);
                await RefreshAsync();
            }
            else _toast.Error(result.Message);
        }

        [RelayCommand]
        private async Task OpenRobloxAsync()
        {
            var result = await _robloxService.LaunchAsync();
            if (result.Success) _toast.Success(result.Message);
            else _toast.Error(result.Message);
        }

        [RelayCommand]
        private async Task BackupNowAsync()
        {
            try
            {
                var path = await _backupService.CreateFullBackupAsync();
                _toast.Success($"Backup created: {System.IO.Path.GetFileName(path)}");
            }
            catch (Exception ex) { _toast.Error($"Backup failed: {ex.Message}"); }
        }
    }
}
