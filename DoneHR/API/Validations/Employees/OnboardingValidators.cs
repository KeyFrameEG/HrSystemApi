using BLL.ViewModels.Employees;
using DAL.Config.Employees;
using DAL.Entities.Employees;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Employees
{
    internal static class OnboardingRules
    {
        public const int MaxItems = 50;
        public const int MinOffsetDays = -90;
        public const int MaxOffsetDays = 365;
        public const int MaxPageSize = 100;
    }

    public class SaveOnboardingTemplateVMValidator : AbstractValidator<SaveOnboardingTemplateVM>
    {
        public SaveOnboardingTemplateVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Items).NotNull().WithMessage(_ => localizer["FieldRequired"])
                .Must(items => items.Count <= OnboardingRules.MaxItems).WithMessage(_ => localizer["InvalidFieldValue"])
                .Must(items => items.Where(i => i.Id != 0).GroupBy(i => i.Id).All(g => g.Count() == 1)).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleForEach(x => x.Items).SetValidator(new SaveOnboardingTemplateItemVMValidator(localizer));
        }
    }

    /// <summary>The user and the role are checked to exist by the service.</summary>
    public class SaveOnboardingTemplateItemVMValidator : AbstractValidator<SaveOnboardingTemplateItemVM>
    {
        public SaveOnboardingTemplateItemVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThanOrEqualTo(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.TitleAr).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(_ => localizer["FieldRequired"])
                .MaximumLength(OnboardingLengths.Title).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.TitleEn).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(_ => localizer["FieldRequired"])
                .MaximumLength(OnboardingLengths.Title).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.OwnerKind).Must(kind => Enum.GetNames<OnboardingOwnerKind>().Contains(kind)).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.OwnerUserId).Must(id => !string.IsNullOrWhiteSpace(id)).When(x => x.OwnerKind == nameof(OnboardingOwnerKind.User))
                .WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.OwnerRoleId).Must(id => !string.IsNullOrWhiteSpace(id)).When(x => x.OwnerKind == nameof(OnboardingOwnerKind.Role))
                .WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.OffsetDays).InclusiveBetween(OnboardingRules.MinOffsetDays, OnboardingRules.MaxOffsetDays).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class GetOnboardingChecklistVMValidator : AbstractValidator<GetOnboardingChecklistVM>
    {
        public GetOnboardingChecklistVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    /// <summary>The proof's type and size are checked by the file store; who may change the item, and a missing required proof, by the service.</summary>
    public class UpdateOnboardingItemVMValidator : AbstractValidator<UpdateOnboardingItemVM>
    {
        public UpdateOnboardingItemVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Status).Must(status => !string.IsNullOrWhiteSpace(status)).WithMessage(_ => localizer["FieldRequired"])
                .Must(status => Enum.GetNames<OnboardingItemStatus>().Contains(status)).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Notes).MaximumLength(OnboardingLengths.Notes).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class GetMyOnboardingItemsVMValidator : AbstractValidator<GetMyOnboardingItemsVM>
    {
        public GetMyOnboardingItemsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.PageNumber).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.PageSize).InclusiveBetween(1, OnboardingRules.MaxPageSize).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Status).Must(status => status == null || Enum.GetNames<OnboardingItemStatus>().Contains(status)).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }
}
