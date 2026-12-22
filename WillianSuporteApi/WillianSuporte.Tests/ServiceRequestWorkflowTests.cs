using Moq;
using System.ComponentModel.DataAnnotations;
using WillianSuporte.Application.Services;
using WillianSuporte.Communication.Requests.Payment;
using WillianSuporte.Communication.Requests.ServiceRequest;
using WillianSuporte.Domain.Communication;
using WillianSuporte.Domain.DTOs;
using WillianSuporte.Domain.Entities;
using WillianSuporte.Domain.Enums;
using WillianSuporte.Domain.PdfGenerator;
using WillianSuporte.Domain.Repositories;
using WillianSuporte.Exception.ExceptionBase;
using MaintenanceServiceEntity = WillianSuporte.Domain.Entities.MaintenanceService;

namespace WillianSuporte.Tests;

public class ServiceRequestWorkflowTests
{
    [Fact]
    public async Task CreateServiceRequest_AddsTheSelectedCatalogServiceToTheRequest()
    {
        var customer = CreateCustomer();
        const int serviceId = 12;
        var selectedService = CreateMaintenanceService(serviceId, MaintenanceServiceCategories.Diagnostico);
        var serviceRequestRepository = new Mock<IServiceRequestRepository>();
        ServiceRequest? capturedServiceRequest = null;
        serviceRequestRepository
            .Setup(repository => repository.TryAdd(It.IsAny<ServiceRequest>()))
            .Callback<ServiceRequest>(serviceRequest => capturedServiceRequest = serviceRequest)
            .ReturnsAsync(true);
        var maintenanceServiceRepository = new Mock<IMaintenanceServiceRepository>();
        maintenanceServiceRepository
            .Setup(repository => repository.GetActiveById(serviceId))
            .ReturnsAsync(selectedService);
        var userRepository = new Mock<IUserRepository>();
        userRepository
            .Setup(repository => repository.GetById(customer.Id))
            .ReturnsAsync(customer);

        var service = CreateServiceRequestService(
            serviceRequestRepository,
            maintenanceServiceRepository,
            userRepository);

        var response = await service.CreateServiceRequest(
            new RequestCreateServiceRequest
            {
                ServiceId = serviceId,
                EquipmentType = (EquipmentType)0,
                BrandModel = "Notebook",
                ReportedProblem = "Não liga",
                RequiresPickup = true,
                PickupLogradouro = "Rua das Flores",
                PickupNumero = "10",
                PickupBairro = "Centro",
                PickupCidade = "São Paulo",
                PickupEstado = "SP",
                PickupCep = "01001000"
            },
            customer.Id);

        Assert.Equal(new[] { serviceId }, response.ServiceIds);
        Assert.NotNull(capturedServiceRequest);
        Assert.Equal("Diagnóstico Individual", Assert.Single(capturedServiceRequest.Items).ServiceName);
        Assert.Equal(MaintenanceServiceCategories.Diagnostico, capturedServiceRequest.Items[0].ServiceCategory);
        Assert.Equal(100, capturedServiceRequest.Items[0].UnitPrice);
        Assert.Equal("Rua das Flores", capturedServiceRequest.PickupAddress?.Logradouro);
        maintenanceServiceRepository.Verify(
            repository => repository.GetActiveById(serviceId),
            Times.Once);
    }

    [Fact]
    public void CreateRequest_WhenPickupIsRequired_RequiresACompletePickupAddress()
    {
        var request = new RequestCreateServiceRequest
        {
            ServiceId = 12,
            EquipmentType = (EquipmentType)0,
            BrandModel = "Notebook",
            ReportedProblem = "Não liga",
            RequiresPickup = true
        };
        var validationResults = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            validationResults,
            validateAllProperties: true);

