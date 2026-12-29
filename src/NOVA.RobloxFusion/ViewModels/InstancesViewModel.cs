using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NOVA.RobloxFusion.Models;
using NOVA.RobloxFusion.Services;

namespace NOVA.RobloxFusion.ViewModels
{
    public partial class InstancesViewModel : ViewModelBase
    {
        private readonly IProcessMonitorService _processMonitor;
        private readonly IRobloxService _robloxService;
        private readonly IToastService _toast;

        [ObservableProperty] private RobloxProcessInfo? _selectedProcess;
        [ObservableProperty] private string _note = "Roblox may restrict multiple instances. This tool does not bypass any restrictions.";

        public ObservableCollection<RobloxProcessInfo> Processes { get; } = new();

        public InstancesViewModel(IProcessMonitorService processMonitor, IRobloxService robloxService, IToastService toast)
        {
            _processMonitor = processMonitor;
            _robloxService = robloxService;
            _toast = toast;
            _processMonitor.ProcessesUpdated += async (_, _) => await RefreshAsync();
        }

        [RelayCommand]
        public async Task RefreshAsync()
        {
            IsBusy = true;
            try
            {
                var list = await _processMonitor.GetRobloxProcessesAsync();
                Processes.Clear();
                foreach (var p in list) Processes.Add(p);
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task KillSelectedAsync()
        {
            if (SelectedProcess == null) return;
            if (MessageBox.Show($"Terminate process {SelectedProcess.ProcessName} (PID {SelectedProcess.ProcessId})?",
                    "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            var ok = await _processMonitor.KillProcessAsync(SelectedProcess.ProcessId);
            if (ok) { _toast.Success("Process terminated."); await RefreshAsync(); }
            else _toast.Error("Failed to terminate process. You may need elevated permissions.");
        }

        [RelayCommand]
        private async Task OpenRobloxAsync()
        {
            var result = await _robloxService.LaunchAsync();
            if (result.Success) _toast.Success(result.Message);
            else _toast.Error(result.Message);
            await Task.Delay(1500);
            await RefreshAsync();
        }

        public void StartMonitoring(int interval = 5) => _processMonitor.StartMonitoring(interval);
        public void StopMonitoring() => _processMonitor.StopMonitoring();
    }
}
