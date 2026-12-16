using DAL;
using Helper.Lookups;
using Helper.Text;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Employees
{
    public sealed record CatalogCompany(int Id, string Code);

    public sealed record CatalogLocation(int Id, int CompanyId, string? NameAr, string? NameEn, string Country);

    public sealed record CatalogDepartment(int Id, string Code, int? CostCenterId);

    public sealed record CatalogPosition(int Id, int DepartmentId, string? NameAr, string? NameEn, int GradeId);

    public sealed record CatalogCode(int Id, string Code);

    public sealed record CatalogLookup(int Id, string Category, string? SystemKey, string NameAr, string NameEn, string? CountryCode);

    /// <summary>
    /// The active records an import row can name, read once per step. A branch or a position is looked for
    /// first where the row puts it (its company, its department) and then anywhere, so a name of another
    /// company is reported as such by the job record rules instead of as unknown.
    /// </summary>
    public sealed class ImportCatalog
    {
        private List<CatalogCompany> _companies = [];
        private List<CatalogLocation> _locations = [];
        private List<CatalogDepartment> _departments = [];
        private List<CatalogPosition> _positions = [];
        private List<CatalogCode> _grades = [];
        private List<CatalogCode> _costCenters = [];
        private List<CatalogLookup> _lookups = [];

        public static async Task<ImportCatalog> LoadAsync(Context context) => new()
        {
            _companies = await context.Companies.Where(c => c.IsActive).Select(c => new CatalogCompany(c.Id, c.Code)).ToListAsync(),
            _locations = await context.Locations.Where(l => l.IsActive)
                .Select(l => new CatalogLocation(l.Id, l.CompanyId, l.NameAr, l.NameEn, l.Country)).ToListAsync(),
            _departments = await context.Departments.Where(d => d.IsActive)
                .Select(d => new CatalogDepartment(d.Id, d.Code, d.CostCenterId)).ToListAsync(),
            _positions = await context.Positions.Where(p => p.IsActive)
                .Select(p => new CatalogPosition(p.Id, p.DepartmentId, p.NameAr, p.NameEn, p.GradeId)).ToListAsync(),
            _grades = await context.Grades.Where(g => g.IsActive).Select(g => new CatalogCode(g.Id, g.Code)).ToListAsync(),
            _costCenters = await context.CostCenters.Where(c => c.IsActive).Select(c => new CatalogCode(c.Id, c.Code)).ToListAsync(),
            _lookups = await context.Lookups
                .Where(l => l.IsActive && (l.Category.SystemKey == LookupCategoryKeys.EmploymentType || l.Category.SystemKey == LookupCategoryKeys.ContractType))
                .Select(l => new CatalogLookup(l.Id, l.Category.SystemKey!, l.SystemKey, l.NameAr, l.NameEn, l.CountryCode))
                .ToListAsync(),
        };

        public CatalogCompany? Company(string code) => _companies.Find(c => SameCode(c.Code, code));

        public CatalogLocation? Location(int? companyId, string name) =>
            _locations.Find(l => l.CompanyId == companyId && SameName(l.NameAr, l.NameEn, name))
            ?? _locations.Find(l => SameName(l.NameAr, l.NameEn, name));

        public CatalogDepartment? Department(string code) => _departments.Find(d => SameCode(d.Code, code));

        public CatalogPosition? Position(int? departmentId, string name) =>
            _positions.Find(p => p.DepartmentId == departmentId && SameName(p.NameAr, p.NameEn, name))
            ?? _positions.Find(p => SameName(p.NameAr, p.NameEn, name));

        public CatalogCode? Grade(string code) => _grades.Find(g => SameCode(g.Code, code));

        public CatalogCode? CostCenter(string code) => _costCenters.Find(c => SameCode(c.Code, code));

        /// <summary>The values of the category that apply to every country or to the country (none known: only those for every country).</summary>
        public List<CatalogLookup> Lookups(string category, string? country) =>
            _lookups.FindAll(l => l.Category == category && (l.CountryCode == null || l.CountryCode == country));

        private static bool SameCode(string code, string text) => code.Equals(text, StringComparison.OrdinalIgnoreCase);

        private static bool SameName(string? nameAr, string? nameEn, string text)
        {
            var normalized = SearchText.Normalize(text);
            return SearchText.Normalize(nameAr) == normalized || SearchText.Normalize(nameEn) == normalized;
        }
    }
}
