using BLL.ViewModels.Auth;
using Helper;

namespace BLL.Services
{
    public interface IAuthService : IScopedService
    {
        Task<AuthResultVM> LoginAsync(LoginVM model);
        Task<AuthResultVM> RefreshTokenAsync(RefreshTokenVM model);
        Task LogoutAsync();
        Task<AuthResultVM> ChangePasswordAsync(ChangePasswordVM model);
        Task ForgotPasswordAsync(ForgotPasswordVM model);
        Task ResetPasswordAsync(ResetPasswordVM model);
    }
}
