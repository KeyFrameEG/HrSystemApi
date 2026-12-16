using System.Globalization;
using System.Net.Mail;
using BLL.Business;
using BLL.ViewModels.Employees;
using DAL.Config.Employees;
using DAL.Entities.Employees;
using Helper;
using Helper.Lookups;
using Helper.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace BLL.Infrastructure.Employees
{
    /// <summary>One import row read into the create-employee form, with what was found wrong, to review, or to know.</summary>
    public sealed class ImportRowResult
    {
        public CreateEmployeeVM Model { get; } = new();
        public string? Code { get; set; }
        public string? ManagerCode { get; set; }

        /// <summary>The branch's country, its position's grade, and its department's cost center, when found.</summary>
        public string? Country { get; set; }
        public int? PositionGradeId { get; set; }
        public int? DepartmentCostCenterId { get; set; }

        public List<ImportIssueVM> Errors { get; } = [];
        public List<ImportIssueVM> Reviews { get; } = [];
        public List<ImportIssueVM> Warnings { get; } = [];

        public ImportRowStatus Status =>
            Errors.Count > 0 ? ImportRowStatus.Error
            : Reviews.Count > 0 ? ImportRowStatus.NeedsReview
            : Warnings.Count > 0 ? ImportRowStatus.Warning
            : ImportRowStatus.Valid;

        public List<ImportIssueVM> Issues => [.. Errors, .. Reviews, .. Warnings];

        public bool HasJob => Model.CompanyId != null && Model.LocationId != null && Model.DepartmentId != null && Model.PositionId != null;

        public static ImportIssueVM Issue(string field, string message) => new() { Field = field, Message = message };
    }

    /// <summary>
    /// Reads a row's values without the database: lengths, formats, dates, the start status (Active when
    /// empty), and the records it names through the catalog. An employment or contract type is matched by
    /// name; a name that differs only in case, spaces, or punctuation is reported for review, not taken.
    /// </summary>
    public interface IImportRowReader : IScopedService
    {
        ImportRowResult Read(ImportValues values, ImportCatalog catalog);
    }

    public class ImportRowReader : IImportRowReader
    {
        private const int UserNameMaxLength = 100;
        private static readonly string[] DateFormats = [ImportSheet.DateFormat, "yyyy/M/d", "d/M/yyyy", "d-M-yyyy"];

        private readonly IStringLocalizer<SharedResource> _localizer;
        private readonly string _userNameCharacters;

        public ImportRowReader(IStringLocalizer<SharedResource> localizer, IOptions<IdentityOptions> identity)
        {
            _localizer = localizer;
            _userNameCharacters = identity.Value.User.AllowedUserNameCharacters;
        }

        public ImportRowResult Read(ImportValues values, ImportCatalog catalog)
        {
            var row = new ImportRowResult();
            foreach (var field in ImportFields.Required.Where(field => values[field] == null))
                Refuse(row, field, "FieldRequired");
            ReadPerson(values, row);
            ReadJob(values, row, catalog);
            ReadDates(values, row);
            ReadTypes(values, row, catalog);
            return row;
        }

        private void ReadPerson(ImportValues values, ImportRowResult row)
        {
            var model = row.Model;
            row.Code = Text(values, row, ImportFields.Code, EmployeeLengths.Code);
            model.NameAr = Text(values, row, ImportFields.NameAr, EmployeeLengths.Name);
            model.NameEn = Text(values, row, ImportFields.NameEn, EmployeeLengths.Name);
            model.Phone = Text(values, row, ImportFields.Phone, EmployeeLengths.Phone);

            model.Email = Text(values, row, ImportFields.Email, EmployeeLengths.Email);
            if (model.Email != null && !(MailAddress.TryCreate(model.Email, out var address) && address.Address == model.Email))
                Refuse(row, ImportFields.Email, "InvalidEmail");

            model.UserName = Text(values, row, ImportFields.UserName, UserNameMaxLength);
            if (model.UserName != null && !model.UserName.All(_userNameCharacters.Contains))
                Refuse(row, ImportFields.UserName, "InvalidUserName");
        }

        private void ReadJob(ImportValues values, ImportRowResult row, ImportCatalog catalog)
        {
            var company = Find(values, row, ImportFields.Company, catalog.Company, "CompanyNotAvailable");
            var location = Find(values, row, ImportFields.Branch, name => catalog.Location(company?.Id, name), "LocationNotAvailable");
            var department = Find(values, row, ImportFields.Department, catalog.Department, "DepartmentNotAvailable");
            var position = Find(values, row, ImportFields.Position, name => catalog.Position(department?.Id, name), "PositionNotAvailable");

            var model = row.Model;
            model.CompanyId = company?.Id;
            model.LocationId = location?.Id;
            model.DepartmentId = department?.Id;
            model.PositionId = position?.Id;
            model.GradeId = Find(values, row, ImportFields.Grade, catalog.Grade, "GradeNotAvailable")?.Id;
            model.CostCenterId = Find(values, row, ImportFields.CostCenter, catalog.CostCenter, "CostCenterNotAvailable")?.Id;
            model.NoManagerReason = Text(values, row, ImportFields.NoManagerReason, EmployeeLengths.Reason);
            row.ManagerCode = values[ImportFields.ManagerCode];
            row.Country = location?.Country;
            row.PositionGradeId = position?.GradeId;
            row.DepartmentCostCenterId = department?.CostCenterId;

            var status = values[ImportFields.StartStatus] ?? nameof(ServiceStatus.Active);
            model.StartStatus = BLL_HiringService.StartStatuses.Select(s => s.ToString())
                .FirstOrDefault(s => s.Equals(status, StringComparison.OrdinalIgnoreCase));
            if (model.StartStatus == null)
                Refuse(row, ImportFields.StartStatus, "InvalidStartStatus");
        }

        private void ReadDates(ImportValues values, ImportRowResult row)
        {
            var model = row.Model;
            model.HireDate = Date(values, row, ImportFields.HireDate);
            model.ContractEndDate = Date(values, row, ImportFields.ContractEndDate);
            if (model.ContractEndDate <= model.HireDate)
                Refuse(row, ImportFields.ContractEndDate, "ContractEndAfterStart");
        }

        private void ReadTypes(ImportValues values, ImportRowResult row, ImportCatalog catalog)
        {
            var model = row.Model;
            model.EmploymentTypeId = Match(values, row, ImportFields.EmploymentType,
                catalog.Lookups(LookupCategoryKeys.EmploymentType, row.Country), "EmploymentTypeNotAvailable")?.Id;

            var contractType = Match(values, row, ImportFields.ContractType,
                catalog.Lookups(LookupCategoryKeys.ContractType, row.Country), "ContractTypeNotAvailable");
            model.ContractTypeId = contractType?.Id;
            if (contractType != null && BLL_HiringService.ContractEndRefusal(contractType.SystemKey, model.ContractEndDate) is string refusal)
                Refuse(row, ImportFields.ContractEndDate, refusal);
            else if (values[ImportFields.ContractType] == null && model.ContractEndDate != null)
                Refuse(row, ImportFields.ContractType, "FieldRequired");
        }

        private string? Text(ImportValues values, ImportRowResult row, string field, int maxLength)
        {
            var text = values[field];
            if (text == null || text.Length <= maxLength)
                return text;
            Refuse(row, field, "InvalidFieldValue");
            return null;
        }

        private DateOnly? Date(ImportValues values, ImportRowResult row, string field)
        {
            var text = values[field];
            if (text == null)
                return null;
            if (DateOnly.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                return date;
            Refuse(row, field, "ImportInvalidDate");
            return null;
        }

        /// <summary>The record the value names; a value that names nothing is refused with the message.</summary>
        private T? Find<T>(ImportValues values, ImportRowResult row, string field, Func<string, T?> find, string messageKey) where T : class
        {
            var text = values[field];
            if (text == null)
                return null;
            var found = find(text);
            if (found == null)
                Refuse(row, field, messageKey);
            return found;
        }

        private CatalogLookup? Match(ImportValues values, ImportRowResult row, string field, List<CatalogLookup> options, string messageKey)
        {
            var text = values[field];
            if (text == null)
                return null;
            var exact = options.Find(o => o.NameAr.Equals(text, StringComparison.OrdinalIgnoreCase) || o.NameEn.Equals(text, StringComparison.OrdinalIgnoreCase));
            if (exact != null)
                return exact;

            var compact = ImportFields.Compact(text);
            var similar = options.Find(o => ImportFields.Compact(o.NameAr) == compact || ImportFields.Compact(o.NameEn) == compact);
            if (similar != null)
                row.Reviews.Add(ImportRowResult.Issue(field, _localizer["ImportSimilarValue", similar.NameAr, similar.NameEn]));
            else
                Refuse(row, field, messageKey);
            return null;
        }

        private void Refuse(ImportRowResult row, string field, string messageKey) =>
            row.Errors.Add(ImportRowResult.Issue(field, _localizer[messageKey]));
    }
}
