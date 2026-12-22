using WillianSuporte.Application.Interfaces;
using WillianSuporte.Application.Mappers;
using WillianSuporte.Communication.Requests.Payment;
using WillianSuporte.Communication.Requests.ServiceRequest;
using WillianSuporte.Communication.Responses.ServiceRequest;
using WillianSuporte.Domain.Communication;
using WillianSuporte.Domain.Entities;
using WillianSuporte.Domain.Enums;
using WillianSuporte.Domain.PdfGenerator;
using WillianSuporte.Domain.Repositories;
using WillianSuporte.Exception.ExceptionBase;


namespace WillianSuporte.Application.Services
{
    public class ServiceRequestService : IServiceRequestService

    {
        private readonly IServiceRequestRepository _serviceRequestRepository;
        private readonly IMaintenanceServiceRepository _maintenanceServiceRepository;
        private readonly IUserRepository _userRepository;
        private readonly IOrderServiceReportGenerator _pdfGenerator;
        private readonly IReceiptReportGenerator _receiptReportGenerator;
        private readonly IEmailService _emailService;

        public ServiceRequestService(IServiceRequestRepository serviceRequestRepository,
                IMaintenanceServiceRepository maintenanceServiceRepository,
                IUserRepository userRepository,
                IOrderServiceReportGenerator pdfGenerator,
                IReceiptReportGenerator receiptReportGenerator,
                IEmailService emailService)
        {
            _serviceRequestRepository = serviceRequestRepository;
            _maintenanceServiceRepository = maintenanceServiceRepository;
            _userRepository = userRepository;
            _pdfGenerator = pdfGenerator;
            _receiptReportGenerator = receiptReportGenerator;
            _emailService = emailService;
        }

