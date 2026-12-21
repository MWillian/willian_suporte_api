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

            const int maxAttempts = 5;
            for (var attempt = 0; attempt < maxAttempts; attempt++)
            {
                var serviceRequest = ServiceRequestMapper.ToServiceRequest(
                    request,
                    userId);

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
            ValidateServiceRequestOwnership(serviceRequest, userId);
            serviceRequest.Cancel();
            await _serviceRequestRepository.Update(serviceRequest);
            return ServiceRequestMapper.ToResponseUpdateServiceRequest(serviceRequest);
        }

        public async Task<ResponseUpdateServiceRequest> FinishServiceRequest(Guid serviceRequestId, Guid technicianId)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId)
                ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            ValidateServiceRequestTechnicianAssignment(serviceRequest, technicianId);
            serviceRequest.Finish();
            await _serviceRequestRepository.Update(serviceRequest);
            return ServiceRequestMapper.ToResponseUpdateServiceRequest(serviceRequest);
        }

        public async Task<Communication.Responses.PagedResult<ResponseGetServiceRequest>> GetServiceRequests(RequestGetServiceRequests filters, Guid userId, bool isQueue)
        {
            filters ??= new RequestGetServiceRequests();

            filters.Page = filters.Page <= 0 ? 1 : filters.Page;
            filters.PageSize = filters.PageSize <= 0 ? 20 : Math.Min(filters.PageSize, 100);
            filters.SortBy = filters.SortBy?.Trim().ToLower() ?? "createdat";
            filters.SortDirection = filters.SortDirection?.Trim().ToLower() ?? "desc";

            var repositoryFilters = ServiceRequestMapper.MapToDomainFilters(filters);

            var serviceRequests = await _serviceRequestRepository.GetAll(repositoryFilters, userId, isQueue);
            return ServiceRequestMapper.ToResponseGetServiceRequests(serviceRequests);
        }

        public async Task<ResponseUpdateServiceRequest> RejectServiceRequest(Guid serviceRequestId, Guid technicianId)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId) ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            ValidateServiceRequestTechnicianAssignment(serviceRequest, technicianId);
            serviceRequest.Reject();
            await _serviceRequestRepository.Update(serviceRequest);
            return ServiceRequestMapper.ToResponseUpdateServiceRequest(serviceRequest);
        }

        public async Task<ResponseUpdateServiceRequest> UpdateServiceRequest(Guid serviceRequestId, RequestUpdateServiceRequest request, Guid technicianId)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId)
            ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            ValidateServiceRequestTechnicianAssignment(serviceRequest, technicianId);

            serviceRequest.SetTechnicalData(request.TechnicalDiagnosis, request.PartsCost);
            var maintenanceServices = await BuildItems(request.ServiceIds);
            serviceRequest.UpdateItems(maintenanceServices);
            await _serviceRequestRepository.Update(serviceRequest);
            return ServiceRequestMapper.ToResponseUpdateServiceRequest(serviceRequest);
        }

        public async Task ProcessPaymentAsync(Guid serviceRequestId, RequestProcessPayment request, Guid operatorId)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId)
                ?? throw new NotFoundException("Solicitação de serviço não encontrada.");

            serviceRequest.ProcessPayment(request.PaymentMethod);

            await _serviceRequestRepository.Update(serviceRequest);

            var pdfBytes = await GenerateReceiptPdfAsync(serviceRequestId, operatorId, isTechnician: false);

            decimal? totalValue = serviceRequest.PartsCost + serviceRequest.Items.Sum(item => item.UnitPrice);
            string formattedValue = (totalValue ?? 0).ToString("N2", new System.Globalization.CultureInfo("pt-BR"));

            await _emailService.SendOrderServiceReceiptAsync(
                serviceRequest.User.Email,
                serviceRequest.User.Name,
                serviceRequest.Protocol,
                formattedValue,
                pdfBytes,
                $"Recibo_OS_{serviceRequest.Protocol}.pdf"
            );
        }

        public async Task<ResponseGetServiceRequest> GetServiceRequestById(Guid serviceRequestId, Guid userId, bool isTechnician)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId) ?? throw new NotFoundException("Solicitação de serviço não encontrada.");

            bool isOwner = serviceRequest.UserId == userId;
            bool isAssignedTechnician = serviceRequest.TechnicianId == userId;
            bool isAvailableInQueue = serviceRequest.TechnicianId == null && isTechnician;

            if (!isOwner && !isAssignedTechnician && !isAvailableInQueue)
            {
                throw new NotFoundException("Solicitação de serviço não encontrada.");
            }
            return ServiceRequestMapper.ToResponseGetServiceRequest(serviceRequest);
        }

        public async Task<List<ResponseServiceRequestHistory>> GetTimeServiceRequestTimeline(Guid serviceRequestId, Guid userId)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId) ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            bool isOwner = serviceRequest.UserId == userId;
            bool isAssignedTechnician = serviceRequest.TechnicianId == userId;
            if (!isOwner && !isAssignedTechnician)
            {
                throw new NotFoundException("Solicitação de serviço não encontrada.");
            }
            var history = await _serviceRequestRepository.GetHistoryByServiceRequestId(serviceRequestId);

            return ServiceRequestMapper.ToResponseServiceRequestHistoryList(history);
        }

        public async Task<byte[]> GenerateServiceRequestPdfAsync(Guid serviceRequestId, Guid userId, bool isTechnician)
        {
            await ValidateServiceRequestOwner(serviceRequestId, userId);

            var serviceRequestResponse = await GetServiceRequestById(serviceRequestId, userId, isTechnician);

            var maintenanceServices = await _maintenanceServiceRepository.GetByIds(serviceRequestResponse.ServiceIds);
            var customer = await _userRepository.GetById(serviceRequestResponse.UserId) ?? throw new NotFoundException("Usuário não encontrado.");
            var serviceRequestDto = ServiceRequestMapper.ToServiceRequestDto(serviceRequestResponse, maintenanceServices, customer);
            var pdfBytes = _pdfGenerator.GenerateOrderServicePdf(serviceRequestDto);

            return pdfBytes;
        }
        public async Task<byte[]> GenerateReceiptPdfAsync(Guid serviceRequestId, Guid userId, bool isTechnician)
        {
            await ValidateServiceRequestOwner(serviceRequestId, userId);

            var serviceRequestResponse = await GetServiceRequestById(serviceRequestId, userId, isTechnician);

            if ((int)serviceRequestResponse.Status != 2)
            {
                throw new UnprocessableEntityException("O recibo só pode ser gerado para Ordens de Serviço finalizadas.");
            }

            if (!serviceRequestResponse.IsPaid)
            {
                throw new UnprocessableEntityException("A ordem de serviço tem de estar paga para gerar o recibo.");
            }
            var maintenanceServices = await _maintenanceServiceRepository.GetByIds(serviceRequestResponse.ServiceIds);
            var customer = await _userRepository.GetById(serviceRequestResponse.UserId)
                ?? throw new NotFoundException("Usuário não encontrado.");

            var receiptDto = ServiceRequestMapper.ToReceiptReportDto(serviceRequestResponse, maintenanceServices, customer, serviceRequestResponse.PaymentMethod!.Value);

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

            serviceRequest.ApproveBudget(ipAddress, userAgent);

            await _serviceRequestRepository.Update(serviceRequest);
        }

        public async Task SendOrderServiceProposalEmailAsync(Guid serviceRequestId, Guid userId, bool isTechnician)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId)
                ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            ValidateServiceRequestTechnicianAssignment(serviceRequest, userId);
            var pdfBytes = await GenerateServiceRequestPdfAsync(serviceRequestId, userId, isTechnician);
            decimal? totalValue = serviceRequest.PartsCost + serviceRequest.Items.Sum(item => item.UnitPrice);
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
            decimal? totalValue = serviceRequest.PartsCost + serviceRequest.Items.Sum(item => item.UnitPrice);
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
        private async Task ValidateServiceRequestOwner(Guid serviceRequestId, Guid userId)
        {
            var serviceRequest = await _serviceRequestRepository.GetById(serviceRequestId) ?? throw new NotFoundException("Solicitação de serviço não encontrada.");
            bool isOwner = serviceRequest.UserId == userId;
            bool isAssignedTechnician = serviceRequest.TechnicianId == userId;
            if (!isOwner && !isAssignedTechnician)
            {
                throw new NotFoundException("Solicitação de serviço não encontrada.");
            }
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
                .Select(service => new ServiceRequestItem(service.Id, service.Price))
                .ToList();
        }
        private void ValidateServiceRequestTechnicianAssignment(ServiceRequest serviceRequest, Guid technicianId)
        {
            if (serviceRequest.TechnicianId != technicianId)
                throw new NotFoundException("Solicitação de serviço não pertence ao técnico.");
        }
        private void ValidateServiceRequestOwnership(ServiceRequest serviceRequest, Guid userId)
        {
            if (serviceRequest.UserId != userId)
                throw new NotFoundException("Solicitação de serviço não encontrada.");
        }
    }
}
