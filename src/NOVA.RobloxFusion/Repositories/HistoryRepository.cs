using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NOVA.RobloxFusion.Helpers;
using NOVA.RobloxFusion.Models;

namespace NOVA.RobloxFusion.Repositories
{
    public interface IHistoryRepository
    {
        Task<IReadOnlyList<LaunchHistoryEntry>> GetAllAsync();
        Task AddAsync(LaunchHistoryEntry entry);
        Task ClearAsync();
        Task TrimAsync(int maxEntries);
    }

    public class HistoryRepository : IHistoryRepository
    {
        private readonly object _lock = new();
        private List<LaunchHistoryEntry> _cache = new();
        private bool _loaded;

        private async Task EnsureLoadedAsync()
        {
            if (_loaded) return;
            AppPaths.EnsureDirectories();
            var data = await JsonHelper.LoadAsync<List<LaunchHistoryEntry>>(AppPaths.HistoryFile);
            lock (_lock)
            {
                _cache = data ?? new List<LaunchHistoryEntry>();
                _loaded = true;
            }
        }

        public async Task<IReadOnlyList<LaunchHistoryEntry>> GetAllAsync()
        {
            await EnsureLoadedAsync();
            lock (_lock)
            {
                return _cache.OrderByDescending(h => h.LaunchTime).ToList();
            }
        }

        public async Task AddAsync(LaunchHistoryEntry entry)
        {
            await EnsureLoadedAsync();
            lock (_lock)
            {
                _cache.Insert(0, entry);
            }
            await PersistAsync();
        }

        public async Task ClearAsync()
        {
            lock (_lock)
            {
                _cache.Clear();
                _loaded = true;
            }
            await PersistAsync();
        }

        public async Task TrimAsync(int maxEntries)
        {
            await EnsureLoadedAsync();
            lock (_lock)
            {
                if (_cache.Count > maxEntries)
                {
                    _cache = _cache.OrderByDescending(h => h.LaunchTime).Take(maxEntries).ToList();
                }
            }
            await PersistAsync();
        }

        private async Task PersistAsync()
        {
            List<LaunchHistoryEntry> snapshot;
            lock (_lock)
            {
                snapshot = _cache.ToList();
            }
            await JsonHelper.SaveAsync(AppPaths.HistoryFile, snapshot);
        }
    }
}
