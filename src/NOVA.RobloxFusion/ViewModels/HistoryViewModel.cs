using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NOVA.RobloxFusion.Models;
using NOVA.RobloxFusion.Repositories;
using NOVA.RobloxFusion.Services;

namespace NOVA.RobloxFusion.ViewModels
{
    public partial class HistoryViewModel : ViewModelBase
    {
        private readonly IHistoryRepository _historyRepo;
        private readonly IToastService _toast;

        public ObservableCollection<LaunchHistoryEntry> Entries { get; } = new();

        public HistoryViewModel(IHistoryRepository historyRepo, IToastService toast)
        {
            _historyRepo = historyRepo;
            _toast = toast;
        }

        [RelayCommand]
        public async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                var list = await _historyRepo.GetAllAsync();
                Entries.Clear();
                foreach (var e in list)
                    Entries.Add(e);
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private async Task ClearHistoryAsync()
        {
            if (MessageBox.Show("Clear all launch history?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            await _historyRepo.ClearAsync();
            _toast.Success("History cleared.");
            await LoadAsync();
        }
    }
}
