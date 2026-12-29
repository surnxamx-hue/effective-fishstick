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
    public partial class GroupsViewModel : ViewModelBase
    {
        private readonly IGroupRepository _groupRepo;
        private readonly IToastService _toast;

        [ObservableProperty] private AccountGroup? _selectedGroup;
        [ObservableProperty] private bool _isEditMode;
        [ObservableProperty] private AccountGroup _editGroup = new();

        public ObservableCollection<AccountGroup> Groups { get; } = new();

        public GroupsViewModel(IGroupRepository groupRepo, IToastService toast)
        {
            _groupRepo = groupRepo;
            _toast = toast;
        }

        [RelayCommand]
        public async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                await _groupRepo.EnsureDefaultGroupsAsync();
                var list = await _groupRepo.GetAllAsync();
                Groups.Clear();
                foreach (var g in list) Groups.Add(g);
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
            finally { IsBusy = false; }
        }

        [RelayCommand]
        private void StartAdd()
        {
            EditGroup = new AccountGroup { Name = "New Group", Color = "#00A8FF" };
            IsEditMode = true;
        }

        [RelayCommand]
        private void StartEdit(AccountGroup? group)
        {
            if (group == null) return;
            EditGroup = new AccountGroup
            {
                Id = group.Id,
                Name = group.Name,
                Description = group.Description,
                Color = group.Color,
                CreatedDate = group.CreatedDate
            };
            IsEditMode = true;
        }

        [RelayCommand]
        private void CancelEdit() => IsEditMode = false;

        [RelayCommand]
        private async Task SaveGroupAsync()
        {
            if (string.IsNullOrWhiteSpace(EditGroup.Name))
            {
                _toast.Warning("Group name is required.");
                return;
            }
            try
            {
                var all = await _groupRepo.GetAllAsync();
                var existing = all.FirstOrDefault(g => g.Id == EditGroup.Id);
                if (existing == null)
                {
                    await _groupRepo.AddAsync(EditGroup);
                    _toast.Success("Group added.");
                }
                else
                {
                    await _groupRepo.UpdateAsync(EditGroup);
                    _toast.Success("Group updated.");
                }
                IsEditMode = false;
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
        }

        [RelayCommand]
        private async Task DeleteGroupAsync(AccountGroup? group)
        {
            if (group == null) return;
            if (MessageBox.Show($"Delete group '{group.Name}'?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            try
            {
                await _groupRepo.DeleteAsync(group.Id);
                _toast.Success("Group deleted.");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
        }
    }
}
