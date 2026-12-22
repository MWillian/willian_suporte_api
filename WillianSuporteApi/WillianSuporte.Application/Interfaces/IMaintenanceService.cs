using WillianSuporte.Communication.Requests.MaintenanceService;
using WillianSuporte.Communication.Responses;
using WillianSuporte.Communication.Responses.MaintenanceService;

namespace WillianSuporte.Application.Interfaces
{
    public interface IMaintenanceService
    {
        Task<ResponseCreateMaintenanceService> CreateMaintenanceService(
            RequestCreateMaintenanceService request,
            Guid changedByUserId);
        Task<ResponseGetMaintenanceService> GetMaintenanceServiceById(int id, bool isTechnician);
        Task<PagedResult<ResponseGetMaintenanceService>> GetMaintenanceServices(MaintenanceServiceFilters filters, bool isTechnician);
        Task<ResponseUpdateMaintenanceService> UpdateMaintenanceService(
            int id,
            RequestUpdateMaintenanceService request,
            Guid changedByUserId);
        Task DeactivateMaintenanceService(int id, Guid changedByUserId);
        Task DeleteMaintenanceService(int id, Guid changedByUserId);
        Task Reactivate(int id, Guid changedByUserId);
    }
}
