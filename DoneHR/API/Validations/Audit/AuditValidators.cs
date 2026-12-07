using BLL.ViewModels.Audit;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Audit
{
    public class GetAuditLogVMValidator : AbstractValidator<GetAuditLogVM>
    {
        public GetAuditLogVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.PageSize).InclusiveBetween(1, AuditPaging.MaxPageSize).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).When(x => x.From != null && x.To != null)
                .WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class GetSensitiveViewsVMValidator : AbstractValidator<GetSensitiveViewsVM>
    {
        public GetSensitiveViewsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.PageSize).InclusiveBetween(1, AuditPaging.MaxPageSize).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).When(x => x.From != null && x.To != null)
                .WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    internal static class AuditPaging
    {
        public const int MaxPageSize = 100;
    }
}
