namespace BLL.ViewModels.Auth
{
    /// <summary>Login takes the user name or the email in Login.</summary>
    public class LoginVM
    {
        public string Login { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class RefreshTokenVM
    {
        public string RefreshToken { get; set; } = string.Empty;
    }

    public class ChangePasswordVM
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    public class ForgotPasswordVM
    {
        public string Email { get; set; } = string.Empty;
    }

    /// <summary>Email and Token come from the reset link.</summary>
    public class ResetPasswordVM
    {
        public string Email { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    /// <summary>The answer of Login, RefreshToken and ChangePassword. Times are UTC.</summary>
    public class AuthResultVM
    {
        public string AccessToken { get; set; } = string.Empty;
        public DateTime AccessTokenExpiresAt { get; set; }
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime RefreshTokenExpiresAt { get; set; }
        public SignedInUserVM User { get; set; } = new();
    }

    public class SignedInUserVM
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string PreferredLanguage { get; set; } = string.Empty;
        public int? EmployeeId { get; set; }
        public IReadOnlyList<string> Roles { get; set; } = [];
        public IReadOnlyList<string> Permissions { get; set; } = [];
    }
}
