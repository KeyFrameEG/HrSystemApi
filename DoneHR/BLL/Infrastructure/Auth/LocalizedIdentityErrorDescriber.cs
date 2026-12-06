using Helper.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;

namespace BLL.Infrastructure.Auth
{
    /// <summary>Identity's errors (password rules, duplicates, invalid token) with SharedResource messages in the request language.</summary>
    public class LocalizedIdentityErrorDescriber : IdentityErrorDescriber
    {
        private readonly IStringLocalizer<SharedResource> _localizer;

        public LocalizedIdentityErrorDescriber(IStringLocalizer<SharedResource> localizer)
        {
            _localizer = localizer;
        }

        public override IdentityError DefaultError() => Error(nameof(DefaultError), "BusinessConflict");
        public override IdentityError ConcurrencyFailure() => Error(nameof(ConcurrencyFailure), "ConcurrencyFailure");
        public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "PasswordMismatch");
        public override IdentityError InvalidToken() => Error(nameof(InvalidToken), "ResetLinkInvalid");
        public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), "InvalidUserName");
        public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), "InvalidEmail");
        public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), "DuplicateUserName");
        public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), "DuplicateEmail");
        public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), "PasswordTooShort", length);
        public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Error(nameof(PasswordRequiresUniqueChars), "PasswordRequiresUniqueChars", uniqueChars);
        public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), "PasswordRequiresNonAlphanumeric");
        public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "PasswordRequiresDigit");
        public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), "PasswordRequiresLower");
        public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), "PasswordRequiresUpper");

        private IdentityError Error(string code, string key, params object[] arguments) =>
            new() { Code = code, Description = _localizer[key, arguments] };
    }
}
