using BLL.Business;
using BLL.ViewModels.Employees;
using DAL.Config.Employees;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Employees
{
    internal static class AssetRules
    {
        public const int MaxPageSize = 100;
    }

    public class GetAssetsVMValidator : AbstractValidator<GetAssetsVM>
    {
        public GetAssetsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.PageNumber).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.PageSize).InclusiveBetween(1, AssetRules.MaxPageSize).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Search).MaximumLength(DirectoryRules.SearchMaxLength).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.AssetTypeId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class SaveAssetVMValidator : AbstractValidator<SaveAssetVM>
    {
        public SaveAssetVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThanOrEqualTo(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.AssetTypeId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Description).Must(text => !string.IsNullOrWhiteSpace(text)).WithMessage(_ => localizer["FieldRequired"])
                .MaximumLength(AssetLengths.Description).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.SerialNumber).MaximumLength(AssetLengths.SerialNumber).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class GetAssignmentsVMValidator : AbstractValidator<GetAssignmentsVM>
    {
        private static readonly string[] Statuses = [BLL_AssetsService.Handed, BLL_AssetsService.Returned];

        public GetAssignmentsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.PageNumber).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.PageSize).InclusiveBetween(1, AssetRules.MaxPageSize).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Search).MaximumLength(DirectoryRules.SearchMaxLength).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Status).Must(status => status == null || Statuses.Contains(status)).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.AssetTypeId).GreaterThan(0).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    /// <summary>The proof's type and size are checked by the file store; the employee's service and the asset's holder by the service.</summary>
    public class AssignAssetVMValidator : AbstractValidator<AssignAssetVM>
    {
        public AssignAssetVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.AssetId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.HandedOn).NotNull().WithMessage(_ => localizer["FieldRequired"]).NotInFuture(localizer, "AssetDateNotFuture");
            RuleFor(x => x.Condition).MaximumLength(AssetLengths.Condition).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class ReturnAssetVMValidator : AbstractValidator<ReturnAssetVM>
    {
        public ReturnAssetVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.ReturnedOn).NotNull().WithMessage(_ => localizer["FieldRequired"]).NotInFuture(localizer, "AssetDateNotFuture");
            RuleFor(x => x.Condition).MaximumLength(AssetLengths.Condition).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }
}
