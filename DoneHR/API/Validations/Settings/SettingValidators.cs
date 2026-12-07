using BLL.ViewModels.Settings;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Settings
{
    public class GetSettingsVMValidator : AbstractValidator<GetSettingsVM>
    {
        public GetSettingsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Section).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Country).SupportedCountry(localizer);
        }
    }

    /// <summary>Shape only; an unknown key, an invalid value, and a start day before today are checked by the service with the catalog.</summary>
    public class SaveSettingsVMValidator : AbstractValidator<SaveSettingsVM>
    {
        private const int MaxSettings = 100;

        public SaveSettingsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Settings).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Settings.Count).LessThanOrEqualTo(MaxSettings).OverridePropertyName(nameof(SaveSettingsVM.Settings))
                .When(x => x.Settings != null).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleForEach(x => x.Settings).ChildRules(setting =>
            {
                setting.RuleFor(s => s.Key).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
                setting.RuleFor(s => s.Value).NotNull().WithMessage(_ => localizer["FieldRequired"]);
            });
        }
    }
}
