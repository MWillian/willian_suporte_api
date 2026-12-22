using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using WillianSuporte.Application.Services;
using WillianSuporte.Communication.Requests.Auth;
using WillianSuporte.Communication.Requests.Login;
using WillianSuporte.Domain.Communication;
using WillianSuporte.Domain.Entities;
using WillianSuporte.Domain.Enums;
using WillianSuporte.Domain.Repositories;
using WillianSuporte.Domain.Security.Cryptography;
using WillianSuporte.Domain.Security.Tokens;
using WillianSuporte.Exception.ExceptionBase;

namespace WillianSuporte.Tests;

public class AuthFlowTests
{
    private const string Email = "cliente@example.com";
    private const string Password = "SenhaSegura123";
    private const string PasswordHash = "password-hash";

    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IPasswordEncrypter> _passwordEncrypter = new();
    private readonly Mock<ITokenGenerator> _tokenGenerator = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepository = new();
    private readonly Mock<IEmailService> _emailService = new();
    private readonly Mock<ILogger<AuthService>> _logger = new();

    [Fact]
    public async Task Login_ConfirmedUserWithValidPassword_ReturnsTokensAndStoresRefreshToken()
    {
        var user = CreateUser(emailConfirmed: true);
        RefreshToken? storedRefreshToken = null;
        var now = DateTime.UtcNow;

        _userRepository.Setup(repository => repository.GetByEmail(Email)).ReturnsAsync(user);
        _passwordEncrypter.Setup(encrypter => encrypter.Verify(Password, PasswordHash)).Returns(true);
        _tokenGenerator.Setup(generator => generator.GenerateToken(user)).Returns("access-token");
        _tokenGenerator.Setup(generator => generator.GenerateRefreshToken()).Returns("refresh-token");
        _refreshTokenRepository
            .Setup(repository => repository.Add(It.IsAny<RefreshToken>()))
            .Callback<RefreshToken>(token => storedRefreshToken = token)
            .Returns(Task.CompletedTask);

        var result = await CreateService().LoginAsync(new RequestLogin { Email = Email, Password = Password });

        Assert.Equal(user.Name, result.Name);
        Assert.Equal("access-token", result.Token);
        Assert.Equal("refresh-token", result.RefreshToken);
        Assert.NotNull(storedRefreshToken);
        Assert.Equal(user.Id, storedRefreshToken.UserId);
        Assert.Equal("refresh-token", storedRefreshToken.Token);
        Assert.False(storedRefreshToken.IsRevoked);
        Assert.InRange(storedRefreshToken.ExpiresAt, now.AddDays(7), DateTime.UtcNow.AddDays(7).AddSeconds(1));
        _refreshTokenRepository.Verify(repository => repository.Add(It.IsAny<RefreshToken>()), Times.Once);
    }

    [Fact]
    public async Task Login_UnconfirmedUserWithValidPassword_IsRejectedWithoutIssuingTokens()
    {
        var user = CreateUser(emailConfirmed: false);
        _userRepository.Setup(repository => repository.GetByEmail(Email)).ReturnsAsync(user);
        _passwordEncrypter.Setup(encrypter => encrypter.Verify(Password, PasswordHash)).Returns(true);

        var exception = await Assert.ThrowsAsync<UnprocessableEntityException>(
            () => CreateService().LoginAsync(new RequestLogin { Email = Email, Password = Password }));

        Assert.Equal("Confirme seu e-mail antes de entrar.", Assert.Single(exception.GetErrors()));
        _tokenGenerator.Verify(generator => generator.GenerateToken(It.IsAny<User>()), Times.Never);
        _refreshTokenRepository.Verify(repository => repository.Add(It.IsAny<RefreshToken>()), Times.Never);
    }

