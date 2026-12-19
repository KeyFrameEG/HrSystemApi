using System.Text.Json;
using Helper.Text;

namespace BLL.Infrastructure.Employees
{
    /// <summary>
    /// The fields an import file can fill, by the key the column mapping uses. The organization is written as
    /// HR knows it: the company, department, grade, and cost center by code; the branch and the position by
    /// name (the position within the department); the employment and contract types by name; the line
    /// manager by employee code. The labels are the resource keys "ImportField_" + key.
    /// </summary>
    public static class ImportFields
    {
        public const string Code = "code";
        public const string NameAr = "nameAr";
        public const string NameEn = "nameEn";
        public const string Email = "email";
        public const string UserName = "userName";
        public const string Phone = "phone";
        public const string Company = "company";
        public const string Branch = "branch";
        public const string Department = "department";
        public const string Position = "position";
        public const string Grade = "grade";
        public const string CostCenter = "costCenter";
        public const string ManagerCode = "managerCode";
        public const string NoManagerReason = "noManagerReason";
        public const string EmploymentType = "employmentType";
        public const string HireDate = "hireDate";
        public const string StartStatus = "startStatus";
        public const string ContractType = "contractType";
        public const string ContractEndDate = "contractEndDate";

        public static readonly string[] All =
        [
            Code, NameAr, NameEn, Email, UserName, Phone, Company, Branch, Department, Position, Grade, CostCenter,
            ManagerCode, NoManagerReason, EmploymentType, HireDate, StartStatus, ContractType, ContractEndDate,
        ];

        /// <summary>Always required; the Hiring.RequiredFields setting makes more of them required row by row.</summary>
        public static readonly HashSet<string> Required = [NameAr, NameEn, Email, Company, Branch, Department, Position, HireDate];

        /// <summary>The create-employee form's fields that an import field fills, for the errors the form's rules give.</summary>
        private static readonly Dictionary<string, string> FormFields = new()
        {
            ["companyId"] = Company, ["locationId"] = Branch, ["departmentId"] = Department, ["positionId"] = Position,
            ["gradeId"] = Grade, ["costCenterId"] = CostCenter, ["managerEmployeeId"] = ManagerCode,
            ["employmentTypeId"] = EmploymentType, ["contractTypeId"] = ContractType, ["userId"] = Email,
        };

        public static string LabelKey(string field) => "ImportField_" + field;

        public static string FromFormField(string formField) => FormFields.GetValueOrDefault(formField, formField);

        /// <summary>The column of each field whose key or label is a header, ignoring case, spaces, and punctuation; the first such column wins.</summary>
        public static Dictionary<string, int> SuggestMapping(IReadOnlyList<string> headers, Func<string, string> label)
        {
            var mapping = new Dictionary<string, int>();
            var compactHeaders = headers.Select(Compact).ToList();
            foreach (var field in All)
            {
                string[] names = [Compact(field), Compact(label(field))];
                var column = compactHeaders.FindIndex(header => header.Length > 0 && names.Contains(header));
                if (column >= 0 && !mapping.ContainsValue(column))
                    mapping[field] = column;
            }
            return mapping;
        }

        /// <summary>Normalized (SearchText) with only letters and digits, so "Full-time" and "full time" are one value.</summary>
        public static string Compact(string? text) =>
            new([.. SearchText.Normalize(text).Where(char.IsLetterOrDigit)]);
    }

    /// <summary>The JSON of a batch's columns and mapping and of a row's cells and issues, in the API's camelCase.</summary>
    public static class ImportJson
    {
        private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

        public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);

        public static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, Options)!;
    }

    /// <summary>The values of one row by field key, trimmed; an empty or unmapped field is null.</summary>
    public sealed class ImportValues
    {
        private readonly Dictionary<string, string?> _values;

        public ImportValues(IReadOnlyList<string> cells, IReadOnlyDictionary<string, int> mapping)
        {
            _values = mapping.ToDictionary(
                pair => pair.Key,
                pair => pair.Value < cells.Count && !string.IsNullOrWhiteSpace(cells[pair.Value]) ? cells[pair.Value].Trim() : null);
        }

        public string? this[string field] => _values.GetValueOrDefault(field);

        public Dictionary<string, string?> ToDictionary() => new(_values);
    }
}
