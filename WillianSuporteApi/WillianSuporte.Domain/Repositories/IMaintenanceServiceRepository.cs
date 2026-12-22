using WillianSuporte.Domain.Entities;
using WillianSuporte.Domain.Repositories.Filters;

namespace WillianSuporte.Domain.Repositories
{
    public interface IMaintenanceServiceRepository
    {
        Task Add(MaintenanceService service);
        Task AddWithAudit(MaintenanceService service, Guid changedByUserId, string afterValues);
        Task Update(MaintenanceService service);
        Task UpdateWithAudit(MaintenanceService service, MaintenanceServiceAuditLog auditLog);
        Task Delete(MaintenanceService service);
        Task DeleteWithAudit(MaintenanceService service, MaintenanceServiceAuditLog auditLog);
        Task<PagedResult<MaintenanceService>> GetAll(MaintenanceServiceFilters filters);
        Task<MaintenanceService?> GetById(int id);
        Task<List<MaintenanceService>> GetByIds(List<int> ids);
        Task<MaintenanceService?> GetByName(string name);
        Task<MaintenanceService?> GetActiveById(int id);
    }
}
    