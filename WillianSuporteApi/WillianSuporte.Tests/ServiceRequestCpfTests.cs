using Moq;
using WillianSuporte.Application.Services;
using WillianSuporte.Communication.Requests.ServiceRequest;
using WillianSuporte.Domain.Communication;
using WillianSuporte.Domain.Entities;
using WillianSuporte.Domain.Repositories;
using WillianSuporte.Domain.PdfGenerator;
using WillianSuporte.Exception.ExceptionBase;

namespace WillianSuporte.Tests;

public class ServiceRequestCpfTests
{
    [Fact]
    public async Task CreateServiceRequest_WithoutCustomerCpf_IsRejected()
    {
        var userId = Guid.NewGuid();
        var userRepository = new Mock<IUserRepository>();
        var serviceRequestRepository = new Mock<IServiceRequestRepository>();
        userRepository
            .Setup(repository => repository.GetById(userId))
            .ReturnsAsync(new User("Cliente Teste", "cliente@example.com", "password-hash", null, null, 0, 0, null));

        var service = new ServiceRequestService(
            serviceRequestRepository.Object,
            Mock.Of<IMaintenanceServiceRepository>(),
            userRepository.Object,
            Mock.Of<IOrderServiceReportGenerator>(),
            Mock.Of<IReceiptReportGenerator>(),
            Mock.Of<IEmailService>());

        var exception = await Assert.ThrowsAsync<ErrorOnValidationException>(
            () => service.CreateServiceRequest(
                new RequestCreateServiceRequest
                {
                    BrandModel = "Notebook",
                    ReportedProblem = "Não liga"
                },
                userId));

        Assert.Equal(
            "Informe seu CPF no cadastro antes de criar uma solicitação de serviço.",
            Assert.Single(exception.GetErrors()));
        serviceRequestRepository.Verify(
            repository => repository.TryAdd(It.IsAny<ServiceRequest>()),
            Times.Never);
    }
}
