using WillianSuporte.Domain.Entities;
using WillianSuporte.Domain.Repositories.Filters;

namespace WillianSuporte.Domain.Repositories
{
    public interface IMaintenanceServiceRepository
    {
        Task Add(MaintenanceService service);
        Task Update(MaintenanceService service);
        Task Delete(MaintenanceService service);
        Task<PagedResult<MaintenanceService>> GetAll(MaintenanceServiceFilters filters);
        Task<MaintenanceService?> GetById(int id);
        Task<List<MaintenanceService>> GetByIds(List<int> ids);
        Task<MaintenanceService?> GetByName(string name);
        Task<MaintenanceService?> GetActiveById(int id);
    }
}
    