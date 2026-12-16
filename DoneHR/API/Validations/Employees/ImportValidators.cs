using BLL.ViewModels.Employees;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Employees
{
    /// <summary>The file's type, size, and content are checked by the service with the upload rules.</summary>
    public class UploadImportVMValidator : AbstractValidator<UploadImportVM>
    {
        public UploadImportVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.File).NotNull().WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    /// <summary>The fields and columns are checked by the service against the batch's columns.</summary>
    public class MapImportColumnsVMValidator : AbstractValidator<MapImportColumnsVM>
    {
        public MapImportColumnsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.BatchId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Mapping).NotNull().WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    public class ImportBatchIdVMValidator : AbstractValidator<ImportBatchIdVM>
    {
        public ImportBatchIdVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.BatchId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
        }
    }
}
