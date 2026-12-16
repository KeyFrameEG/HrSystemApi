using BLL.Infrastructure.Employees;
using BLL.ViewModels.Employees;
using DAL.Entities.Employees;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Employees
{
    public class GetEmployeesVMValidator : AbstractValidator<GetEmployeesVM>
    {
        private const int MaxPageSize = 100;

        public GetEmployeesVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.PageNumber).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Search).MaximumLength(DirectoryRules.SearchMaxLength).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.ServiceStatus).Must(status => status == null || Enum.GetNames<ServiceStatus>().Contains(status))
                .WithMessage(_ => localizer["InvalidFieldValue"]);
            foreach (var id in new System.Linq.Expressions.Expression<Func<GetEmployeesVM, int?>>[]
                { x => x.CompanyId, x => x.SectorId, x => x.DepartmentId, x => x.PositionId, x => x.ManagerEmployeeId, x => x.LocationId, x => x.EmploymentTypeId })
                RuleFor(id).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class GetOrgChartVMValidator : AbstractValidator<GetOrgChartVM>
    {
        public GetOrgChartVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.SectorId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Search).MaximumLength(DirectoryRules.SearchMaxLength).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class GetEmployeePickerVMValidator : AbstractValidator<GetEmployeePickerVM>
    {
        public GetEmployeePickerVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Purpose).Must(purpose => EmployeePickerPurposes.Find(purpose) != null).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Search).MaximumLength(DirectoryRules.SearchMaxLength).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.LocationId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    internal static class DirectoryRules
    {
        public const int SearchMaxLength = 100;
    }
}
