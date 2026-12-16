using System.Globalization;

namespace BLL.Infrastructure.Files
{
    /// <summary>
    /// Where the files of one kind of record live, and the key their access rule is registered under.
    /// OwnerId in the folder is the id of the employee, request, candidate, or company.
    /// </summary>
    public sealed record FileArea(string Key, string FolderPattern)
    {
        public static readonly FileArea EmployeeDocuments = new("EmployeeDocuments", "Employees/{0}/Documents");
        public static readonly FileArea EmployeeContracts = new("EmployeeContracts", "Employees/{0}/Contracts");
        public static readonly FileArea EmployeeLetters = new("EmployeeLetters", "Employees/{0}/Letters");
        public static readonly FileArea EmployeePhotos = new("EmployeePhotos", "Employees/{0}/Photo");
        public static readonly FileArea EmployeeAssets = new("EmployeeAssets", "Employees/{0}/Assets");
        public static readonly FileArea EmployeeOnboarding = new("EmployeeOnboarding", "Employees/{0}/Onboarding");
        public static readonly FileArea EmployeePayslips = new("EmployeePayslips", "Employees/{0}/Payslips");
        public static readonly FileArea Requests = new("Requests", "Requests/{0}");
        public static readonly FileArea Candidates = new("Candidates", "Candidates/{0}");
        public static readonly FileArea Company = new("Company", "Company/{0}");

        public string Folder(int ownerId) => string.Format(CultureInfo.InvariantCulture, FolderPattern, ownerId);
    }
}
