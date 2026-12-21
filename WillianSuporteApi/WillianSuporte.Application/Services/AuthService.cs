using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WillianSuporte.Application.Interfaces;
using WillianSuporte.Application.Mappers;
using WillianSuporte.Communication.Requests.Auth;
using WillianSuporte.Communication.Requests.Login;
using WillianSuporte.Communication.Responses.Login;
using WillianSuporte.Domain.Communication;
using WillianSuporte.Domain.Entities;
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
            var tokenEntity = user.GeneratePasswordResetToken(15);
            await _userRepository.Update(user);
            string resetLink = $"{_frontendBaseUrl.TrimEnd('/')}/resetar-senha?token={Uri.EscapeDataString(tokenEntity.Token)}";
            await _emailService.SendPasswordResetAsync(user.Email, user.Name, resetLink);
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
            var user = await _userRepository.GetByResetTokenAsync(request.Token);

            if (user == null)
            {
                throw new NotFoundException("Token de recuperação inválido ou inexistente.");
            }

            var tokenEntity = user.Tokens.FirstOrDefault(t => t.Token == request.Token);

            if (tokenEntity == null || !tokenEntity.IsValid())
            {
                throw new UnprocessableEntityException("O link de recuperação expirou ou já foi utilizado.");
            }

            string newHashedPassword = _passwordEncrypter.Encrypt(request.NewPassword);

            user.UpdatePassword(newHashedPassword);
            tokenEntity.MarkAsUsed();

            await _userRepository.Update(user);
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

            refreshToken.Revoke();
            await _refreshTokenRepository.Update(refreshToken);

            var user = refreshToken.User;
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
            user.UpdatePassword(newPasswordHash);
            await _userRepository.Update(user);
            await _refreshTokenRepository.RevokeAllByUserId(user.Id);
        }

    }
}
