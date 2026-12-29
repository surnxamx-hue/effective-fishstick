using System.Collections.Generic;
using System.Threading.Tasks;
using NOVA.RobloxFusion.Models;

namespace NOVA.RobloxFusion.Repositories
{
    public interface IProfileRepository
    {
        Task<IReadOnlyList<AccountProfile>> GetAllAsync();
        Task<AccountProfile?> GetByIdAsync(string id);
        Task AddAsync(AccountProfile profile);
        Task UpdateAsync(AccountProfile profile);
        Task DeleteAsync(string id);
        Task SaveAllAsync(IEnumerable<AccountProfile> profiles);
        Task<IReadOnlyList<AccountProfile>> SearchAsync(string query);
    }
}
