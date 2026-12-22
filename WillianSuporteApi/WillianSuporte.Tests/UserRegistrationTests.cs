using Microsoft.Extensions.Configuration;
using Moq;
using WillianSuporte.Application.Services;
using WillianSuporte.Communication.Requests.User;
using WillianSuporte.Domain.CepValidation;
using WillianSuporte.Domain.Communication;
using WillianSuporte.Domain.Entities;
using WillianSuporte.Domain.Enums;
using WillianSuporte.Domain.Repositories;
using WillianSuporte.Domain.Security.Cryptography;

namespace WillianSuporte.Tests;

public class UserRegistrationTests
{
    [Fact]
    public async Task RegisterUser_WithoutOptionalContactData_CreatesPendingAccountAndSendsConfirmation()
    {
        var userRepository = new Mock<IUserRepository>();
        var passwordEncrypter = new Mock<IPasswordEncrypter>();
        var cepValidator = new Mock<ICepValidator>();
        var emailService = new Mock<IEmailService>();
        var refreshTokenRepository = new Mock<IRefreshTokenRepository>();
        var configuration = new Mock<IConfiguration>();
        User? createdUser = null;
        string? confirmationLink = null;

        userRepository
            .Setup(repository => repository.ExistUserWithEmail("cliente@example.com", null))
            .ReturnsAsync(false);
        passwordEncrypter.Setup(encrypter => encrypter.Encrypt("SenhaSegura123")).Returns("hashed-password");
        userRepository
            .Setup(repository => repository.Add(It.IsAny<User>()))
            .Callback<User>(user => createdUser = user)
            .Returns(Task.CompletedTask);
        emailService
            .Setup(service => service.SendWelcomeConfirmationAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .Callback<string, string, string>((_, _, link) => confirmationLink = link)
            .Returns(Task.CompletedTask);
        configuration.SetupGet(config => config["Frontend:BaseUrl"]).Returns("https://app.example.com/");

        var userService = new UserService(
            userRepository.Object,
            refreshTokenRepository.Object,
            passwordEncrypter.Object,
            cepValidator.Object,
            emailService.Object,
            configuration.Object);

        var result = await userService.RegisterUser(new RequestRegisterUser
        {
            Name = "Cliente Teste",
            Email = "cliente@example.com",
            Password = "SenhaSegura123"
        });

        Assert.NotNull(createdUser);
        Assert.False(createdUser.IsEmailConfirmed);
        Assert.Null(createdUser.PhoneNumber);
        Assert.Null(createdUser.CPF);
        Assert.Null(createdUser.Address);
        Assert.Equal(UserTokenPurpose.EmailConfirmation, Assert.Single(createdUser.Tokens).Purpose);
        Assert.Equal("Cliente Teste", result.Name);
        Assert.Equal("cliente@example.com", result.Email);
        Assert.True(result.EmailConfirmationRequired);
        Assert.StartsWith("https://app.example.com/confirmar-email?token=", confirmationLink);
        cepValidator.Verify(validator => validator.IsValidCepAsync(It.IsAny<string>()), Times.Never);
    }
}
