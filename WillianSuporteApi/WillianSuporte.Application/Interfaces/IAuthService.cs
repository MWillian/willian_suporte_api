using WillianSuporte.Communication.Requests.Auth;
using WillianSuporte.Communication.Requests.Login;
using WillianSuporte.Communication.Responses.Login;

namespace WillianSuporte.Application.Interfaces
{
    public interface IAuthService
    {
        Task<ResponseLogin> LoginAsync(RequestLogin request);
        Task UpdatePasswordMeAsync(Guid userId, RequestUpdatePassword request);
        Task ConfirmEmailAsync(string token);
        Task ResendEmailConfirmationAsync(string email);
        Task RequestEmailChangeAsync(Guid userId, RequestChangeEmail request);
        Task ConfirmEmailChangeAsync(string token);
        Task ConfirmPasswordChangeAsync(string token);
        Task ForgotPasswordAsync(string email);
        Task LogoutAsync(string cookieToken);
        Task<ResponseLogin> TokenRefresh(string cookieToken);
        Task ResetPasswordAsync(RequestResetPasswordDto request);
    }
}
