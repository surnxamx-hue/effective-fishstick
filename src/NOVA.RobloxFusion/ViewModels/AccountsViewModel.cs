using System;
using System.Collections.Generic;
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
    public partial class AccountsViewModel : ViewModelBase
    {
        private readonly IProfileRepository _profileRepo;
        private readonly IGroupRepository _groupRepo;
        private readonly IHistoryRepository _historyRepo;
        private readonly IRobloxService _robloxService;
        private readonly IToastService _toast;
        private readonly ISettingsRepository _settingsRepo;

        [ObservableProperty] private string _searchQuery = string.Empty;
        [ObservableProperty] private string _selectedFilter = "All";
        [ObservableProperty] private AccountProfile? _selectedProfile;
        [ObservableProperty] private bool _isEditMode;
        [ObservableProperty] private AccountProfile _editProfile = new();

        public ObservableCollection<AccountProfile> Profiles { get; } = new();
        public ObservableCollection<string> Groups { get; } = new();
        public ObservableCollection<string> Filters { get; } = new() { "All", "Favorites", "Recently Used", "Never Launched" };

        public AccountsViewModel(
            IProfileRepository profileRepo,
            IGroupRepository groupRepo,
            IHistoryRepository historyRepo,
            IRobloxService robloxService,
            IToastService toast,
            ISettingsRepository settingsRepo)
        {
            _profileRepo = profileRepo;
            _groupRepo = groupRepo;
            _historyRepo = historyRepo;
            _robloxService = robloxService;
            _toast = toast;
            _settingsRepo = settingsRepo;
        }

        [RelayCommand]
        public async Task LoadAsync()
        {
            IsBusy = true;
            try
            {
                await _groupRepo.EnsureDefaultGroupsAsync();
                var groups = await _groupRepo.GetAllAsync();
                Groups.Clear();
                foreach (var g in groups) Groups.Add(g.Name);
                await ApplyFilterAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
            finally { IsBusy = false; }
        }

        partial void OnSearchQueryChanged(string value) => _ = ApplyFilterAsync();
        partial void OnSelectedFilterChanged(string value) => _ = ApplyFilterAsync();

        private async Task ApplyFilterAsync()
        {
            var all = string.IsNullOrWhiteSpace(SearchQuery)
                ? await _profileRepo.GetAllAsync()
                : await _profileRepo.SearchAsync(SearchQuery);

            IEnumerable<AccountProfile> filtered = SelectedFilter switch
            {
                "Favorites" => all.Where(p => p.IsFavorite),
                "Recently Used" => all.Where(p => p.LastLaunchDate.HasValue).OrderByDescending(p => p.LastLaunchDate),
                "Never Launched" => all.Where(p => !p.LastLaunchDate.HasValue),
                _ => all
            };

            Profiles.Clear();
            foreach (var p in filtered.OrderBy(p => p.DisplayName))
                Profiles.Add(p);
        }

        [RelayCommand]
        private void StartAdd()
        {
            EditProfile = new AccountProfile
            {
                DisplayName = "New Profile",
                Group = Groups.FirstOrDefault() ?? "Main Accounts"
            };
            IsEditMode = true;
        }

        [RelayCommand]
        private void StartEdit(AccountProfile? profile)
        {
            if (profile == null) return;
            EditProfile = new AccountProfile
            {
                Id = profile.Id,
                DisplayName = profile.DisplayName,
                Group = profile.Group,
                Description = profile.Description,
                AvatarPath = profile.AvatarPath,
                IsFavorite = profile.IsFavorite,
                Notes = profile.Notes,
                CreatedDate = profile.CreatedDate,
                LastLaunchDate = profile.LastLaunchDate,
                LaunchCount = profile.LaunchCount
            };
            IsEditMode = true;
        }

        [RelayCommand]
        private void CancelEdit() => IsEditMode = false;

        [RelayCommand]
        private async Task SaveProfileAsync()
        {
            if (string.IsNullOrWhiteSpace(EditProfile.DisplayName))
            {
                _toast.Warning("Display name is required.");
                return;
            }
            try
            {
                var existing = await _profileRepo.GetByIdAsync(EditProfile.Id);
                if (existing == null)
                {
                    await _profileRepo.AddAsync(EditProfile);
                    _toast.Success("Profile added.");
                }
                else
                {
                    await _profileRepo.UpdateAsync(EditProfile);
                    _toast.Success("Profile updated.");
                }
                IsEditMode = false;
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
        }

        [RelayCommand]
        private async Task DeleteProfileAsync(AccountProfile? profile)
        {
            if (profile == null) return;
            if (MessageBox.Show($"Delete profile '{profile.DisplayName}'?", "Confirm Delete",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                await _profileRepo.DeleteAsync(profile.Id);
                _toast.Success("Profile deleted.");
                await LoadAsync();
            }
            catch (Exception ex) { _toast.Error(ex.Message); }
        }

        [RelayCommand]
        private async Task ToggleFavoriteAsync(AccountProfile? profile)
        {
            if (profile == null) return;
            profile.IsFavorite = !profile.IsFavorite;
            await _profileRepo.UpdateAsync(profile);
            await ApplyFilterAsync();
        }

        [RelayCommand]
        private async Task DuplicateProfileAsync(AccountProfile? profile)
        {
            if (profile == null) return;
            await _profileRepo.AddAsync(profile.Clone());
            _toast.Success("Profile duplicated.");
            await LoadAsync();
        }

        [RelayCommand]
        private async Task LaunchAsync(AccountProfile? profile)
        {
            if (profile == null) return;
            var settings = await _settingsRepo.LoadAsync();
            if (settings.ConfirmBeforeLaunch && MessageBox.Show(
                $"Launch Roblox for profile '{profile.DisplayName}'?\n\nYou will need to log in manually with the desired account.",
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
            }
            else _toast.Error(result.Message);
        }
    }
}
