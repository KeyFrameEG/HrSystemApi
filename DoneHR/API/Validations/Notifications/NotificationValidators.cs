using BLL.Infrastructure.Notifications;
using BLL.ViewModels.Notifications;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Notifications
{
    public class GetMyNotificationsVMValidator : AbstractValidator<GetMyNotificationsVM>
    {
        private const int MaxPageSize = 100;

        public GetMyNotificationsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class MarkReadVMValidator : AbstractValidator<MarkReadVM>
    {
        private const int MaxIds = 500;

        public MarkReadVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Ids).NotEmpty().When(x => !x.All).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Ids!.Count).LessThanOrEqualTo(MaxIds).OverridePropertyName(nameof(MarkReadVM.Ids))
                .When(x => x.Ids != null).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    /// <summary>An unknown group is a 400 on its row; switching a mandatory group off is a 409 from the service.</summary>
    public class SaveNotificationSettingsVMValidator : AbstractValidator<SaveNotificationSettingsVM>
    {
        public SaveNotificationSettingsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Settings).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleForEach(x => x.Settings).ChildRules(choice =>
                choice.RuleFor(c => c.Group).Must(group => group != null && NotificationGroups.Find(group) != null)
                    .WithMessage(_ => localizer["InvalidFieldValue"]));
        }
    }
}