        Assert.False(isValid);
        Assert.Contains(
            validationResults,
            result => result.ErrorMessage == "Informe o endereço completo para a coleta do equipamento.");
    }

    [Fact]
    public async Task UpdateServiceRequest_RequiresDiagnosisForDiagnosticService()
    {
        var technicianId = Guid.NewGuid();
        var serviceRequest = CreateAssignedRequest(
            technicianId,
            serviceId: 12,
            MaintenanceServiceCategories.Diagnostico);
        var diagnosticService = CreateMaintenanceService(12, MaintenanceServiceCategories.Diagnostico);
        var (service, serviceRequestRepository) = CreateUpdateService(serviceRequest, diagnosticService);

        var exception = await Assert.ThrowsAsync<ErrorOnValidationException>(
            () => service.UpdateServiceRequest(
                serviceRequest.Id,
                new RequestUpdateServiceRequest(),
                technicianId));

        Assert.Contains(
            "O diagnóstico técnico é obrigatório",
            Assert.Single(exception.GetErrors()));
        serviceRequestRepository.Verify(
            repository => repository.Update(It.IsAny<ServiceRequest>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateServiceRequest_AcceptsDiagnosisForDiagnosticService()
    {
        var technicianId = Guid.NewGuid();
        var serviceRequest = CreateAssignedRequest(
            technicianId,
            serviceId: 12,
            MaintenanceServiceCategories.Diagnostico);
        var diagnosticService = CreateMaintenanceService(12, MaintenanceServiceCategories.Diagnostico);
        var (service, serviceRequestRepository) = CreateUpdateService(serviceRequest, diagnosticService);

        var response = await service.UpdateServiceRequest(
            serviceRequest.Id,
            new RequestUpdateServiceRequest
            {
                TechnicalDiagnosis = "Falha identificada na placa principal."
            },
            technicianId);

        Assert.Equal("Falha identificada na placa principal.", response.TechnicalDiagnosis);
        serviceRequestRepository.Verify(
            repository => repository.Update(serviceRequest),
            Times.Once);
    }

    [Fact]
    public async Task UpdateServiceRequest_AllowsMissingDiagnosisForNonDiagnosticService()
    {
        var technicianId = Guid.NewGuid();
        var serviceRequest = CreateAssignedRequest(
            technicianId,
            serviceId: 12,
            MaintenanceServiceCategories.ManutencaoPreventiva);
        var maintenanceService = CreateMaintenanceService(12, MaintenanceServiceCategories.Diagnostico);
        var (service, serviceRequestRepository) = CreateUpdateService(serviceRequest, maintenanceService);

        var response = await service.UpdateServiceRequest(
            serviceRequest.Id,
            new RequestUpdateServiceRequest(),
            technicianId);

        Assert.Equal(new[] { 12 }, response.ServiceIds);
        serviceRequestRepository.Verify(
            repository => repository.Update(serviceRequest),
            Times.Once);
    }

    [Fact]
    public void AcceptServiceRequest_RequiresBudgetApprovalBeforeStarting()
    {
        var serviceRequest = new ServiceRequest(
            Guid.NewGuid(),
            (EquipmentType)0,
            "Notebook",
            "Não liga");

        serviceRequest.AssignTechnician(Guid.NewGuid());

        Assert.Equal(ServiceRequestStatus.Accepted, serviceRequest.Status);
        Assert.Throws<WillianSuporte.Exception.ExceptionBase.DomainException>(
            () => serviceRequest.Finish());

        serviceRequest.ApproveBudget("127.0.0.1", "test-agent");

        Assert.Equal(ServiceRequestStatus.InProgress, serviceRequest.Status);
        Assert.NotNull(serviceRequest.AcceptedAt);
    }

    [Fact]
    public void RejectServiceRequest_RecordsTechnicianAndRejectedStatus()
    {
        var serviceRequest = new ServiceRequest(
            Guid.NewGuid(),
            (EquipmentType)0,
            "Notebook",
            "Não liga");
        var technicianId = Guid.NewGuid();

        serviceRequest.Reject(technicianId);

        Assert.Equal(ServiceRequestStatus.Rejected, serviceRequest.Status);
        Assert.Equal(technicianId, serviceRequest.TechnicianId);
    }

    [Fact]
    public void CancelServiceRequest_AllowsCustomerBeforeProgressAndTechnicianDuringProgress()
    {
        var customerRequest = new ServiceRequest(
            Guid.NewGuid(),
            (EquipmentType)0,
            "Notebook",
            "Não liga");
        customerRequest.AssignTechnician(Guid.NewGuid());
        customerRequest.CancelByCustomer();
        Assert.Equal(ServiceRequestStatus.Canceled, customerRequest.Status);

        var technicianRequest = new ServiceRequest(
            Guid.NewGuid(),
            (EquipmentType)0,
            "Notebook",
            "Não liga");
        technicianRequest.AssignTechnician(Guid.NewGuid());
        technicianRequest.ApproveBudget("127.0.0.1", "test-agent");
        technicianRequest.CancelByTechnician();
        Assert.Equal(ServiceRequestStatus.Canceled, technicianRequest.Status);
    }

    [Fact]
    public void UpdateTechnicalData_AfterFinishIsRejected()
    {
        var serviceRequest = CreateFinishedRequest(Guid.NewGuid());

        Assert.Throws<WillianSuporte.Exception.ExceptionBase.DomainException>(
            () => serviceRequest.SetTechnicalData("Alteração posterior", 200));
    }

    [Fact]
    public void RegisterPaymentStatus_RecordsUnpaidAndThenPaidStatus()
    {
        var serviceRequest = CreateFinishedRequest(Guid.NewGuid());

        serviceRequest.RegisterPaymentStatus(isPaid: false, paymentMethod: null);

        Assert.False(serviceRequest.IsPaid);
        Assert.Null(serviceRequest.PaymentDate);
        Assert.NotNull(serviceRequest.PaymentStatusRecordedAt);

        serviceRequest.RegisterPaymentStatus(isPaid: true, paymentMethod: PaymentMethod.Pix);

        Assert.True(serviceRequest.IsPaid);
        Assert.NotNull(serviceRequest.PaymentDate);
        Assert.Equal(serviceRequest.PaymentDate, serviceRequest.PaymentStatusRecordedAt);
        Assert.Equal(PaymentMethod.Pix, serviceRequest.PaymentMethod);
    }

    [Fact]
    public async Task RegisterPaymentStatus_WhenPaid_SendsPaymentReceiptByEmail()
    {
        var customer = CreateCustomer();
        var technicianId = Guid.NewGuid();
        var maintenanceService = CreateMaintenanceService(
            12,
            MaintenanceServiceCategories.ManutencaoCorretiva,
            price: 250);
        var serviceRequest = CreateFinishedRequest(customer.Id, technicianId, 12);
        SetProperty(serviceRequest, nameof(ServiceRequest.User), customer);

        var serviceRequestRepository = new Mock<IServiceRequestRepository>();
        serviceRequestRepository
            .Setup(repository => repository.GetById(serviceRequest.Id))
            .ReturnsAsync(serviceRequest);
        var maintenanceServiceRepository = new Mock<IMaintenanceServiceRepository>();
        maintenanceServiceRepository
            .Setup(repository => repository.GetByIds(It.IsAny<List<int>>()))
            .ReturnsAsync([maintenanceService]);
        var userRepository = new Mock<IUserRepository>();
        userRepository
            .Setup(repository => repository.GetById(customer.Id))
            .ReturnsAsync(customer);
        ReceiptReportDto? generatedReceipt = null;
        var receiptReportGenerator = new Mock<IReceiptReportGenerator>();
        receiptReportGenerator
            .Setup(generator => generator.GenerateReceiptPdf(It.IsAny<ReceiptReportDto>()))
            .Callback<ReceiptReportDto>(receipt => generatedReceipt = receipt)
            .Returns([1, 2, 3]);
        var emailService = new Mock<IEmailService>();
        emailService
            .Setup(email => email.SendOrderServiceReceiptAsync(
                customer.Email,
                customer.Name,
                serviceRequest.Protocol,
                It.IsAny<string>(),
                It.IsAny<byte[]>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        var service = new ServiceRequestService(
            serviceRequestRepository.Object,
            maintenanceServiceRepository.Object,
            userRepository.Object,
            Mock.Of<IOrderServiceReportGenerator>(),
            receiptReportGenerator.Object,
            emailService.Object);

        await service.RegisterPaymentStatusAsync(
            serviceRequest.Id,
            new RequestUpdatePaymentStatus
            {
                IsPaid = true,
                PaymentMethod = PaymentMethod.Pix
            },
            technicianId);

        emailService.Verify(
            email => email.SendOrderServiceReceiptAsync(
                customer.Email,
                customer.Name,
                serviceRequest.Protocol,
                It.IsAny<string>(),
                It.IsAny<byte[]>(),
                It.IsAny<string>()),
            Times.Once);
        receiptReportGenerator.Verify(
            generator => generator.GenerateReceiptPdf(
                It.Is<ReceiptReportDto>(receipt =>
                    receipt.PaymentDate == serviceRequest.PaymentDate)),
            Times.Once);
        Assert.Equal(100, Assert.Single(Assert.IsType<ReceiptReportDto>(generatedReceipt).Services).Price);
        maintenanceServiceRepository.Verify(
            repository => repository.GetByIds(It.IsAny<List<int>>()),
            Times.Never);
    }

    private static ServiceRequestService CreateServiceRequestService(
        Mock<IServiceRequestRepository> serviceRequestRepository,
        Mock<IMaintenanceServiceRepository> maintenanceServiceRepository,
        Mock<IUserRepository> userRepository) =>
        new(
            serviceRequestRepository.Object,
            maintenanceServiceRepository.Object,
            userRepository.Object,
            Mock.Of<IOrderServiceReportGenerator>(),
            Mock.Of<IReceiptReportGenerator>(),
            Mock.Of<IEmailService>());

    private static (ServiceRequestService Service, Mock<IServiceRequestRepository> Repository)
        CreateUpdateService(ServiceRequest serviceRequest, MaintenanceServiceEntity selectedService)
    {
        var serviceRequestRepository = new Mock<IServiceRequestRepository>();
        serviceRequestRepository
            .Setup(repository => repository.GetById(serviceRequest.Id))
            .ReturnsAsync(serviceRequest);
        var maintenanceServiceRepository = new Mock<IMaintenanceServiceRepository>();
        maintenanceServiceRepository
            .Setup(repository => repository.GetByIds(It.IsAny<List<int>>()))
            .ReturnsAsync([selectedService]);

        var service = CreateServiceRequestService(
            serviceRequestRepository,
            maintenanceServiceRepository,
            new Mock<IUserRepository>());
        return (service, serviceRequestRepository);
    }

    private static User CreateCustomer() =>
        new("Cliente Teste", "cliente@example.com", "password-hash", null, "52998224725", 0, 0, null);

    private static ServiceRequest CreateAssignedRequest(
        Guid technicianId,
        int serviceId,
        MaintenanceServiceCategories category = MaintenanceServiceCategories.ManutencaoCorretiva)
    {
        var serviceRequest = new ServiceRequest(
            Guid.NewGuid(),
            (EquipmentType)0,
            "Notebook",
            "Não liga");
        serviceRequest.AddItems([
            new ServiceRequestItem(
                serviceId,
                "Serviço teste",
                category,
                100)]);
        serviceRequest.AssignTechnician(technicianId);
        return serviceRequest;
    }

    private static ServiceRequest CreateFinishedRequest(
        Guid userId,
        Guid? technicianId = null,
        int? serviceId = null)
    {
        var serviceRequest = new ServiceRequest(
            userId,
            (EquipmentType)0,
            "Notebook",
            "Não liga");

        if (serviceId.HasValue)
        {
            serviceRequest.AddItems([
                new ServiceRequestItem(
                    serviceId.Value,
                    "Serviço teste",
                    MaintenanceServiceCategories.ManutencaoCorretiva,
                    100)]);
        }

        serviceRequest.AssignTechnician(technicianId ?? Guid.NewGuid());
        serviceRequest.ApproveBudget("127.0.0.1", "test-agent");
        serviceRequest.Finish();
        return serviceRequest;
    }

    private static MaintenanceServiceEntity CreateMaintenanceService(
        int id,
        MaintenanceServiceCategories category,
        decimal price = 100)
    {
        var service = new MaintenanceServiceEntity(
            "Diagnóstico Individual",
            "Avaliação individual do equipamento",
            price,
            category);
        SetProperty(service, nameof(MaintenanceServiceEntity.Id), id);
        return service;
    }

    private static void SetProperty<T>(T instance, string propertyName, object value)
    {
        typeof(T).GetProperty(propertyName)!.SetValue(instance, value);
    }
}
