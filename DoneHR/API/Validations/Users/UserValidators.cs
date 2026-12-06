using BLL.ViewModels.Users;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Users
{
    /// <summary>
    /// Shape only. The password rules and a taken user name or email are Identity's; unknown role ids
    /// and an unknown sortBy are refused by the service.
    /// </summary>
    public class GetUsersVMValidator : AbstractValidator<GetUsersVM>
    {
        private const int MaxPageSize = 100;

        public GetUsersVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.SortType)
                .Must(type => type is null || type.Equals("asc", StringComparison.OrdinalIgnoreCase) || type.Equals("desc", StringComparison.OrdinalIgnoreCase))
                .WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class AddUserVMValidator : AbstractValidator<AddUserVM>
    {
        public AddUserVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.UserName).UserName(localizer);
            RuleFor(x => x.Email).UserEmail(localizer);
            RuleFor(x => x.NameAr).PersonName(localizer);
            RuleFor(x => x.NameEn).PersonName(localizer);
            RuleFor(x => x.Password).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.PreferredLanguage).Language(localizer);
            RuleForEach(x => x.RoleIds).NotEmpty().WithMessage(_ => localizer["UnknownRole"]);
        }
    }

    public class EditUserVMValidator : AbstractValidator<EditUserVM>
    {
        public EditUserVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Email).UserEmail(localizer);
            RuleFor(x => x.NameAr).PersonName(localizer);
            RuleFor(x => x.NameEn).PersonName(localizer);
            RuleFor(x => x.PreferredLanguage).Language(localizer);
        }
    }

    public class SetUserActiveVMValidator : AbstractValidator<SetUserActiveVM>
    {
        public SetUserActiveVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    public class SetUserRolesVMValidator : AbstractValidator<SetUserRolesVM>
    {
        public SetUserRolesVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.UserId).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleForEach(x => x.RoleIds).NotEmpty().WithMessage(_ => localizer["UnknownRole"]);
        }
    }

    public class LinkEmployeeVMValidator : AbstractValidator<LinkEmployeeVM>
    {
        public LinkEmployeeVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.UserId).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    internal static class UserFieldRules
    {
        private const int UserNameMaxLength = 100;
        private const int EmailMaxLength = 256;
        private const int NameMaxLength = 200;
        private static readonly string[] Languages = ["ar", "en"];

        /// <summary>The allowed characters are Identity's (Program.cs); a name without "@" is never mistaken for an email at login.</summary>
        public static IRuleBuilderOptions<T, string> UserName<T>(this IRuleBuilder<T, string> rule, IStringLocalizer<SharedResource> localizer) =>
            rule.NotEmpty().WithMessage(_ => localizer["FieldRequired"])
                .MaximumLength(UserNameMaxLength).WithMessage(_ => localizer["InvalidFieldValue"]);

        public static IRuleBuilderOptions<T, string> UserEmail<T>(this IRuleBuilderInitial<T, string> rule, IStringLocalizer<SharedResource> localizer) =>
            rule.Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage(_ => localizer["FieldRequired"])
                .MaximumLength(EmailMaxLength).WithMessage(_ => localizer["InvalidEmail"])
                .EmailAddress().WithMessage(_ => localizer["InvalidEmail"]);

        public static IRuleBuilderOptions<T, string> PersonName<T>(this IRuleBuilder<T, string> rule, IStringLocalizer<SharedResource> localizer) =>
            rule.NotEmpty().WithMessage(_ => localizer["FieldRequired"])
                .MaximumLength(NameMaxLength).WithMessage(_ => localizer["InvalidFieldValue"]);

        public static IRuleBuilderOptions<T, string> Language<T>(this IRuleBuilder<T, string> rule, IStringLocalizer<SharedResource> localizer) =>
            rule.Must(language => Languages.Contains(language)).WithMessage(_ => localizer["InvalidFieldValue"]);
    }
}
