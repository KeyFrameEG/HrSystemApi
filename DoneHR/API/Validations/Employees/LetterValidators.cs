using BLL.Infrastructure.Employees;
using BLL.ViewModels.Employees;
using DAL.Config.Employees;
using DAL.Entities.Employees;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Employees
{
    internal static class LetterRules
    {
        public static readonly string[] Types = Enum.GetNames<LetterType>();
    }

    /// <summary>The body may use the known placeholders only, and HTML text formatting only (LetterHtml).</summary>
    public class SaveLetterTemplateVMValidator : AbstractValidator<SaveLetterTemplateVM>
    {
        public SaveLetterTemplateVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Type).Must(type => LetterRules.Types.Contains(type)).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Language).Must(language => LetterLanguages.All.Contains(language)).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Body).Must(body => !string.IsNullOrWhiteSpace(body)).WithMessage(_ => localizer["FieldRequired"])
                .MaximumLength(LetterLengths.Body).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Body).Must(body => !LetterPlaceholders.Unknown(body!).Any())
                .When(x => !string.IsNullOrWhiteSpace(x.Body))
                .WithMessage(x => localizer["LetterPlaceholderUnknown", string.Join(", ", LetterPlaceholders.Unknown(x.Body!))]);
            RuleFor(x => x.Body).Must(body => LetterHtml.IsAllowed(body!))
                .When(x => !string.IsNullOrWhiteSpace(x.Body)).WithMessage(_ => localizer["LetterHtmlNotAllowed"]);
        }
    }

    public class LetterRequestVMValidator : AbstractValidator<LetterRequestVM>
    {
        public LetterRequestVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Type).Must(type => LetterRules.Types.Contains(type)).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Language).Must(language => LetterLanguages.All.Contains(language)).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Recipient).MaximumLength(LetterLengths.Recipient).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Details).MaximumLength(LetterLengths.Details).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    /// <summary>The PDF's type and size are checked by the file store (PDF only).</summary>
    public class IssueLetterVMValidator : AbstractValidator<IssueLetterVM>
    {
        public IssueLetterVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            Include(new LetterRequestVMValidator(localizer));
            RuleFor(x => x.IssueKey).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Reference).NotEmpty().WithMessage(_ => localizer["FieldRequired"])
                .MaximumLength(LetterLengths.Reference).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.File).NotNull().WithMessage(_ => localizer["FieldRequired"]);
        }
    }
}
