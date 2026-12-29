using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NOVA.RobloxFusion.Models;
using NOVA.RobloxFusion.Repositories;
using NOVA.RobloxFusion.Services;

namespace NOVA.RobloxFusion.ViewModels
{
    public partial class SettingsViewModel : ViewModelBase
    {
        private readonly ISettingsRepository _settingsRepo;
        private readonly IRobloxService _robloxService;
        private readonly IToastService _toast;
        private readonly IProcessMonitorService _processMonitor;

        [ObservableProperty] private AppSettings _settings = new();
        [ObservableProperty] private string _detectedRobloxPath = "Not detected";

        public SettingsViewModel(ISettingsRepository settingsRepo, IRobloxService robloxService, IToastService toast,
            IProcessMonitorService processMonitor)
        {
            _settingsRepo = settingsRepo;
            _robloxService = robloxService;
            _toast = toast;
            _processMonitor = processMonitor;
        }

        [RelayCommand]
        public async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                Settings = await _settingsRepo.LoadAsync();
                var path = await _robloxService.DetectInstallPathAsync();
                DetectedRobloxPath = path ?? "Not detected";
                if (!string.IsNullOrEmpty(path))
                    Settings.RobloxInstallPath = path;
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task SaveAsync()
        {
            try
            {
                await _settingsRepo.SaveAsync(Settings);
                _processMonitor.StartMonitoring(Settings.RefreshIntervalSeconds);
                _toast.Success("Settings saved.");
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
        }

        [RelayCommand]
        private async Task DetectRobloxAsync()
        {
            var path = await _robloxService.DetectInstallPathAsync();
            DetectedRobloxPath = path ?? "Not detected";
            if (!string.IsNullOrEmpty(path))
            {
                Settings.RobloxInstallPath = path;
                _toast.Success("Roblox detected.");
            }
            else
            {
                _toast.Warning("Roblox not found. Please install from the official website.");
            }
        }
    }
}
