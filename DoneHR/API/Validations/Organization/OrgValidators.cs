using System.Text.RegularExpressions;
using BLL.ViewModels.Organization;
using DAL.Config.Organization;
using DAL.Seeder;
using FluentValidation;
using Helper.Resources;
using Microsoft.Extensions.Localization;

namespace API.Validations.Organization
{
    /// <summary>
    /// Lengths and formats only. Whether both names are required depends on a system setting, so the
    /// service checks it (OrgNames); a taken code or name is 409 from the service.
    /// </summary>
    public class AddCompanyVMValidator : AbstractValidator<AddCompanyVM>
    {
        public AddCompanyVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            this.CompanyFields(localizer);
        }
    }

    public class EditCompanyVMValidator : AbstractValidator<EditCompanyVM>
    {
        public EditCompanyVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            this.CompanyFields(localizer);
            RuleFor(x => x.RemoveLogo).Equal(false).When(x => x.Logo != null).WithMessage(_ => localizer["LogoReplaceOrRemove"]);
        }
    }

    public class GetCompanyVMValidator : AbstractValidator<GetCompanyVM>
    {
        public GetCompanyVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    public class SetCompanyActiveVMValidator : AbstractValidator<SetCompanyActiveVM>
    {
        public SetCompanyActiveVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    public class GetSectorsVMValidator : AbstractValidator<GetSectorsVM>
    {
        public GetSectorsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.CompanyId).GreaterThan(0).When(x => x.CompanyId != null).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class AddSectorVMValidator : AbstractValidator<AddSectorVM>
    {
        public AddSectorVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            this.SectorFields(localizer);
        }
    }

    public class EditSectorVMValidator : AbstractValidator<EditSectorVM>
    {
        public EditSectorVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            this.SectorFields(localizer);
        }
    }

    public class SetSectorActiveVMValidator : AbstractValidator<SetSectorActiveVM>
    {
        public SetSectorActiveVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    public class GetImpactVMValidator : AbstractValidator<GetImpactVM>
    {
        public GetImpactVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    public class GetDepartmentsVMValidator : AbstractValidator<GetDepartmentsVM>
    {
        public GetDepartmentsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.CompanyId).GreaterThan(0).When(x => x.CompanyId != null).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.SectorId).GreaterThan(0).When(x => x.SectorId != null).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Search).OrgName(localizer);
        }
    }

    public class GetDepartmentTreeVMValidator : AbstractValidator<GetDepartmentTreeVM>
    {
        public GetDepartmentTreeVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.CompanyId).GreaterThan(0).When(x => x.CompanyId != null).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class AddDepartmentVMValidator : AbstractValidator<AddDepartmentVM>
    {
        public AddDepartmentVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            this.DepartmentFields(localizer);
        }
    }

    public class EditDepartmentVMValidator : AbstractValidator<EditDepartmentVM>
    {
        public EditDepartmentVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            this.DepartmentFields(localizer);
        }
    }

    public class SetDepartmentActiveVMValidator : AbstractValidator<SetDepartmentActiveVM>
    {
        public SetDepartmentActiveVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    public class GetCostCentersVMValidator : AbstractValidator<GetCostCentersVM>
    {
        public GetCostCentersVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.CompanyId).GreaterThan(0).When(x => x.CompanyId != null).WithMessage(_ => localizer["InvalidFieldValue"]);
        }
    }

    public class SaveCostCenterVMValidator : AbstractValidator<SaveCostCenterVM>
    {
        public SaveCostCenterVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThanOrEqualTo(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.NameAr).OrgName(localizer);
            RuleFor(x => x.NameEn).OrgName(localizer);
            RuleFor(x => x.Code).OrgCode(localizer);
        }
    }

    public class GetPositionsVMValidator : AbstractValidator<GetPositionsVM>
    {
        public GetPositionsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.CompanyId).GreaterThan(0).When(x => x.CompanyId != null).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.DepartmentId).GreaterThan(0).When(x => x.DepartmentId != null).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Search).OrgName(localizer);
        }
    }

    public class AddPositionVMValidator : AbstractValidator<AddPositionVM>
    {
        public AddPositionVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            this.PositionFields(localizer);
        }
    }

    public class EditPositionVMValidator : AbstractValidator<EditPositionVM>
    {
        public EditPositionVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            this.PositionFields(localizer);
        }
    }

    public class SetPositionActiveVMValidator : AbstractValidator<SetPositionActiveVM>
    {
        public SetPositionActiveVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    /// <summary>The band rises: minimum, then midpoint, then maximum, each with at most two decimals.</summary>
    public class SaveGradeVMValidator : AbstractValidator<SaveGradeVM>
    {
        public SaveGradeVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThanOrEqualTo(0).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Code).OrgCode(localizer);
            RuleFor(x => x.NameAr).OrgName(localizer);
            RuleFor(x => x.NameEn).OrgName(localizer);
            RuleFor(x => x.MinSalary).Cascade(CascadeMode.Stop).Amount(localizer);
            RuleFor(x => x.MidSalary).Cascade(CascadeMode.Stop).Amount(localizer)
                .GreaterThanOrEqualTo(x => x.MinSalary).WithMessage(_ => localizer["GradeMidBelowMin"]);
            RuleFor(x => x.MaxSalary).Cascade(CascadeMode.Stop).Amount(localizer)
                .GreaterThanOrEqualTo(x => x.MidSalary).WithMessage(_ => localizer["GradeMaxBelowMid"]);
        }
    }

    public class GetLocationsVMValidator : AbstractValidator<GetLocationsVM>
    {
        public GetLocationsVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.CompanyId).GreaterThan(0).When(x => x.CompanyId != null).WithMessage(_ => localizer["InvalidFieldValue"]);
            RuleFor(x => x.Country).SupportedCountry(localizer);
        }
    }

    public class AddLocationVMValidator : AbstractValidator<AddLocationVM>
    {
        public AddLocationVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            RuleFor(x => x.Country).Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage(_ => localizer["FieldRequired"])
                .SupportedCountry(localizer);
            this.LocationFields(localizer);
        }
    }

    public class EditLocationVMValidator : AbstractValidator<EditLocationVM>
    {
        public EditLocationVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            this.LocationFields(localizer);
        }
    }

    public class GetLocationVMValidator : AbstractValidator<GetLocationVM>
    {
        public GetLocationVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    public class SetLocationActiveVMValidator : AbstractValidator<SetLocationActiveVM>
    {
        public SetLocationActiveVMValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Id).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
        }
    }

    /// <summary>The field rules every organization record uses (companies, sectors, departments, positions, grades, locations).</summary>
    internal static class OrgFieldRules
    {
        private static readonly Regex CodePattern = new("^[A-Za-z0-9_-]+$", RegexOptions.Compiled);
        private const int SuggestedRoleIdLength = 450;
        private const int MaxHeadcount = 10000;
        private const int MaxLatitude = 90;
        private const int MaxLongitude = 180;
        private const int MaxAttendanceRadius = 10000;

        public static void CompanyFields<T>(this AbstractValidator<T> validator, IStringLocalizer<SharedResource> localizer)
            where T : AddCompanyVM
        {
            validator.RuleFor(x => x.NameAr).OrgName(localizer);
            validator.RuleFor(x => x.NameEn).OrgName(localizer);
            validator.RuleFor(x => x.Code).OrgCode(localizer);
            validator.RuleFor(x => x.HeadquartersCity).MaxTrimmed(OrgLengths.City, localizer);
            validator.RuleFor(x => x.PrintHeaderAr).MaxTrimmed(OrgLengths.PrintText, localizer);
            validator.RuleFor(x => x.PrintHeaderEn).MaxTrimmed(OrgLengths.PrintText, localizer);
            validator.RuleFor(x => x.PrintFooterAr).MaxTrimmed(OrgLengths.PrintText, localizer);
            validator.RuleFor(x => x.PrintFooterEn).MaxTrimmed(OrgLengths.PrintText, localizer);
        }

        public static void SectorFields<T>(this AbstractValidator<T> validator, IStringLocalizer<SharedResource> localizer)
            where T : AddSectorVM
        {
            validator.RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            validator.RuleFor(x => x.NameAr).OrgName(localizer);
            validator.RuleFor(x => x.NameEn).OrgName(localizer);
            validator.RuleFor(x => x.Code).OrgCode(localizer);
            validator.RuleFor(x => x.HeadEmployeeId).GreaterThan(0).When(x => x.HeadEmployeeId != null).WithMessage(_ => localizer["InvalidFieldValue"]);
        }

        /// <summary>The service checks that the sector, parent, and cost center exist, are active, and are of one company.</summary>
        public static void DepartmentFields<T>(this AbstractValidator<T> validator, IStringLocalizer<SharedResource> localizer)
            where T : AddDepartmentVM
        {
            validator.RuleFor(x => x.NameAr).OrgName(localizer);
            validator.RuleFor(x => x.NameEn).OrgName(localizer);
            validator.RuleFor(x => x.Code).OrgCode(localizer);
            validator.RuleFor(x => x.SectorId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            validator.RuleFor(x => x.ParentId).GreaterThan(0).When(x => x.ParentId != null).WithMessage(_ => localizer["InvalidFieldValue"]);
            validator.RuleFor(x => x.CostCenterId).GreaterThan(0).When(x => x.CostCenterId != null).WithMessage(_ => localizer["InvalidFieldValue"]);
            validator.RuleFor(x => x.HeadEmployeeId).GreaterThan(0).When(x => x.HeadEmployeeId != null).WithMessage(_ => localizer["InvalidFieldValue"]);
        }

        /// <summary>The service checks that the department and grade exist and are active, and that the role exists.</summary>
        public static void PositionFields<T>(this AbstractValidator<T> validator, IStringLocalizer<SharedResource> localizer)
            where T : AddPositionVM
        {
            validator.RuleFor(x => x.NameAr).OrgName(localizer);
            validator.RuleFor(x => x.NameEn).OrgName(localizer);
            validator.RuleFor(x => x.DepartmentId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            validator.RuleFor(x => x.GradeId).GreaterThan(0).WithMessage(_ => localizer["FieldRequired"]);
            validator.RuleFor(x => x.SuggestedRoleId).MaxTrimmed(SuggestedRoleIdLength, localizer);
            validator.RuleFor(x => x.ApprovedHeadcount).InclusiveBetween(1, MaxHeadcount).WithMessage(_ => localizer["HeadcountInvalid"]);
        }

        /// <summary>
        /// Everything but the time zone is required. Coordinates have at most 6 decimals (the column); the
        /// time zone, when sent, is an IANA id. The service checks the names and the company.
        /// </summary>
        public static void LocationFields<T>(this AbstractValidator<T> validator, IStringLocalizer<SharedResource> localizer)
            where T : LocationDetailsVM
        {
            validator.RuleFor(x => x.NameAr).OrgName(localizer);
            validator.RuleFor(x => x.NameEn).OrgName(localizer);
            validator.RuleFor(x => x.City).Cascade(CascadeMode.Stop)
                .Must(city => !string.IsNullOrWhiteSpace(city)).WithMessage(_ => localizer["FieldRequired"])
                .MaxTrimmed(OrgLengths.City, localizer);
            validator.RuleFor(x => x.Address).Cascade(CascadeMode.Stop)
                .Must(address => !string.IsNullOrWhiteSpace(address)).WithMessage(_ => localizer["FieldRequired"])
                .MaxTrimmed(OrgLengths.Address, localizer);
            validator.RuleFor(x => x.Latitude).Coordinate(MaxLatitude, "LatitudeInvalid", localizer);
            validator.RuleFor(x => x.Longitude).Coordinate(MaxLongitude, "LongitudeInvalid", localizer);
            validator.RuleFor(x => x.AttendanceRadius).Cascade(CascadeMode.Stop)
                .NotNull().WithMessage(_ => localizer["FieldRequired"])
                .InclusiveBetween(1, MaxAttendanceRadius).WithMessage(_ => localizer["AttendanceRadiusInvalid", MaxAttendanceRadius]);
            validator.RuleFor(x => x.TimeZone)
                .Must(zone => string.IsNullOrWhiteSpace(zone) || TimeZones.Find(zone) != null).WithMessage(_ => localizer["TimeZoneInvalid"]);
        }

        private static IRuleBuilderOptions<T, decimal?> Coordinate<T>(this IRuleBuilderInitial<T, decimal?> rule, int maxDegrees, string messageKey, IStringLocalizer<SharedResource> localizer) =>
            rule.Cascade(CascadeMode.Stop)
                .NotNull().WithMessage(_ => localizer["FieldRequired"])
                .InclusiveBetween(-maxDegrees, maxDegrees).WithMessage(_ => localizer[messageKey])
                .PrecisionScale(OrgLengths.CoordinatePrecision, OrgLengths.CoordinateScale, ignoreTrailingZeros: true).WithMessage(_ => localizer[messageKey]);

        /// <summary>Zero or more, with at most two decimals, within the column (OrgLengths.AmountPrecision).</summary>
        public static IRuleBuilderOptions<T, decimal> Amount<T>(this IRuleBuilder<T, decimal> rule, IStringLocalizer<SharedResource> localizer) =>
            rule.GreaterThanOrEqualTo(0).WithMessage(_ => localizer["InvalidFieldValue"])
                .PrecisionScale(OrgLengths.AmountPrecision, OrgLengths.AmountScale, ignoreTrailingZeros: true).WithMessage(_ => localizer["InvalidFieldValue"]);

        public static IRuleBuilderOptions<T, string?> OrgName<T>(this IRuleBuilder<T, string?> rule, IStringLocalizer<SharedResource> localizer) =>
            rule.MaxTrimmed(OrgLengths.Name, localizer);

        public static IRuleBuilderOptions<T, string?> MaxTrimmed<T>(this IRuleBuilder<T, string?> rule, int maxLength, IStringLocalizer<SharedResource> localizer) =>
            rule.Must(text => text == null || text.Trim().Length <= maxLength).WithMessage(_ => localizer["InvalidFieldValue"]);

        /// <summary>Letters, digits, "-" and "_", as typed; the database compares codes without case.</summary>
        public static IRuleBuilderOptions<T, string> OrgCode<T>(this IRuleBuilderInitial<T, string> rule, IStringLocalizer<SharedResource> localizer) =>
            rule.Cascade(CascadeMode.Stop)
                .Must(code => !string.IsNullOrWhiteSpace(code)).WithMessage(_ => localizer["FieldRequired"])
                .Must(code => code.Trim().Length <= OrgLengths.Code && CodePattern.IsMatch(code.Trim()))
                .WithMessage(_ => localizer["CodeInvalid"]);
    }
}
