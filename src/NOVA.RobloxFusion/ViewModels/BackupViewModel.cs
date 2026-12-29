using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NOVA.RobloxFusion.Services;

namespace NOVA.RobloxFusion.ViewModels
{
    public partial class BackupViewModel : ViewModelBase
    {
        private readonly IBackupService _backupService;
        private readonly IToastService _toast;

        [ObservableProperty] private string? _selectedBackup;
        public ObservableCollection<string> Backups { get; } = new();

        public BackupViewModel(IBackupService backupService, IToastService toast)
        {
            _backupService = backupService;
            _toast = toast;
        }

        [RelayCommand]
        public async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var list = await _backupService.ListBackupsAsync();
                Backups.Clear();
                foreach (var b in list) Backups.Add(b);
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task CreateFullBackupAsync()
        {
            try
            {
                IsBusy = true;
                var path = await _backupService.CreateFullBackupAsync();
                _toast.Success($"Full backup created: {Path.GetFileName(path)}");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task CreateProfilesBackupAsync()
        {
            try
            {
                IsBusy = true;
                var path = await _backupService.CreateProfilesBackupAsync();
                _toast.Success($"Profiles backup created: {Path.GetFileName(path)}");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task RestoreSelectedAsync()
        {
            if (string.IsNullOrEmpty(SelectedBackup) || !File.Exists(SelectedBackup))
            {
                _toast.Warning("Select a valid backup file.");
                return;
            }
            if (MessageBox.Show("Restore will overwrite current data. Continue?", "Confirm Restore",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            try
            {
                IsBusy = true;
                await _backupService.RestoreBackupAsync(SelectedBackup);
                // Repositories still cache the old data and would overwrite the restored files.
                MessageBox.Show("Backup restored. The application will now close; please open it again.",
                    "Restore Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                Application.Current.Shutdown();
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task ExportJsonAsync()
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "NOVA_Export");
            try
            {
                Directory.CreateDirectory(folder);
                await _backupService.ExportJsonAsync(folder);
                _toast.Success($"Exported to {folder}");
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
        }
    }
}
