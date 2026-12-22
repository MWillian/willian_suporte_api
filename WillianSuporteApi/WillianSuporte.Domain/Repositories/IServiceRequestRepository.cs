using WillianSuporte.Domain.Entities;
using WillianSuporte.Domain.Repositories.Filters;

namespace WillianSuporte.Domain.Repositories
{
    public interface IServiceRequestRepository
    {
        Task<bool> TryAdd(ServiceRequest serviceRequest);
        Task<ServiceRequest?> GetById(Guid id);
        Task<ServiceRequest?> GetByProtocol(string protocol);
        Task<PagedResult<ServiceRequest>> GetAll(
            ServiceRequestFilters filters,
            Guid userId,
            bool isTechnician,
            bool isQueue);
        Task Update(ServiceRequest serviceRequest);
        Task <List<ServiceRequestHistory>> GetHistoryByServiceRequestId(Guid serviceRequestId);
    }
}
