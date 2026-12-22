using Microsoft.Extensions.Configuration;
using Moq;
using WillianSuporte.Application.Services;
using WillianSuporte.Communication.Requests.User;
using WillianSuporte.Domain.CepValidation;
using WillianSuporte.Domain.Communication;
using WillianSuporte.Domain.Entities;
using WillianSuporte.Domain.Repositories;
using WillianSuporte.Domain.Security.Cryptography;
using WillianSuporte.Domain.ValueObjects;

namespace WillianSuporte.Tests;

public class UserProfileUpdateTests
{
    [Fact]
    public async Task UpdateUser_WhenOptionalFieldsAreOmitted_PreservesExistingValues()
    {
        var user = CreateUser();
        var (service, userRepository) = CreateService(user);

        await service.UpdateUser(user.Id, new RequestUpdateUser { Name = "Cliente Atualizado" });

        Assert.Equal("Cliente Atualizado", user.Name);
        Assert.Equal("11999999999", user.PhoneNumber?.Number);
        Assert.Equal("52998224725", user.CPF?.Number);
        Assert.Equal("Rua Original", user.Address?.Logradouro);
        userRepository.Verify(repository => repository.Update(user), Times.Once);
    }

    [Fact]
    public async Task UpdateUser_WhenOneAddressFieldIsProvided_PreservesOtherAddressFields()
    {
        var user = CreateUser();
        var (service, _) = CreateService(user);

        await service.UpdateUser(user.Id, new RequestUpdateUser { Cidade = "Campinas" });

        Assert.Equal("Campinas", user.Address?.Cidade);
        Assert.Equal("Rua Original", user.Address?.Logradouro);
        Assert.Equal("01001000", user.Address?.Cep);
    }

    [Fact]
    public async Task UpdateUser_WhenClearFlagsAreSet_ClearsOptionalValues()
    {
        var user = CreateUser();
        var (service, _) = CreateService(user);

        await service.UpdateUser(
            user.Id,
            new RequestUpdateUser
            {
                ClearPhoneNumber = true,
                ClearCpf = true,
                ClearAddress = true
            });

        Assert.Null(user.PhoneNumber);
        Assert.Null(user.CPF);
        Assert.Null(user.Address);
    }

    private static User CreateUser() =>
        new(
            "Cliente Original",
            "cliente@example.com",
            "password-hash",
            "11999999999",
            "52998224725",
            0,
            0,
            new Address("Rua Original", "10", "Centro", "São Paulo", "SP", "01001000"));

    private static (UserService Service, Mock<IUserRepository> Repository) CreateService(User user)
    {
        var userRepository = new Mock<IUserRepository>();
        userRepository.Setup(repository => repository.GetById(user.Id)).ReturnsAsync(user);
        userRepository.Setup(repository => repository.Update(user)).Returns(Task.CompletedTask);
        userRepository
            .Setup(repository => repository.ExistUserWithPhoneNumber(It.IsAny<string>(), user.Id))
            .ReturnsAsync(false);
        userRepository
            .Setup(repository => repository.ExistUserByCpf(It.IsAny<string>(), user.Id))
            .ReturnsAsync(false);

        var configuration = new Mock<IConfiguration>();
        configuration.SetupGet(config => config["Frontend:BaseUrl"]).Returns("https://app.example.com");
        var service = new UserService(
            userRepository.Object,
            Mock.Of<IRefreshTokenRepository>(),
            Mock.Of<IPasswordEncrypter>(),
            Mock.Of<ICepValidator>(),
            Mock.Of<IEmailService>(),
            configuration.Object);
        return (service, userRepository);
    }
}
