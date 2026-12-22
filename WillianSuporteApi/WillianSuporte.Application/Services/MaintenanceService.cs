using WillianSuporte.Application.Interfaces;
using WillianSuporte.Application.Mappers;
using WillianSuporte.Communication.Interfaces;
using WillianSuporte.Communication.Requests.MaintenanceService;
using WillianSuporte.Communication.Responses;
using WillianSuporte.Communication.Responses.MaintenanceService;
using WillianSuporte.Domain.Repositories;
using WillianSuporte.Exception.ExceptionBase;
using System.Text.Json;

namespace WillianSuporte.Application.Services
{
    public class MaintenanceService : IMaintenanceService
    {
        private readonly IMaintenanceServiceRepository _maintenanceServiceRepository;
        public MaintenanceService(IMaintenanceServiceRepository maintenanceServiceRepository)
        {
            _maintenanceServiceRepository = maintenanceServiceRepository;
        }
        public async Task<ResponseCreateMaintenanceService> CreateMaintenanceService(
            RequestCreateMaintenanceService request,
            Guid changedByUserId)
        {
            var normalizedName = request.Name.Trim();
            var existingService = await _maintenanceServiceRepository.GetByName(normalizedName);
            if (existingService is not null)
                throw new RequestConflictException("Já existe um serviço de manutenção com este nome.");

            var maintenanceService = MaintenanceServiceMapper.ToMaintenanceService(request);
            await _maintenanceServiceRepository.AddWithAudit(
                maintenanceService,
                changedByUserId,
                SerializeService(maintenanceService));

            return MaintenanceServiceMapper.ToResponseCreateMaintenanceService(maintenanceService);
        }

        public async Task DeactivateMaintenanceService(int id, Guid changedByUserId)
        {
            var service = await ValidadeIdAndService(id);
            var beforeValues = SerializeService(service);
            service.Deactivate();
            await _maintenanceServiceRepository.UpdateWithAudit(
                service,
                CreateAuditLog(service, changedByUserId, "Deactivated", beforeValues));
        }

        public async Task DeleteMaintenanceService(int id, Guid changedByUserId)
        {
            var service = await ValidadeIdAndService(id);
            await _maintenanceServiceRepository.DeleteWithAudit(
                service,
                CreateAuditLog(service, changedByUserId, "Deleted", SerializeService(service), "{}"));
        }

        public async Task<ResponseGetMaintenanceService> GetMaintenanceServiceById(int id, bool isTechnician)
        {
            Domain.Entities.MaintenanceService? service;
            if (!isTechnician)
            {
                service = await _maintenanceServiceRepository.GetActiveById(id) ?? throw new NotFoundException("Serviço de manutenção não encontrado.");
            }
            else
            {
                service = await ValidadeIdAndService(id);
            }
            return MaintenanceServiceMapper.ToResponseGetMaintenanceService(service);
        }

        public async Task<PagedResult<ResponseGetMaintenanceService>> GetMaintenanceServices(MaintenanceServiceFilters filters, bool isTechnician)
        {
            var repositoryFilters = MaintenanceServiceMapper.ToDomainFilters(filters);
            if (!isTechnician)
            {
                repositoryFilters.IsActive = true;
            }
            var services = await _maintenanceServiceRepository.GetAll(repositoryFilters);
            return MaintenanceServiceMapper.ToResponseGetMaintenanceServices(services);
        }

        public async Task Reactivate(int id, Guid changedByUserId)
        {
            var service = await ValidadeIdAndService(id);
            var beforeValues = SerializeService(service);
            service.Activate();
            await _maintenanceServiceRepository.UpdateWithAudit(
                service,
                CreateAuditLog(service, changedByUserId, "Reactivated", beforeValues));
        }

        public async Task<ResponseUpdateMaintenanceService> UpdateMaintenanceService(
            int id,
            RequestUpdateMaintenanceService request,
            Guid changedByUserId)
        {
            var service = await ValidadeIdAndService(id);

            var existingService = await _maintenanceServiceRepository.GetByName(request.Name);
            if (existingService is not null && existingService.Id != id)
            {
                throw new RequestConflictException("Já existe um serviço de manutenção com este nome.");
            }

            var beforeValues = SerializeService(service);
            service.UpdateFields(request.Name, request.Description, request.Price, request.Category);
            var auditLog = CreateAuditLog(service, changedByUserId, "Updated", beforeValues);

            await _maintenanceServiceRepository.UpdateWithAudit(service, auditLog);

            return MaintenanceServiceMapper.ToResponseUpdateMaintenanceService(service);
        }

        private static string SerializeService(Domain.Entities.MaintenanceService service) =>
            JsonSerializer.Serialize(new
            {
                service.Name,
                service.Description,
                service.Price,
                service.Category,
                service.IsActive
            });

        private static Domain.Entities.MaintenanceServiceAuditLog CreateAuditLog(
            Domain.Entities.MaintenanceService service,
            Guid changedByUserId,
            string action,
            string beforeValues,
            string? afterValues = null) =>
            new(
                service.Id,
                changedByUserId,
                action,
                beforeValues,
                afterValues ?? SerializeService(service));

        // Helper methods
        private async Task<Domain.Entities.MaintenanceService> ValidadeIdAndService(int id)
        {
            if (id <= 0) throw new ErrorOnValidationException("O id do serviço de manutenção é inválido.");
            var service = await _maintenanceServiceRepository.GetById(id);
            return service is null ? throw new NotFoundException("Serviço de manutenção não encontrado.") : service;
        }
    }
}
