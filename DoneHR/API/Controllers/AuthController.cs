using BLL.Services;
using BLL.ViewModels.Auth;
using Helper;
using Helper.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace API.Controllers
{
    /// <summary>Login and passwords. Every action needs a token except Login, RefreshToken, ForgotPassword and ResetPassword.</summary>
    [ApiController]
    [Route("api/[controller]/[action]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _auth;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public AuthController(IAuthService auth, IStringLocalizer<SharedResource> localizer)
        {
            _auth = auth;
            _localizer = localizer;
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<RequestResponse<AuthResultVM>> Login(LoginVM model) =>
            Succeeded(await _auth.LoginAsync(model), "LoginSucceeded");

        [AllowAnonymous]
        [HttpPost]
        public async Task<RequestResponse<AuthResultVM>> RefreshToken(RefreshTokenVM model) =>
            Succeeded(await _auth.RefreshTokenAsync(model), "TokenRefreshed");

        [HttpPost]
        public async Task<RequestResponse> Logout()
        {
            await _auth.LogoutAsync();
            return new RequestResponse(isDone: true) { Message = _localizer["LoggedOut"] };
        }

        [HttpPost]
        public async Task<RequestResponse<AuthResultVM>> ChangePassword(ChangePasswordVM model) =>
            Succeeded(await _auth.ChangePasswordAsync(model), "PasswordChanged");

        [AllowAnonymous]
        [HttpPost]
        public async Task<RequestResponse> ForgotPassword(ForgotPasswordVM model)
        {
            await _auth.ForgotPasswordAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["ResetLinkSent"] };
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<RequestResponse> ResetPassword(ResetPasswordVM model)
        {
            await _auth.ResetPasswordAsync(model);
            return new RequestResponse(isDone: true) { Message = _localizer["PasswordReset"] };
        }

        private RequestResponse<AuthResultVM> Succeeded(AuthResultVM result, string messageKey) =>
            new() { IsDone = true, Message = _localizer[messageKey], Data = result };
    }
}
