using System.Threading.Tasks;
using NOVA.RobloxFusion.Helpers;
using NOVA.RobloxFusion.Models;

namespace NOVA.RobloxFusion.Repositories
{
    public interface ISettingsRepository
    {
        Task<AppSettings> LoadAsync();
        Task SaveAsync(AppSettings settings);
    }

    public class SettingsRepository : ISettingsRepository
    {
        public async Task<AppSettings> LoadAsync()
        {
            AppPaths.EnsureDirectories();
            var settings = await JsonHelper.LoadAsync<AppSettings>(AppPaths.SettingsFile);
            return settings ?? new AppSettings();
        }

        public async Task SaveAsync(AppSettings settings)
        {
            AppPaths.EnsureDirectories();
            await JsonHelper.SaveAsync(AppPaths.SettingsFile, settings);
        }
    }
}
