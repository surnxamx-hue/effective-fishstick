using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NOVA.RobloxFusion.Services;

namespace NOVA.RobloxFusion.ViewModels
{
    public partial class MainViewModel : ViewModelBase
    {
        private readonly IToastService _toastService;

        [ObservableProperty] private ViewModelBase? _currentViewModel;
        [ObservableProperty] private string _currentPageTitle = "Dashboard";
        [ObservableProperty] private int _selectedNavIndex;
        [ObservableProperty] private string _toastText = string.Empty;

        private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(6) };

        public DashboardViewModel DashboardVm { get; }
        public AccountsViewModel AccountsVm { get; }
        public GroupsViewModel GroupsVm { get; }
        public InstancesViewModel InstancesVm { get; }
        public HistoryViewModel HistoryVm { get; }
        public BackupViewModel BackupVm { get; }
        public SettingsViewModel SettingsVm { get; }
        public AboutViewModel AboutVm { get; }

        public MainViewModel(
            DashboardViewModel dashboardVm,
            AccountsViewModel accountsVm,
            GroupsViewModel groupsVm,
            InstancesViewModel instancesVm,
            HistoryViewModel historyVm,
            BackupViewModel backupVm,
            SettingsViewModel settingsVm,
            AboutViewModel aboutVm,
            IToastService toastService)
        {
            DashboardVm = dashboardVm;
            AccountsVm = accountsVm;
            GroupsVm = groupsVm;
            InstancesVm = instancesVm;
            HistoryVm = historyVm;
            BackupVm = backupVm;
            SettingsVm = settingsVm;
            AboutVm = aboutVm;
            _toastService = toastService;
            CurrentViewModel = DashboardVm;

            _toastTimer.Tick += (_, _) => { _toastTimer.Stop(); ToastText = string.Empty; };
            _toastService.ToastRequested += OnToastRequested;
        }

        private void OnToastRequested(object? sender, ToastMessage toast)
        {
            Application.Current?.Dispatcher.InvokeAsync(() =>
            {
                ToastText = $"{toast.Title}: {toast.Message}";
                _toastTimer.Stop();
                _toastTimer.Start();
            });
        }

        [RelayCommand]
        private void Navigate(string page)
        {
            switch (page)
            {
                case "Dashboard":
                    CurrentViewModel = DashboardVm;
                    CurrentPageTitle = "Dashboard";
                    SelectedNavIndex = 0;
                    _ = DashboardVm.RefreshAsync();
                    break;
                case "Accounts":
                    CurrentViewModel = AccountsVm;
                    CurrentPageTitle = "Accounts";
                    SelectedNavIndex = 1;
                    _ = AccountsVm.LoadAsync();
                    break;
                case "Groups":
                    CurrentViewModel = GroupsVm;
                    CurrentPageTitle = "Groups";
                    SelectedNavIndex = 2;
                    _ = GroupsVm.LoadAsync();
                    break;
                case "Instances":
                    CurrentViewModel = InstancesVm;
                    CurrentPageTitle = "Instances";
                    SelectedNavIndex = 3;
                    _ = InstancesVm.RefreshAsync();
                    break;
                case "History":
                    CurrentViewModel = HistoryVm;
                    CurrentPageTitle = "History";
                    SelectedNavIndex = 4;
                    _ = HistoryVm.LoadAsync();
                    break;
                case "Backup":
                    CurrentViewModel = BackupVm;
                    CurrentPageTitle = "Backup & Restore";
                    SelectedNavIndex = 5;
                    _ = BackupVm.LoadAsync();
                    break;
                case "Settings":
                    CurrentViewModel = SettingsVm;
                    CurrentPageTitle = "Settings";
                    SelectedNavIndex = 6;
                    _ = SettingsVm.LoadAsync();
                    break;
                case "About":
                    CurrentViewModel = AboutVm;
                    CurrentPageTitle = "About";
                    SelectedNavIndex = 7;
                    break;
            }
        }
    }
}
