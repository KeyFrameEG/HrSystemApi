using BLL.ViewModels.Employees;
using DAL.Config.Employees;
using DAL.Entities.Employees;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Employees
{
    public class GetContractsVMValidator : AbstractValidator<GetContractsVM>
    {
        private const int MaxPageSize = 100;
        private static readonly int[] ExpiryWindows = [30, 60, 90];
        private static readonly string[] Statuses = Enum.GetNames<ContractStatus>();

        public GetContractsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.PageNumber).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Search).MaximumLength(DirectoryRules.SearchMaxLength).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Status).Must(status => status == null || Statuses.Contains(status)).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.ExpiresWithinDays).Must(days => days == null || ExpiryWindows.Contains(days.Value)).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.DepartmentId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class GetContractVersionsVMValidator : AbstractValidator<GetContractVersionsVM>
    {
        public GetContractVersionsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    /// <summary>The type's availability and end rule, the start against the hire date and the version before, and overlaps are checked by the service.</summary>
    public class AddContractVMValidator : AbstractValidator<AddContractVM>
    {
        public AddContractVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            Include(new ContractDataVMValidator(localizer));
        }
    }

    public class EditContractVMValidator : AbstractValidator<EditContractVM>
    {
        public EditContractVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            Include(new ContractDataVMValidator(localizer));
        }
    }

    public class RenewContractVMValidator : AbstractValidator<RenewContractVM>
    {
        public RenewContractVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            Include(new ContractDataVMValidator(localizer));
        }
    }

    /// <summary>Ended is never sent: it comes from an amendment or from the end date passing.</summary>
    public class ContractDataVMValidator : AbstractValidator<ContractDataVM>
    {
        private const int MaxProbationDays = 365;
        private static readonly string[] Statuses = [nameof(ContractStatus.Draft), nameof(ContractStatus.AwaitingSignature), nameof(ContractStatus.Active)];

        public ContractDataVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.ContractTypeId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.StartDate).NotNull().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate).When(x => x.EndDate != null && x.StartDate != null)
                .WithMessage(_ => localizer["ContractEndAfterContractStart"]);
            RuleFor(x => x.ProbationDays).InclusiveBetween(0, MaxProbationDays).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.NoticeDays).InclusiveBetween(0, HiringFieldRules.MaxNoticeDays).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.WeeklyHours).InclusiveBetween(1, HiringFieldRules.MaxWeeklyHours).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.PayTerms).MaximumLength(EmployeeLengths.PayTerms).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Status).Must(status => status == null || Statuses.Contains(status)).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }
}
