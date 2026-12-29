using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NOVA.RobloxFusion.Helpers;
using NOVA.RobloxFusion.Models;

namespace NOVA.RobloxFusion.Repositories
{
    public class ProfileRepository : IProfileRepository
    {
        private readonly object _lock = new();
        private List<AccountProfile> _cache = new();
        private bool _loaded;

        public async Task EnsureLoadedAsync()
        {
            if (_loaded) return;
            AppPaths.EnsureDirectories();
            var data = await JsonHelper.LoadAsync<List<AccountProfile>>(AppPaths.ProfilesFile);
            lock (_lock)
            {
                _cache = data ?? new List<AccountProfile>();
                _loaded = true;
            }
        }

        public async Task<IReadOnlyList<AccountProfile>> GetAllAsync()
        {
            await EnsureLoadedAsync();
            lock (_lock) { return _cache.ToList(); }
        }

        public async Task<AccountProfile?> GetByIdAsync(string id)
        {
            await EnsureLoadedAsync();
            lock (_lock) { return _cache.FirstOrDefault(p => p.Id == id); }
        }

        public async Task AddAsync(AccountProfile profile)
        {
            await EnsureLoadedAsync();
            lock (_lock)
            {
                if (_cache.Any(p => p.Id == profile.Id))
                    throw new InvalidOperationException("Profile with same ID already exists.");
                _cache.Add(profile);
            }
            await PersistAsync();
        }

        public async Task UpdateAsync(AccountProfile profile)
        {
            await EnsureLoadedAsync();
            lock (_lock)
            {
                var index = _cache.FindIndex(p => p.Id == profile.Id);
                if (index < 0) throw new InvalidOperationException("Profile not found.");
                _cache[index] = profile;
            }
            await PersistAsync();
        }

        public async Task DeleteAsync(string id)
        {
            await EnsureLoadedAsync();
            lock (_lock) { _cache.RemoveAll(p => p.Id == id); }
            await PersistAsync();
        }

        public async Task SaveAllAsync(IEnumerable<AccountProfile> profiles)
        {
            lock (_lock)
            {
                _cache = profiles.ToList();
                _loaded = true;
            }
            await PersistAsync();
        }

        public async Task<IReadOnlyList<AccountProfile>> SearchAsync(string query)
        {
            await EnsureLoadedAsync();
            if (string.IsNullOrWhiteSpace(query))
                return await GetAllAsync();
            var q = query.Trim().ToLowerInvariant();
            lock (_lock)
            {
                return _cache.Where(p =>
                    (p.DisplayName?.ToLowerInvariant().Contains(q) ?? false) ||
                    (p.Group?.ToLowerInvariant().Contains(q) ?? false) ||
                    (p.Description?.ToLowerInvariant().Contains(q) ?? false) ||
                    (p.Notes?.ToLowerInvariant().Contains(q) ?? false)
                ).ToList();
            }
        }

        private async Task PersistAsync()
        {
            List<AccountProfile> snapshot;
            lock (_lock) { snapshot = _cache.ToList(); }
            await JsonHelper.SaveAsync(AppPaths.ProfilesFile, snapshot);
        }
    }
}
