using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NOVA.RobloxFusion.Helpers;
using NOVA.RobloxFusion.Models;

namespace NOVA.RobloxFusion.Repositories
{
    public interface IGroupRepository
    {
        Task<IReadOnlyList<AccountGroup>> GetAllAsync();
        Task AddAsync(AccountGroup group);
        Task UpdateAsync(AccountGroup group);
        Task DeleteAsync(string id);
        Task EnsureDefaultGroupsAsync();
    }

    public class GroupRepository : IGroupRepository
    {
        private readonly object _lock = new();
        private List<AccountGroup> _cache = new();
        private bool _loaded;
        private static readonly string[] DefaultGroups = { "Main Accounts", "Alternative Accounts", "Testing Accounts" };

        private async Task EnsureLoadedAsync()
        {
            if (_loaded) return;
            AppPaths.EnsureDirectories();
            var data = await JsonHelper.LoadAsync<List<AccountGroup>>(AppPaths.GroupsFile);
            lock (_lock)
            {
                _cache = data ?? new List<AccountGroup>();
                _loaded = true;
            }
        }

        public async Task EnsureDefaultGroupsAsync()
        {
            await EnsureLoadedAsync();
            bool changed = false;
            lock (_lock)
            {
                foreach (var name in DefaultGroups)
                {
                    if (!_cache.Any(g => g.Name == name))
                    {
                        _cache.Add(new AccountGroup { Name = name, Description = $"Default group: {name}" });
                        changed = true;
                    }
                }
            }
            if (changed) await PersistAsync();
        }

        public async Task<IReadOnlyList<AccountGroup>> GetAllAsync()
        {
            await EnsureLoadedAsync();
            lock (_lock) { return _cache.ToList(); }
        }

        public async Task AddAsync(AccountGroup group)
        {
            await EnsureLoadedAsync();
            lock (_lock) { _cache.Add(group); }
            await PersistAsync();
        }

        public async Task UpdateAsync(AccountGroup group)
        {
            await EnsureLoadedAsync();
            lock (_lock)
            {
                var idx = _cache.FindIndex(g => g.Id == group.Id);
                if (idx >= 0) _cache[idx] = group;
            }
            await PersistAsync();
        }

        public async Task DeleteAsync(string id)
        {
            await EnsureLoadedAsync();
            lock (_lock) { _cache.RemoveAll(g => g.Id == id); }
            await PersistAsync();
        }

        private async Task PersistAsync()
        {
            List<AccountGroup> snapshot;
            lock (_lock) { snapshot = _cache.ToList(); }
            await JsonHelper.SaveAsync(AppPaths.GroupsFile, snapshot);
        }
    }
}
