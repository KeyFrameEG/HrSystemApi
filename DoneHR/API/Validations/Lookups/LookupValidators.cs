using BLL.ViewModels.Lookups;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Lookups
{
    /// <summary>Presence and length only; an unknown category or value is 404 and a taken name 409, from the service.</summary>
    public class GetLookupsVMValidator : AbstractValidator<GetLookupsVM>
    {
        public GetLookupsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Category).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Country).SupportedCountry(localizer);
        }
    }

    public class AddLookupVMValidator : AbstractValidator<AddLookupVM>
    {
        public AddLookupVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Category).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.NameAr).LookupName(localizer);
            RuleFor(x => x.NameEn).LookupName(localizer);
            RuleFor(x => x.CountryCode).SupportedCountry(localizer);
        }
    }

    public class EditLookupVMValidator : AbstractValidator<EditLookupVM>
    {
        public EditLookupVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.NameAr).LookupName(localizer);
            RuleFor(x => x.NameEn).LookupName(localizer);
            RuleFor(x => x.SortOrder).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.CountryCode).SupportedCountry(localizer);
        }
    }

    public class SetLookupActiveVMValidator : AbstractValidator<SetLookupActiveVM>
    {
        public SetLookupActiveVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    internal static class LookupNameRules
    {
        private const int MaxLength = 200;

        public static IRuleBuilderOptions<T, string> LookupName<T>(this IRuleBuilder<T, string> rule, IStringLocalizer<SharedResource> localizer) =>
            rule.NotEmpty().WithMessage(_ => localizer["FieldRequired"])
                .MaximumLength(MaxLength).WithMessage(_ => localizer["InvalidFieldValue"]);
    }
}
