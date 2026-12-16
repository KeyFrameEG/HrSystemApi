using API.Validations.Users;
using BLL.Business;
using BLL.ViewModels.Employees;
using DAL.Config.Employees;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Employees
{
    /// <summary>
    /// Shape only. The fields the settings make required, the chosen records, the lookups, the contract
    /// type's end date, and an existing person are checked by the service.
    /// </summary>
    public class CreateEmployeeVMValidator : AbstractValidator<CreateEmployeeVM>
    {
        public CreateEmployeeVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.RequestId).NotEqual(Guid.Empty).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.DraftId).GreaterThan(0).When(x => x.DraftId != null).WithMessage(_ => localizer["InvalidFieldValue"]);

            When(x => x.UserId == null, () =>
            {
                RuleFor(x => x.UserName!).UserName(localizer);
                RuleFor(x => x.Email!).UserEmail(localizer);
                RuleFor(x => x.NameAr!).PersonName(localizer);
                RuleFor(x => x.NameEn!).PersonName(localizer);
                RuleFor(x => x.Password).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            }).Otherwise(() => RuleFor(x => x.UserId).NotEmpty().WithMessage(_ => localizer["FieldRequired"]));

            this.FormShape(localizer);
            RuleFor(x => x.CompanyId).NotNull().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.LocationId).NotNull().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.DepartmentId).NotNull().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.PositionId).NotNull().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.HireDate).NotNull().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.StartStatus).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.ContractTypeId).NotNull()
                .When(x => x.ContractEndDate != null || x.NoticeDays != null || x.WeeklyHours != null || x.ContractFile != null)
                .WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    public class SaveDraftVMValidator : AbstractValidator<SaveDraftVM>
    {
        public SaveDraftVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).When(x => x.Id != null).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Data).NotNull().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Data).SetValidator(new EmployeeFormVMValidator(localizer)).When(x => x.Data != null);
        }
    }

    /// <summary>The lengths and ranges a draft keeps too; nothing is required.</summary>
    public class EmployeeFormVMValidator : AbstractValidator<EmployeeFormVM>
    {
        public EmployeeFormVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            this.FormShape(localizer);
        }
    }

    public class GetAccountPickerVMValidator : AbstractValidator<GetAccountPickerVM>
    {
        public GetAccountPickerVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Search).PickerSearch(localizer);
        }
    }

    public class GetManagerPickerVMValidator : AbstractValidator<GetManagerPickerVM>
    {
        public GetManagerPickerVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Search).PickerSearch(localizer);
            RuleFor(x => x.CompanyId).GreaterThan(0).When(x => x.CompanyId != null).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class CheckPersonVMValidator : AbstractValidator<CheckPersonVM>
    {
        public CheckPersonVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.UserId).NotEmpty().When(x => x.Email == null).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Email).Null().When(x => x.UserId != null).WithMessage(_ => localizer["UserIdOrEmail"]);
            RuleFor(x => x.Email!).UserEmail(localizer).When(x => x.Email != null && x.UserId == null);
        }
    }

    public class DraftIdVMValidator : AbstractValidator<DraftIdVM>
    {
        public DraftIdVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    internal static class HiringFieldRules
    {
        private const int SearchMaxLength = 100;
        private const int UserNameMaxLength = 100;
        internal const int MaxNoticeDays = 365;
        internal const int MaxWeeklyHours = 168;
        private static readonly string[] StartStatuses = [.. BLL_HiringService.StartStatuses.Select(s => s.ToString())];

        public static IRuleBuilderOptions<T, string> PickerSearch<T>(this IRuleBuilder<T, string> rule, IStringLocalizer<SharedResource> localizer) =>
            rule.Must(search => !string.IsNullOrWhiteSpace(search)).WithMessage(_ => localizer["FieldRequired"])
                .MaximumLength(SearchMaxLength).WithMessage(_ => localizer["InvalidFieldValue"]);

        /// <summary>The checks a draft and the final save share: lengths, ids, the start status, dates after the hire date, and ranges.</summary>
        public static void FormShape<T>(this AbstractValidator<T> validator, IStringLocalizer<SharedResource> localizer) where T : EmployeeFormVM
        {
            validator.RuleFor(x => x.UserName).MaximumLength(UserNameMaxLength).WithMessage(_ => localizer["InvalidFieldValue"]);
            validator.RuleFor(x => x.Email).MaximumLength(EmployeeLengths.Email).WithMessage(_ => localizer["InvalidEmail"]);
            validator.RuleFor(x => x.NameAr).MaximumLength(EmployeeLengths.Name).WithMessage(_ => localizer["InvalidFieldValue"]);
            validator.RuleFor(x => x.NameEn).MaximumLength(EmployeeLengths.Name).WithMessage(_ => localizer["InvalidFieldValue"]);
            validator.RuleFor(x => x.Phone).MaximumLength(EmployeeLengths.Phone).WithMessage(_ => localizer["InvalidFieldValue"]);
            validator.RuleFor(x => x.NoManagerReason).MaximumLength(EmployeeLengths.Reason).WithMessage(_ => localizer["InvalidFieldValue"]);

            foreach (var id in new System.Linq.Expressions.Expression<Func<T, int?>>[]
                { x => x.CompanyId, x => x.LocationId, x => x.DepartmentId, x => x.PositionId, x => x.GradeId, x => x.CostCenterId,
                  x => x.ManagerEmployeeId, x => x.EmploymentTypeId, x => x.ContractTypeId })
                validator.RuleFor(id).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);

            validator.RuleFor(x => x.StartStatus).Must(status => status == null || StartStatuses.Contains(status))
                .WithMessage(_ => localizer["InvalidStartStatus"]);
            validator.RuleFor(x => x.ProbationEndDate).GreaterThan(x => x.HireDate)
                .When(x => x.ProbationEndDate != null && x.HireDate != null).WithMessage(_ => localizer["ProbationEndAfterHire"]);
            validator.RuleFor(x => x.ContractEndDate).GreaterThan(x => x.HireDate)
                .When(x => x.ContractEndDate != null && x.HireDate != null).WithMessage(_ => localizer["ContractEndAfterStart"]);
            validator.RuleFor(x => x.NoticeDays).InclusiveBetween(0, MaxNoticeDays).WithMessage(_ => localizer["InvalidFieldValue"]);
            validator.RuleFor(x => x.WeeklyHours).InclusiveBetween(1, MaxWeeklyHours).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }
}
