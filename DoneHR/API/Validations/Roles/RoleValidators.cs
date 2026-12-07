using BLL.ViewModels.Roles;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Roles
{
    /// <summary>Presence and length only; unknown permission keys and taken names are refused by the service.</summary>
    public class AddRoleVMValidator : AbstractValidator<AddRoleVM>
    {
        public AddRoleVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.NameAr).RoleName(localizer);
            RuleFor(x => x.NameEn).RoleName(localizer);
            RuleForEach(x => x.Permissions).NotEmpty().WithMessage(_ => localizer["UnknownPermission"]);
        }
    }

    public class EditRoleVMValidator : AbstractValidator<EditRoleVM>
    {
        public EditRoleVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.NameAr).RoleName(localizer);
            RuleFor(x => x.NameEn).RoleName(localizer);
        }
    }

    public class SetRolePermissionsVMValidator : AbstractValidator<SetRolePermissionsVM>
    {
        public SetRolePermissionsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.RoleId).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleForEach(x => x.Permissions).NotEmpty().WithMessage(_ => localizer["UnknownPermission"]);
        }
    }

    public class DeleteRoleVMValidator : AbstractValidator<DeleteRoleVM>
    {
        public DeleteRoleVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    internal static class RoleNameRules
    {
        private const int MaxLength = 200;

        public static IRuleBuilderOptions<T, string> RoleName<T>(this IRuleBuilder<T, string> rule, IStringLocalizer<SharedResource> localizer) =>
            rule.NotEmpty().WithMessage(_ => localizer["FieldRequired"])
                .MaximumLength(MaxLength).WithMessage(_ => localizer["InvalidFieldValue"]);
    }
}
