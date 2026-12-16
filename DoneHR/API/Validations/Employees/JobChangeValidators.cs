using System.Linq.Expressions;
using BLL.Business;
using BLL.ViewModels.Employees;
using DAL.Config.Employees;
using DAL.Entities.Employees;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Employees
{
    /// <summary>The shape of a job change: its type, date, and reason, and only the fields its type changes. The choices and the employee's status are checked by the service.</summary>
    public class JobChangeVMValidator : AbstractValidator<JobChangeVM>
    {
        private static readonly string[] Types = [.. new[]
        {
            JobChangeType.Transfer, JobChangeType.Promotion, JobChangeType.Rehire, JobChangeType.Suspend, JobChangeType.Resume,
        }.Select(t => t.ToString())];

        private static readonly string[] TransferOrRehire = [nameof(JobChangeType.Transfer), nameof(JobChangeType.Rehire)];
        private static readonly string[] MovesPosition = [.. TransferOrRehire, nameof(JobChangeType.Promotion)];
        private static readonly string[] RehireOnly = [nameof(JobChangeType.Rehire)];
        private static readonly string[] StartStatuses = [.. BLL_HiringService.StartStatuses.Select(s => s.ToString())];

        public JobChangeVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Type).Must(type => Types.Contains(type)).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.EffectiveDate).NotEmpty().WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Reason).NotEmpty().WithMessage(_ => localizer["FieldRequired"])
                .MaximumLength(EmployeeLengths.Reason).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.OverrideReason).MaximumLength(EmployeeLengths.Reason).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.NoManagerReason).MaximumLength(EmployeeLengths.Reason).WithMessage(_ => localizer["InvalidFieldValue"])
                .Null().When(x => x.ManagerEmployeeId != null).WithMessage(_ => localizer["InvalidFieldValue"]);

            foreach (var id in new Expression<Func<JobChangeVM, int?>>[]
                { x => x.CompanyId, x => x.LocationId, x => x.DepartmentId, x => x.PositionId, x => x.GradeId, x => x.CostCenterId,
                  x => x.EmploymentTypeId, x => x.ManagerEmployeeId })
                RuleFor(id).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);

            foreach (var (field, types) in new (Expression<Func<JobChangeVM, int?>>, string[])[]
            {
                (x => x.CompanyId, TransferOrRehire), (x => x.LocationId, TransferOrRehire), (x => x.DepartmentId, TransferOrRehire),
                (x => x.CostCenterId, TransferOrRehire), (x => x.EmploymentTypeId, TransferOrRehire), (x => x.ManagerEmployeeId, TransferOrRehire),
                (x => x.PositionId, MovesPosition), (x => x.GradeId, MovesPosition),
            })
                OnlyFor(field, types, localizer);
            OnlyFor(x => x.NoManagerReason, TransferOrRehire, localizer);
            OnlyFor(x => x.StartStatus, RehireOnly, localizer);
            OnlyFor(x => x.ProbationEndDate, RehireOnly, localizer);

            When(x => x.Type == nameof(JobChangeType.Rehire), () =>
                RuleFor(x => x.StartStatus).NotEmpty().WithMessage(_ => localizer["FieldRequired"])
                    .Must(status => StartStatuses.Contains(status)).WithMessage(_ => localizer["InvalidStartStatus"]));
            RuleFor(x => x.ProbationEndDate).GreaterThan(x => x.EffectiveDate).When(x => x.ProbationEndDate != null)
                .WithMessage(_ => localizer["ProbationEndAfterHire"]);
        }

        /// <summary>A field the other change types leave alone must be empty for them.</summary>
        private void OnlyFor<TProperty>(Expression<Func<JobChangeVM, TProperty>> field, string[] types, IStringLocalizer<SharedResource> localizer) =>
            RuleFor(field).Null().When(x => !types.Contains(x.Type)).WithMessage(_ => localizer["JobFieldNotForChange"]);
    }

    public class GetScheduledChangesVMValidator : AbstractValidator<GetScheduledChangesVM>
    {
        public GetScheduledChangesVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class JobChangeIdVMValidator : AbstractValidator<JobChangeIdVM>
    {
        public JobChangeIdVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class GetHistoryVMValidator : AbstractValidator<GetHistoryVM>
    {
        public GetHistoryVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleForEach(x => x.Types).Must(type => Enum.GetNames<JobChangeType>().Contains(type)).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).When(x => x.From != null && x.To != null)
                .WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }
}
