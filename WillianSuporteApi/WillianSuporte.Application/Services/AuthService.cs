using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WillianSuporte.Application.Interfaces;
using WillianSuporte.Application.Mappers;
using WillianSuporte.Communication.Requests.Auth;
using WillianSuporte.Communication.Requests.Login;
using WillianSuporte.Communication.Responses.Login;
using WillianSuporte.Domain.Communication;
using WillianSuporte.Domain.Entities;
using WillianSuporte.Domain.Enums;
using WillianSuporte.Domain.Repositories;
using WillianSuporte.Domain.Security.Cryptography;
using WillianSuporte.Domain.Security.Tokens;
using WillianSuporte.Exception.ExceptionBase;

namespace WillianSuporte.Application.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordEncrypter _passwordEncrypter;
        private readonly ITokenGenerator _tokenGenerator;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IEmailService _emailService;
        private readonly ILogger<AuthService> _logger;
        private readonly string _frontendBaseUrl;

        public AuthService(IUserRepository userRepository, IPasswordEncrypter passwordEncrypter, ITokenGenerator tokenGenerator, IRefreshTokenRepository refreshTokenRepository, ILogger<AuthService> logger, IEmailService emailService, IConfiguration configuration)
        {
            _userRepository = userRepository;
            _passwordEncrypter = passwordEncrypter;
            _tokenGenerator = tokenGenerator;
            _refreshTokenRepository = refreshTokenRepository;
            _logger = logger;
            _emailService = emailService;
            _frontendBaseUrl = configuration["Frontend:BaseUrl"]
                ?? throw new InvalidOperationException("A configuração Frontend:BaseUrl é obrigatória.");
        }

        public async Task ForgotPasswordAsync(string email)
        {
            var user = await _userRepository.GetByEmail(email);
            if (user == null)
            {
                return;
            }
            await _userRepository.InvalidateTokensAsync(user.Id, UserTokenPurpose.PasswordReset);
            var tokenEntity = user.GeneratePasswordResetToken(15);
            await _userRepository.Update(user);
            string resetLink = $"{_frontendBaseUrl.TrimEnd('/')}/resetar-senha?token={Uri.EscapeDataString(tokenEntity.Token)}";
            await _emailService.SendPasswordResetAsync(user.Email, user.Name, resetLink);
        }

        public async Task ConfirmEmailAsync(string token)
        {
            var (user, tokenEntity) = await GetValidTokenAsync(token, UserTokenPurpose.EmailConfirmation);
            user.ConfirmEmail();
            tokenEntity.MarkAsUsed();
            await _userRepository.Update(user);
        }

        public async Task ResendEmailConfirmationAsync(string email)
        {
            var user = await _userRepository.GetByEmail(email);
            if (user is null || user.IsEmailConfirmed || !user.IsActive)
            {
                return;
            }

            await _userRepository.InvalidateTokensAsync(user.Id, UserTokenPurpose.EmailConfirmation);
            var token = user.GenerateEmailConfirmationToken();
            await _userRepository.Update(user);

            var confirmationLink = $"{_frontendBaseUrl.TrimEnd('/')}/confirmar-email?token={Uri.EscapeDataString(token.Token)}";
            await _emailService.SendWelcomeConfirmationAsync(user.Email, user.Name, confirmationLink);
        }

        public async Task RequestEmailChangeAsync(Guid userId, RequestChangeEmail request)
        {
            var user = await _userRepository.GetById(userId)
                ?? throw new NotFoundException("Usuário não encontrado.");

            if (!user.IsActive)
            {
                throw new UnprocessableEntityException("Usuário inativo.");
            }

            if (!_passwordEncrypter.Verify(request.CurrentPassword, user.PasswordHash))
            {
                throw new UnauthorizedException("Senha atual incorreta.");
            }

            var normalizedEmail = request.NewEmail.Trim();
            if (string.Equals(normalizedEmail, user.Email, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnprocessableEntityException("O novo e-mail deve ser diferente do atual.");
            }

            if (await _userRepository.ExistUserWithEmail(normalizedEmail, user.Id))
            {
                throw new RequestConflictException("Email já cadastrado.");
            }

            await _userRepository.InvalidateTokensAsync(user.Id, UserTokenPurpose.EmailChange);
            var token = user.GenerateEmailChangeToken(normalizedEmail);
            await _userRepository.Update(user);

            var confirmationLink = $"{_frontendBaseUrl.TrimEnd('/')}/confirmar-alteracao-email?token={Uri.EscapeDataString(token.Token)}";
            await _emailService.SendEmailChangeConfirmationAsync(normalizedEmail, user.Name, confirmationLink);
        }

        public async Task ConfirmEmailChangeAsync(string token)
        {
            var (user, tokenEntity) = await GetValidTokenAsync(token, UserTokenPurpose.EmailChange);
            var newEmail = tokenEntity.PendingEmail
                ?? throw new UnprocessableEntityException("Solicitação de alteração de e-mail inválida.");

            if (await _userRepository.ExistUserWithEmail(newEmail, user.Id))
            {
                throw new RequestConflictException("Email já cadastrado.");
            }

            user.UpdateEmail(newEmail);
            tokenEntity.MarkAsUsed();
            await _userRepository.Update(user);
        }

        public async Task ConfirmPasswordChangeAsync(string token)
        {
            var (user, tokenEntity) = await GetValidTokenAsync(token, UserTokenPurpose.PasswordChange);
            var newPasswordHash = tokenEntity.PendingPasswordHash
                ?? throw new UnprocessableEntityException("Solicitação de alteração de senha inválida.");

            user.UpdatePassword(newPasswordHash);
            tokenEntity.MarkAsUsed();
            await _userRepository.Update(user);
            await _refreshTokenRepository.RevokeAllByUserId(user.Id);
        }

        public async Task<ResponseLogin> LoginAsync(RequestLogin request)
        {
            var user = await _userRepository.GetByEmail(request.Email);
            if (user is null)
            {
                _logger.LogWarning("Falha de login para o usuário {Email}. Usuário não encontrado.", request.Email);
                throw new InvalidLoginException("Usuário/Senha incorreta.");
            }

            if (!user.IsActive)
            {
                _logger.LogWarning("Falha de login para o usuário {Email}. Usuário inativo.", request.Email);
                throw new UnprocessableEntityException("Usuário inativo. Entre em contato com o administrador do sistema.");
            }
            var passwordMatch = _passwordEncrypter.Verify(request.Password, user.PasswordHash);

            if (!passwordMatch)
            {
                _logger.LogWarning("Falha de login para o usuário {Email}. Senha incorreta.", request.Email);
                throw new InvalidLoginException("Usuário/Senha incorreta.");
            }

            if (!user.IsEmailConfirmed)
            {
                throw new UnprocessableEntityException("Confirme seu e-mail antes de entrar.");
            }

            var accessToken = _tokenGenerator.GenerateToken(user);
            var refreshTokenString = _tokenGenerator.GenerateRefreshToken();
            var refreshTokenEntity = new RefreshToken(refreshTokenString, DateTime.UtcNow.AddDays(7), user.Id);
            await _refreshTokenRepository.Add(refreshTokenEntity);

            var response = UserMapper.ToResponseLogin(user, accessToken, refreshTokenString);
            return response;
        }
        public async Task LogoutAsync(string cookieToken)
        {
            var refreshToken = await _refreshTokenRepository.GetByToken(cookieToken) ?? throw new NotFoundException("Token de atualização não encontrado.");
            if (refreshToken.IsExpired || !refreshToken.IsActive)
            {
                throw new UnprocessableEntityException("Sessão expirada ou inativa.");
            }
            refreshToken.Revoke();
            await _refreshTokenRepository.Update(refreshToken);
        }

        public async Task ResetPasswordAsync(RequestResetPasswordDto request)
        {
            var user = await _userRepository.GetByTokenAsync(request.Token);

            if (user == null)
            {
                throw new NotFoundException("Token de recuperação inválido ou inexistente.");
            }

            var tokenEntity = user.Tokens.FirstOrDefault(t => t.Token == request.Token);

            if (tokenEntity == null || tokenEntity.Purpose != UserTokenPurpose.PasswordReset || !tokenEntity.IsValid())
            {
                throw new UnprocessableEntityException("O link de recuperação expirou ou já foi utilizado.");
            }

            string newHashedPassword = _passwordEncrypter.Encrypt(request.NewPassword);

            user.UpdatePassword(newHashedPassword);
            tokenEntity.MarkAsUsed();

            await _userRepository.Update(user);
            await _refreshTokenRepository.RevokeAllByUserId(user.Id);
        }

        public async Task<ResponseLogin> TokenRefresh(string cookieToken)
        {
            var refreshToken = await _refreshTokenRepository.GetByTokenWithUser(cookieToken)
                ?? throw new UnauthorizedException("Token de atualização inválido.");

            if (refreshToken.IsRevoked)
            {
                await _refreshTokenRepository.RevokeAllByUserId(refreshToken.UserId);
                throw new UnauthorizedException("Tentativa de reutilização de token detectada. Todas as sessões foram encerradas por segurança.");
            }

            if (refreshToken.IsExpired)
            {
                throw new UnauthorizedException("Sessão expirada. Faça login novamente.");
            }

            var user = refreshToken.User;
            if (!user.IsActive)
            {
                await _refreshTokenRepository.RevokeAllByUserId(user.Id);
                throw new UnauthorizedException("Usuário inativo. Entre em contato com o administrador do sistema.");
            }

            refreshToken.Revoke();
            await _refreshTokenRepository.Update(refreshToken);

            var newAccessToken = _tokenGenerator.GenerateToken(user);
            var newRefreshTokenString = _tokenGenerator.GenerateRefreshToken();

            var newRefreshTokenEntity = new RefreshToken(
                newRefreshTokenString,
                DateTime.UtcNow.AddDays(7),
                user.Id
            );
            await _refreshTokenRepository.Add(newRefreshTokenEntity);

            return UserMapper.ToResponseLogin(user, newAccessToken, newRefreshTokenString);
        }

        public async Task UpdatePasswordMeAsync(Guid userId, RequestUpdatePassword request)
        {
            var user = await _userRepository.GetById(userId) ?? throw new NotFoundException("Usuário não encontrado.");
            var currentPasswordHash = _passwordEncrypter.Verify(request.CurrentPassword, user.PasswordHash);
            if (!currentPasswordHash)
                throw new UnauthorizedException("Senha incorreta.");

            if (request.NewPassword != request.ConfirmNewPassword)
                throw new UnprocessableEntityException("A nova senha e a confirmação da nova senha não coincidem.");

            if (request.CurrentPassword == request.NewPassword)
                throw new UnprocessableEntityException("A nova senha deve ser diferente da senha atual.");

            var newPasswordHash = _passwordEncrypter.Encrypt(request.NewPassword);
            await _userRepository.InvalidateTokensAsync(user.Id, UserTokenPurpose.PasswordChange);
            var token = user.GeneratePasswordChangeToken(newPasswordHash);
            await _userRepository.Update(user);

            var confirmationLink = $"{_frontendBaseUrl.TrimEnd('/')}/confirmar-alteracao-senha?token={Uri.EscapeDataString(token.Token)}";
            await _emailService.SendPasswordChangeConfirmationAsync(user.Email, user.Name, confirmationLink);
        }

        private async Task<(User User, UserToken Token)> GetValidTokenAsync(string token, UserTokenPurpose purpose)
        {
            var user = await _userRepository.GetByTokenAsync(token)
                ?? throw new NotFoundException("Token inválido ou inexistente.");

            var tokenEntity = user.Tokens.FirstOrDefault(item => item.Token == token);
            if (tokenEntity is null || tokenEntity.Purpose != purpose || !tokenEntity.IsValid())
            {
                throw new UnprocessableEntityException("O link expirou, já foi utilizado ou não corresponde a esta operação.");
            }

            return (user, tokenEntity);
        }
    }
}
