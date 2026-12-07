using BLL.ViewModels.Auth;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Auth
{
    /// <summary>Only presence and shape; the password rules are Identity's (localized by LocalizedIdentityErrorDescriber).</summary>
    public class LoginVMValidator : AbstractValidator<LoginVM>
    {
        public LoginVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Login).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Password).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    public class RefreshTokenVMValidator : AbstractValidator<RefreshTokenVM>
    {
        public RefreshTokenVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.RefreshToken).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    public class ChangePasswordVMValidator : AbstractValidator<ChangePasswordVM>
    {
        public ChangePasswordVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.NewPassword).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    public class ForgotPasswordVMValidator : AbstractValidator<ForgotPasswordVM>
    {
        public ForgotPasswordVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage(_ => localizer["FieldRequired"])
                .EmailAddress().WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class ResetPasswordVMValidator : AbstractValidator<ResetPasswordVM>
    {
        public ResetPasswordVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Email).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Token).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.NewPassword).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
        }
    }
}
