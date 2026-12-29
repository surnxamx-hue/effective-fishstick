using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace NOVA.RobloxFusion.Models
{
    public class AccountProfile : INotifyPropertyChanged
    {
        private string _id = Guid.NewGuid().ToString("N");
        private string _displayName = string.Empty;
        private string _group = "Main Accounts";
        private string _description = string.Empty;
        private string? _avatarPath;
        private bool _isFavorite;
        private DateTime _createdDate = DateTime.UtcNow;
        private DateTime? _lastLaunchDate;
        private string _notes = string.Empty;
        private int _launchCount;

        public string Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }

        public string DisplayName
        {
            get => _displayName;
            set { _displayName = value; OnPropertyChanged(); }
        }

        public string Group
        {
            get => _group;
            set { _group = value; OnPropertyChanged(); }
        }

        public string Description
        {
            get => _description;
            set { _description = value; OnPropertyChanged(); }
        }

        public string? AvatarPath
        {
            get => _avatarPath;
            set { _avatarPath = value; OnPropertyChanged(); }
        }

        public bool IsFavorite
        {
            get => _isFavorite;
            set { _isFavorite = value; OnPropertyChanged(); }
        }

        public DateTime CreatedDate
        {
            get => _createdDate;
            set { _createdDate = value; OnPropertyChanged(); }
        }

        public DateTime? LastLaunchDate
        {
            get => _lastLaunchDate;
            set { _lastLaunchDate = value; OnPropertyChanged(); }
        }

        public string Notes
        {
            get => _notes;
            set { _notes = value; OnPropertyChanged(); }
        }

        public int LaunchCount
        {
            get => _launchCount;
            set { _launchCount = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public AccountProfile Clone()
        {
            return new AccountProfile
            {
                Id = Guid.NewGuid().ToString("N"),
                DisplayName = DisplayName + " (Copy)",
                Group = Group,
                Description = Description,
                AvatarPath = AvatarPath,
                IsFavorite = false,
                CreatedDate = DateTime.UtcNow,
                Notes = Notes,
                LaunchCount = 0
            };
        }
    }
}
