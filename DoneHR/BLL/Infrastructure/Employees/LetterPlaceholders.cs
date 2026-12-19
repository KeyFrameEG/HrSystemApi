using System.Text.RegularExpressions;

namespace BLL.Infrastructure.Employees
{
    /// <summary>The placeholders a letter template may hold, written {{key}}; each has the SharedResource label LetterField_{key}.</summary>
    public static partial class LetterPlaceholders
    {
        public const string EmployeeName = "employeeName";
        public const string EmployeeCode = "employeeCode";
        public const string Position = "position";
        public const string Department = "department";
        public const string CompanyName = "companyName";
        public const string HireDate = "hireDate";
        public const string EndDate = "endDate";
        public const string Salary = "salary";
        public const string Recipient = "recipient";
        public const string Details = "details";
        public const string IssueDate = "issueDate";
        public const string Reference = "reference";

        public static readonly string[] All =
            [EmployeeName, EmployeeCode, Position, Department, CompanyName, HireDate, EndDate, Salary, Recipient, Details, IssueDate, Reference];

        [GeneratedRegex(@"\{\{\s*(\w+)\s*\}\}")]
        private static partial Regex Pattern();

        public static IEnumerable<string> In(string body) => Pattern().Matches(body).Select(m => m.Groups[1].Value).Distinct();

        public static IEnumerable<string> Unknown(string body) => In(body).Where(key => !All.Contains(key));

        public static string Replace(string body, Func<string, string> valueOf) => Pattern().Replace(body, m => valueOf(m.Groups[1].Value));

        public static string Label(string key) => "LetterField_" + key;
    }
}