        // Main methods
        public async Task<ResponseUpdateServiceRequest> AcceptServiceRequest(Guid serviceRequestId, Guid technicianId)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId) ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            serviceRequest.AssignTechnician(technicianId);
            await _serviceRequestRepository.Update(serviceRequest);
            return ServiceRequestMapper.ToResponseUpdateServiceRequest(serviceRequest);
        }

        public async Task<ResponseCreateServiceRequest> CreateServiceRequest(RequestCreateServiceRequest request, Guid userId)
        {
            var user = await _userRepository.GetById(userId)
                ?? throw new NotFoundException("Usuário não encontrado.");
            if (user.CPF is null)
            {
                throw new ErrorOnValidationException("Informe seu CPF no cadastro antes de criar uma solicitação de serviço.");
            }

            var selectedService = await _maintenanceServiceRepository.GetActiveById(request.ServiceId)
                ?? throw new NotFoundException("O serviço selecionado não está disponível.");

            const int maxAttempts = 5;
            for (var attempt = 0; attempt < maxAttempts; attempt++)
            {
                var serviceRequest = ServiceRequestMapper.ToServiceRequest(
                    request,
                    userId,
                    selectedService);

                var created = await _serviceRequestRepository.TryAdd(serviceRequest);
                if (created)
                    return ServiceRequestMapper.ToResponseCreateServiceRequest(serviceRequest);
            }

            throw new RequestConflictException("Não foi possível gerar um protocolo único para a solicitação. Tente novamente.");
        }

        public async Task<ResponseUpdateServiceRequest> CancelServiceRequest(Guid serviceRequestId, Guid userId)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId)
                ?? throw new NotFoundException("Solicitação de serviço não encontrada.");

            if (serviceRequest.UserId == userId)
            {
                serviceRequest.CancelByCustomer();
            }
            else if (serviceRequest.TechnicianId == userId)
            {
                serviceRequest.CancelByTechnician();
            }
            else
            {
                throw new NotFoundException("Solicitação de serviço não encontrada.");
            }

            await _serviceRequestRepository.Update(serviceRequest);
            return ServiceRequestMapper.ToResponseUpdateServiceRequest(serviceRequest);
        }

        public async Task<ResponseUpdateServiceRequest> FinishServiceRequest(Guid serviceRequestId, Guid technicianId)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId)
                ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            ValidateServiceRequestTechnicianAssignment(serviceRequest, technicianId);
            ValidateDiagnosticServiceHasDiagnosis(serviceRequest);
            serviceRequest.Finish();
            await _serviceRequestRepository.Update(serviceRequest);
            return ServiceRequestMapper.ToResponseUpdateServiceRequest(serviceRequest);
        }

        public async Task<Communication.Responses.PagedResult<ResponseGetServiceRequest>> GetServiceRequests(
            RequestGetServiceRequests filters,
            Guid userId,
            bool isTechnician,
            bool isQueue)
        {
            filters ??= new RequestGetServiceRequests();

            filters.Page = filters.Page <= 0 ? 1 : filters.Page;
            filters.PageSize = filters.PageSize <= 0 ? 20 : Math.Min(filters.PageSize, 100);
            filters.SortBy = filters.SortBy?.Trim().ToLower() ?? "createdat";
            filters.SortDirection = filters.SortDirection?.Trim().ToLower() ?? "desc";

            var repositoryFilters = ServiceRequestMapper.MapToDomainFilters(filters);

            var serviceRequests = await _serviceRequestRepository.GetAll(
                repositoryFilters,
                userId,
                isTechnician,
                isQueue);
            return ServiceRequestMapper.ToResponseGetServiceRequests(serviceRequests);
        }

        public async Task<ResponseUpdateServiceRequest> RejectServiceRequest(Guid serviceRequestId, Guid technicianId)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId) ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            serviceRequest.Reject(technicianId);
            await _serviceRequestRepository.Update(serviceRequest);
            return ServiceRequestMapper.ToResponseUpdateServiceRequest(serviceRequest);
        }

        public async Task<ResponseUpdateServiceRequest> UpdateServiceRequest(Guid serviceRequestId, RequestUpdateServiceRequest request, Guid technicianId)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId)
            ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            ValidateServiceRequestTechnicianAssignment(serviceRequest, technicianId);

            if (serviceRequest.Status != ServiceRequestStatus.Accepted
                && serviceRequest.Status != ServiceRequestStatus.InProgress)
            {
                throw new ErrorOnValidationException("Os dados técnicos só podem ser alterados em solicitações aceitas ou em andamento.");
            }

            var existingServiceIds = serviceRequest.Items
                .Select(item => item.MaintenanceServiceId)
                .ToHashSet();
            var requestedServiceIds = request.ServiceIds ?? [];
            if (requestedServiceIds.Any(id => id <= 0))
            {
                throw new ErrorOnValidationException("Os ids dos serviços selecionados são inválidos.");
            }

            var additionalServiceIds = requestedServiceIds
                .Distinct()
                .Where(id => !existingServiceIds.Contains(id))
                .ToList();
            if (serviceRequest.AcceptedAt.HasValue
                && (additionalServiceIds.Count > 0 || request.PartsCost != serviceRequest.PartsCost))
            {
                throw new ErrorOnValidationException("Os serviços e valores não podem ser alterados após a aprovação do orçamento.");
            }

            if (additionalServiceIds.Count > 0)
            {
                var additionalServices = await BuildItems(additionalServiceIds);
                serviceRequest.AddItems(additionalServices);
            }

            var technicalDiagnosis = request.TechnicalDiagnosis ?? string.Empty;
            ValidateDiagnosticServiceHasDiagnosis(serviceRequest, technicalDiagnosis);
            serviceRequest.SetTechnicalData(technicalDiagnosis, request.PartsCost);
            await _serviceRequestRepository.Update(serviceRequest);
            return ServiceRequestMapper.ToResponseUpdateServiceRequest(serviceRequest);
        }

        public async Task RegisterPaymentStatusAsync(
            Guid serviceRequestId,
            RequestUpdatePaymentStatus request,
            Guid technicianId)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId)
                ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            ValidateServiceRequestTechnicianAssignment(serviceRequest, technicianId);

            if (!request.IsPaid.HasValue)
            {
                throw new ErrorOnValidationException("Informe se a solicitação foi paga.");
            }

            serviceRequest.RegisterPaymentStatus(request.IsPaid.Value, request.PaymentMethod);

            await _serviceRequestRepository.Update(serviceRequest);

            if (request.IsPaid.Value)
            {
                await SendOrderServiceReceiptAsync(serviceRequestId, technicianId, isTechnician: true);
            }
        }

        public async Task<ResponseGetServiceRequest> GetServiceRequestById(Guid serviceRequestId, Guid userId, bool isTechnician)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId) ?? throw new NotFoundException("Solicitação de serviço não encontrada.");

            bool isOwner = serviceRequest.UserId == userId;
            bool isAssignedTechnician = serviceRequest.TechnicianId == userId;
            bool isOpenForTechnician = isTechnician
                && serviceRequest.Status is (ServiceRequestStatus.Created
                    or ServiceRequestStatus.Accepted
                    or ServiceRequestStatus.InProgress);

            if (!isOwner && !isAssignedTechnician && !isOpenForTechnician)
            {
                throw new NotFoundException("Solicitação de serviço não encontrada.");
            }
            return ServiceRequestMapper.ToResponseGetServiceRequest(serviceRequest);
        }

        public async Task<List<ResponseServiceRequestHistory>> GetTimeServiceRequestTimeline(
            Guid serviceRequestId,
            Guid userId,
            bool isTechnician)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId) ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            bool isOwner = serviceRequest.UserId == userId;
            bool isAssignedTechnician = serviceRequest.TechnicianId == userId;
            bool isOpenForTechnician = isTechnician
                && serviceRequest.Status is (ServiceRequestStatus.Created
                    or ServiceRequestStatus.Accepted
                    or ServiceRequestStatus.InProgress);
            if (!isOwner && !isAssignedTechnician && !isOpenForTechnician)
            {
                throw new NotFoundException("Solicitação de serviço não encontrada.");
            }
            var history = await _serviceRequestRepository.GetHistoryByServiceRequestId(serviceRequestId);

            return ServiceRequestMapper.ToResponseServiceRequestHistoryList(history);
        }

        public async Task<byte[]> GenerateServiceRequestPdfAsync(Guid serviceRequestId, Guid userId, bool isTechnician)
        {
            var serviceRequest = await ValidateServiceRequestOwner(serviceRequestId, userId, isTechnician);
            var serviceRequestResponse = ServiceRequestMapper.ToResponseGetServiceRequest(serviceRequest);
            var customer = await _userRepository.GetById(serviceRequestResponse.UserId) ?? throw new NotFoundException("Usuário não encontrado.");
            var serviceRequestDto = ServiceRequestMapper.ToServiceRequestDto(
                serviceRequestResponse,
                serviceRequest.Items,
                customer,
                serviceRequest.PickupAddress);
            var pdfBytes = _pdfGenerator.GenerateOrderServicePdf(serviceRequestDto);

            return pdfBytes;
        }
        public async Task<byte[]> GenerateReceiptPdfAsync(Guid serviceRequestId, Guid userId, bool isTechnician)
        {
            var serviceRequest = await ValidateServiceRequestOwner(serviceRequestId, userId, isTechnician);
            var serviceRequestResponse = ServiceRequestMapper.ToResponseGetServiceRequest(serviceRequest);

            if (serviceRequestResponse.Status != ServiceRequestStatus.Finished)
            {
                throw new UnprocessableEntityException("O recibo só pode ser gerado para Ordens de Serviço finalizadas.");
            }

            if (!serviceRequestResponse.IsPaid)
            {
                throw new UnprocessableEntityException("A ordem de serviço tem de estar paga para gerar o recibo.");
            }
            var customer = await _userRepository.GetById(serviceRequestResponse.UserId)
                ?? throw new NotFoundException("Usuário não encontrado.");

            var receiptDto = ServiceRequestMapper.ToReceiptReportDto(
                serviceRequestResponse,
                serviceRequest.Items,
                customer,
                serviceRequestResponse.PaymentMethod!.Value);

            var pdfBytes = _receiptReportGenerator.GenerateReceiptPdf(receiptDto);

            return pdfBytes;
        }

        public async Task ApproveBudgetAsync(Guid id, Guid userId, string ipAddress, string userAgent)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(id)
                ?? throw new NotFoundException("Ordem de serviço não encontrada.");

            if (serviceRequest.UserId != userId)
            {
                throw new UnauthorizedAccessException("Operação inválida.");
            }

            ValidateDiagnosticServiceHasDiagnosis(serviceRequest);
            serviceRequest.ApproveBudget(ipAddress, userAgent);

            await _serviceRequestRepository.Update(serviceRequest);
        }

        public async Task SendOrderServiceProposalEmailAsync(Guid serviceRequestId, Guid userId, bool isTechnician)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId)
                ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            ValidateServiceRequestTechnicianAssignment(serviceRequest, userId);
            ValidateDiagnosticServiceHasDiagnosis(serviceRequest);
            var pdfBytes = await GenerateServiceRequestPdfAsync(serviceRequestId, userId, isTechnician);
            decimal? totalValue = serviceRequest.PartsCost
                + serviceRequest.Items.Sum(item => item.UnitPrice * item.Quantity);
            string formattedTotalValue = (totalValue ?? 0).ToString("N2", new System.Globalization.CultureInfo("pt-BR"));
            await _emailService.SendOrderServiceProposalAsync(
                serviceRequest.User.Email,
                serviceRequest.User.Name,
                serviceRequest.Protocol,
                formattedTotalValue,
                pdfBytes,
                $"Ordem_de_Serviço_{serviceRequest.Protocol}.pdf"
            );
        }

        public async Task SendOrderServiceReceiptAsync(Guid serviceRequestId, Guid userId, bool isTechnician)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId)
                ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            ValidateServiceRequestTechnicianAssignment(serviceRequest, userId);
            var pdfBytes = await GenerateReceiptPdfAsync(serviceRequestId, userId, isTechnician);
            decimal? totalValue = serviceRequest.PartsCost
                + serviceRequest.Items.Sum(item => item.UnitPrice * item.Quantity);
            string formattedTotalValue = (totalValue ?? 0).ToString("N2", new System.Globalization.CultureInfo("pt-BR"));
            await _emailService.SendOrderServiceReceiptAsync(
                serviceRequest.User.Email,
                serviceRequest.User.Name,
                serviceRequest.Protocol,
                formattedTotalValue,
                pdfBytes,
                $"Ordem_de_Serviço_{serviceRequest.Protocol}.pdf"
            );
        }

        //Helper Methods
        private async Task<ServiceRequest> ValidateServiceRequestOwner(
            Guid serviceRequestId,
            Guid userId,
            bool isTechnician = false)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId) ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            bool isOwner = serviceRequest.UserId == userId;
            bool isAssignedTechnician = serviceRequest.TechnicianId == userId;
            bool isOpenForTechnician = isTechnician
                && serviceRequest.Status is (ServiceRequestStatus.Created
                    or ServiceRequestStatus.Accepted
                    or ServiceRequestStatus.InProgress);
            if (!isOwner && !isAssignedTechnician && !isOpenForTechnician)
            {
                throw new NotFoundException("Solicitação de serviço não encontrada.");
            }

            return serviceRequest;
        }

        private async Task<List<ServiceRequestItem>> BuildItems(List<int> serviceIds)
        {
            var distinctServiceIds = serviceIds
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            if (distinctServiceIds.Count == 0)
                throw new ErrorOnValidationException("Os ids dos serviços selecionados são inválidos.");

            var services = await _maintenanceServiceRepository.GetByIds(distinctServiceIds);

            if (services.Count != distinctServiceIds.Count)
                throw new NotFoundException("Um ou mais serviços selecionados não foram encontrados.");

            if (services.Any(service => !service.IsActive))
                throw new ErrorOnValidationException("Não é permitido solicitar serviços inativos.");

            return services
                .Select(service => new ServiceRequestItem(
                    service.Id,
                    service.Name,
                    service.Category,
                    service.Price))
                .ToList();
        }

        private void ValidateDiagnosticServiceHasDiagnosis(
            ServiceRequest serviceRequest,
            string? technicalDiagnosis = null)
        {
            if (serviceRequest.Items.Any(item =>
                    item.ServiceCategory == MaintenanceServiceCategories.Diagnostico)
                && string.IsNullOrWhiteSpace(technicalDiagnosis ?? serviceRequest.TechnicalDiagnosis))
            {
                throw new ErrorOnValidationException(
                    "O diagnóstico técnico é obrigatório para solicitações do serviço Diagnóstico.");
            }
        }
        private void ValidateServiceRequestTechnicianAssignment(ServiceRequest serviceRequest, Guid technicianId)
        {
            if (serviceRequest.TechnicianId != technicianId)
                throw new NotFoundException("Solicitação de serviço não pertence ao técnico.");
        }
    }
}
