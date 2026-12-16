using BLL.Infrastructure.Employees;
using BLL.ViewModels.Employees;
using DAL.Config.Employees;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Employees
{
    public class GetDocumentsVMValidator : AbstractValidator<GetDocumentsVM>
    {
        private const int MaxPageSize = 100;
        private static readonly string[] Statuses = [DocumentStatuses.Valid, DocumentStatuses.ExpiringSoon, DocumentStatuses.Expired, DocumentStatuses.MissingData];

        public GetDocumentsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.PageNumber).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Search).MaximumLength(DirectoryRules.SearchMaxLength).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Status).Must(status => status == null || Statuses.Contains(status)).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.DocumentTypeId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class GetExpiringVMValidator : AbstractValidator<GetExpiringVM>
    {
        private const int MaxDays = 365;

        public GetExpiringVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Days).InclusiveBetween(0, MaxDays).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    /// <summary>The number's shape by type and country, the type's availability, and one current identity document per type are checked by the service.</summary>
    public class AddDocumentVMValidator : AbstractValidator<AddDocumentVM>
    {
        public AddDocumentVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.DocumentTypeId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            Include(new DocumentDataVMValidator(localizer));
        }
    }

    public class ReplaceDocumentVMValidator : AbstractValidator<ReplaceDocumentVM>
    {
        public ReplaceDocumentVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            Include(new DocumentDataVMValidator(localizer));
        }
    }

    public class DocumentDataVMValidator : AbstractValidator<DocumentDataVM>
    {
        public DocumentDataVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Number).MaximumLength(EmployeeLengths.DocumentNumber).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Notes).MaximumLength(EmployeeLengths.Reason).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.IssueDate).NotInFuture(localizer, "IssueDateNotFuture");
            RuleFor(x => x.ExpiryDate).GreaterThan(x => x.IssueDate).When(x => x.IssueDate != null && x.ExpiryDate != null)
                .WithMessage(_ => localizer["ExpiryAfterIssue"]);
        }
    }
}
