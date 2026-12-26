using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WillianSuporte.Application.Interfaces;
using WillianSuporte.Application.Services;
using WillianSuporte.Communication.Requests.Auth;
using WillianSuporte.Communication.Requests.Login;
using WillianSuporte.Communication.Responses;
using WillianSuporte.Communication.Responses.Login;

namespace WillianSuporte.Api.Controllers.Auth
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : MainController
    {
        private readonly IAuthService _authService;
        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [EnableRateLimiting("auth")]
        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] RequestResetPasswordDto request)
        {
            await _authService.ResetPasswordAsync(request);
            return Ok(new { Message = "Sua senha foi redefinida com sucesso! Você já pode fazer login." });
        }

        [EnableRateLimiting("auth")]
        [HttpPost("confirm-email")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> ConfirmEmail([FromBody] RequestConfirmToken request)
        {
            await _authService.ConfirmEmailAsync(request.Token);
            return NoContent();
        }

        [EnableRateLimiting("auth")]
        [HttpPost("resend-confirmation")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> ResendEmailConfirmation([FromBody] RequestResendEmailConfirmation request)
        {
            await _authService.ResendEmailConfirmationAsync(request.Email);
            return Ok(new { Message = "Se houver uma conta pendente para esse e-mail, enviaremos um novo link de confirmação." });
        }

        [EnableRateLimiting("auth")]
        [HttpPost("confirm-email-change")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> ConfirmEmailChange([FromBody] RequestConfirmToken request)
        {
            await _authService.ConfirmEmailChangeAsync(request.Token);
            return NoContent();
        }

        [EnableRateLimiting("auth")]
        [HttpPost("confirm-password-change")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> ConfirmPasswordChange([FromBody] RequestConfirmToken request)
        {
            await _authService.ConfirmPasswordChangeAsync(request.Token);
            return NoContent();
        }

        [EnableRateLimiting("auth")]
        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> Login([FromBody] RequestLogin request)
        {
            var response = await _authService.LoginAsync(request);
            Response.Cookies.Append("refreshToken", response.RefreshToken, BuildRefreshTokenCookieOptions(includeExpires: true));
            return Ok(new
            {
                response.Name,
                response.Token,
                response.RefreshToken
            });

        }

        [HttpPost("logout")]
        [Authorize]
        [ProducesResponseType(typeof(ResponseLogin), StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> Logout()
        {
            var token = GetCookieToken();
            if (token is null)
            {
                return Unauthorized();
            }
            await _authService.LogoutAsync(token);
            Response.Cookies.Delete("refreshToken", BuildRefreshTokenCookieOptions(includeExpires: false));
            return NoContent();
        }

        [EnableRateLimiting("auth")]
        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<IActionResult> RefreshToken()
        {
            var token = GetCookieToken();
            if (token is null)
            {
                return BadRequest();
            }
            var response = await _authService.TokenRefresh(token);
            Response.Cookies.Append("refreshToken", response.RefreshToken, BuildRefreshTokenCookieOptions(includeExpires: true));
            return Ok(new
            {
                response.Token
            });
        }

        [EnableRateLimiting("auth")]
        [HttpPut("update-password/me")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status202Accepted)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdatePassword([FromBody] RequestUpdatePassword request)
        {
            var userId = GetUserId();
            await _authService.UpdatePasswordMeAsync(userId, request);

            return Accepted(new { Message = "Enviamos um link de confirmação para o e-mail cadastrado." });
        }

        [EnableRateLimiting("auth")]
        [HttpPut("update-email/me")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status202Accepted)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ResponseError), StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> UpdateEmail([FromBody] RequestChangeEmail request)
        {
            var userId = GetUserId();
            await _authService.RequestEmailChangeAsync(userId, request);
            return Accepted(new { Message = "Enviamos um link de confirmação para o novo e-mail." });
        }
        private string? GetCookieToken()
        {
            if (Request.Cookies.TryGetValue("refreshToken", out var cookieToken))
            {
                return cookieToken;
            }
            return null;
        }

        private CookieOptions BuildRefreshTokenCookieOptions(bool includeExpires)
        {
            var isHttps = Request.IsHttps;
            var options = new CookieOptions
            {
                HttpOnly = true,
                Secure = isHttps,
                SameSite = isHttps ? SameSiteMode.None : SameSiteMode.Lax
            };

            if (includeExpires)
            {
                options.Expires = DateTime.UtcNow.AddDays(7);
            }

            return options;
        }

        [EnableRateLimiting("auth")]
        [HttpPut("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] RequestForgotPassword request)
        {
            await _authService.ForgotPasswordAsync(request.Email);
            return Ok(new { Message = "Se o e-mail estiver cadastrado, você receberá um link de redefinição em breve." });
        }
    }
}