    [Fact]
    public async Task Login_InactiveUser_IsRejectedBeforePasswordVerification()
    {
        var user = CreateUser(emailConfirmed: true);
        user.Deactivate(user);
        _userRepository.Setup(repository => repository.GetByEmail(Email)).ReturnsAsync(user);

        await Assert.ThrowsAsync<UnprocessableEntityException>(
            () => CreateService().LoginAsync(new RequestLogin { Email = Email, Password = Password }));

        _passwordEncrypter.Verify(encrypter => encrypter.Verify(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _refreshTokenRepository.Verify(repository => repository.Add(It.IsAny<RefreshToken>()), Times.Never);
    }

    [Fact]
    public async Task Login_InvalidPassword_UsesGenericCredentialError()
    {
        var user = CreateUser(emailConfirmed: true);
        _userRepository.Setup(repository => repository.GetByEmail(Email)).ReturnsAsync(user);
        _passwordEncrypter.Setup(encrypter => encrypter.Verify(Password, PasswordHash)).Returns(false);

        await Assert.ThrowsAsync<InvalidLoginException>(
            () => CreateService().LoginAsync(new RequestLogin { Email = Email, Password = Password }));

        _tokenGenerator.Verify(generator => generator.GenerateToken(It.IsAny<User>()), Times.Never);
        _refreshTokenRepository.Verify(repository => repository.Add(It.IsAny<RefreshToken>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmEmail_ThenLogin_AllowsNewlyConfirmedUser()
    {
        var user = CreateUser(emailConfirmed: false);
        var confirmationToken = user.GenerateEmailConfirmationToken();
        _userRepository.Setup(repository => repository.GetByTokenAsync(confirmationToken.Token)).ReturnsAsync(user);
        _userRepository.Setup(repository => repository.Update(user)).Returns(Task.CompletedTask);

        var service = CreateService();
        await service.ConfirmEmailAsync(confirmationToken.Token);

        Assert.True(user.IsEmailConfirmed);
        Assert.False(confirmationToken.IsValid());

        _userRepository.Setup(repository => repository.GetByEmail(Email)).ReturnsAsync(user);
        _passwordEncrypter.Setup(encrypter => encrypter.Verify(Password, PasswordHash)).Returns(true);
        _tokenGenerator.Setup(generator => generator.GenerateToken(user)).Returns("access-token");
        _tokenGenerator.Setup(generator => generator.GenerateRefreshToken()).Returns("refresh-token");
        _refreshTokenRepository.Setup(repository => repository.Add(It.IsAny<RefreshToken>())).Returns(Task.CompletedTask);

        var result = await service.LoginAsync(new RequestLogin { Email = Email, Password = Password });

        Assert.Equal("access-token", result.Token);
        _refreshTokenRepository.Verify(repository => repository.Add(It.IsAny<RefreshToken>()), Times.Once);
    }

    [Fact]
    public async Task ConfirmEmail_RejectsTokenForAnotherPurpose()
    {
        var user = CreateUser(emailConfirmed: false);
        var resetToken = user.GeneratePasswordResetToken(15);
        _userRepository.Setup(repository => repository.GetByTokenAsync(resetToken.Token)).ReturnsAsync(user);

        await Assert.ThrowsAsync<UnprocessableEntityException>(
            () => CreateService().ConfirmEmailAsync(resetToken.Token));

        Assert.False(user.IsEmailConfirmed);
        _userRepository.Verify(repository => repository.Update(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task ResetPassword_RevokesAllRefreshTokens()
    {
        var user = CreateUser(emailConfirmed: true);
        var resetToken = user.GeneratePasswordResetToken(15);
        _userRepository
            .Setup(repository => repository.GetByTokenAsync(resetToken.Token))
            .ReturnsAsync(user);
        _userRepository.Setup(repository => repository.Update(user)).Returns(Task.CompletedTask);
        _passwordEncrypter.Setup(encrypter => encrypter.Encrypt("NovaSenhaSegura123")).Returns("new-password-hash");

        await CreateService().ResetPasswordAsync(new RequestResetPasswordDto
        {
            Token = resetToken.Token,
            NewPassword = "NovaSenhaSegura123"
        });

        Assert.False(resetToken.IsValid());
        _refreshTokenRepository.Verify(
            repository => repository.RevokeAllByUserId(user.Id),
            Times.Once);
    }

    [Fact]
    public async Task TokenRefresh_InactiveUserRevokesSessionsAndIsRejected()
    {
        var user = CreateUser(emailConfirmed: true);
        user.Deactivate(user);
        var refreshToken = new RefreshToken("refresh-token", DateTime.UtcNow.AddDays(1), user.Id);
        typeof(RefreshToken).GetProperty(nameof(RefreshToken.User))!.SetValue(refreshToken, user);
        _refreshTokenRepository
            .Setup(repository => repository.GetByTokenWithUser(refreshToken.Token))
            .ReturnsAsync(refreshToken);

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => CreateService().TokenRefresh(refreshToken.Token));

        _refreshTokenRepository.Verify(
            repository => repository.RevokeAllByUserId(user.Id),
            Times.Once);
        _refreshTokenRepository.Verify(
            repository => repository.Update(It.IsAny<RefreshToken>()),
            Times.Never);
        _tokenGenerator.Verify(generator => generator.GenerateToken(It.IsAny<User>()), Times.Never);
    }

    private AuthService CreateService()
    {
        var configuration = new Mock<IConfiguration>();
        configuration.SetupGet(config => config["Frontend:BaseUrl"]).Returns("https://app.example.com");

        return new AuthService(
            _userRepository.Object,
            _passwordEncrypter.Object,
            _tokenGenerator.Object,
            _refreshTokenRepository.Object,
            _logger.Object,
            _emailService.Object,
            configuration.Object);
    }

    private static User CreateUser(bool emailConfirmed)
    {
        var user = new User("Cliente Teste", Email, PasswordHash, null, null, 0, 0, null);
        if (emailConfirmed)
        {
            user.ConfirmEmail();
        }

        return user;
    }
}
