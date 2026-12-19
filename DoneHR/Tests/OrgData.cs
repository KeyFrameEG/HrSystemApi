using DAL;
using DAL.Entities.Employees;
using DAL.Entities.Identity;
using DAL.Entities.Organization;

namespace Tests
{
    /// <summary>
    /// Two companies and the people of the scope matrix (plan section 4.3):
    /// <code>
    /// Elite: sector Admin (head SectorHead) -> D1 Executive (head DeptHead) -> D2 HR
    ///        sector Tech -> D3 Engineering
    /// Madar: sector Biz -> D4 Sales
    /// ManagerAbove (D3) manages Manager (D1), who manages Staff (D2).
    /// Other (D3) is unrelated; their old record in D1 ended yesterday.
    /// </code>
    /// Each person has a user account; HrUser and NoFileUser have no employee file.
    /// </summary>
    public sealed class OrgData
    {
        public int EliteId { get; private init; }
        public int MadarId { get; private init; }
        public int AdminSectorId { get; private init; }
        public int D1Id { get; private init; }
        public int D2Id { get; private init; }
        public int D3Id { get; private init; }
        public int D4Id { get; private init; }
        public int GradeId { get; private init; }
        public int P1Id { get; private init; }
        public int P2Id { get; private init; }
        public int P4Id { get; private init; }
        public int CairoId { get; private init; }
        public int RiyadhId { get; private init; }
        public int AlexId { get; private init; }

        public Dictionary<string, int> Employees { get; } = [];
        public Dictionary<string, string> Users { get; } = [];

        public static readonly string[] People = ["SectorHead", "DeptHead", "ManagerAbove", "Manager", "Staff", "Other"];

        public static async Task<OrgData> SeedAsync(Context context)
        {
            var elite = new Company { Code = "ELITE", NameAr = "النخبة", NameEn = "Elite" };
            var madar = new Company { Code = "MADAR", NameAr = "المدار", NameEn = "Madar" };
            var admin = new Sector { Company = elite, Code = "ADM", NameAr = "الإداري", NameEn = "Admin" };
            var tech = new Sector { Company = elite, Code = "TECH", NameAr = "التقنية", NameEn = "Tech" };
            var biz = new Sector { Company = madar, Code = "BIZ", NameAr = "الأعمال", NameEn = "Biz" };
            var d1 = new Department { Sector = admin, Code = "D1", NameAr = "التنفيذية", NameEn = "Executive" };
            var d2 = new Department { Sector = admin, ParentDepartment = d1, Code = "D2", NameAr = "الموارد البشرية", NameEn = "HR" };
            var d3 = new Department { Sector = tech, Code = "D3", NameAr = "الهندسة", NameEn = "Engineering" };
            var d4 = new Department { Sector = biz, Code = "D4", NameAr = "المبيعات", NameEn = "Sales" };
            var grade = new Grade { Code = "G1", NameAr = "درجة", NameEn = "Grade", MinSalary = 1, MidSalary = 2, MaxSalary = 3 };
            var p1 = new Position { Department = d1, Grade = grade, NameAr = "مدير", NameEn = "Manager", ApprovedHeadcount = 5 };
            var p2 = new Position { Department = d2, Grade = grade, NameAr = "أخصائي", NameEn = "Specialist", ApprovedHeadcount = 2 };
            var p3 = new Position { Department = d3, Grade = grade, NameAr = "مهندس", NameEn = "Engineer", ApprovedHeadcount = 5 };
            var p4 = new Position { Department = d4, Grade = grade, NameAr = "مندوب", NameEn = "Rep", ApprovedHeadcount = 5 };
            var cairo = Branch(elite, "EG", "القاهرة", "Africa/Cairo");
            var riyadh = Branch(elite, "SA", "الرياض", "Asia/Riyadh");
            var alex = Branch(madar, "EG", "الإسكندرية", "Africa/Cairo");
            context.AddRange(elite, madar, admin, tech, biz, d1, d2, d3, d4, grade, p1, p2, p3, p4, cairo, riyadh, alex);
            await context.SaveChangesAsync();

            var people = People.ToDictionary(name => name, name => new Employee
            {
                Code = $"T-{name}",
                NameAr = name,
                NameEn = name,
                ServiceStatus = ServiceStatus.Active,
                HireDate = new DateOnly(2024, 1, 1),
            });
            context.AddRange(people.Values);
            await context.SaveChangesAsync();

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            EmployeeJobRecord Job(string name, Department department, Position position, string? manager = null, DateOnly? from = null, DateOnly? to = null) => new()
            {
                EmployeeId = people[name].Id,
                CompanyId = elite.Id,
                LocationId = cairo.Id,
                DepartmentId = department.Id,
                PositionId = position.Id,
                GradeId = grade.Id,
                ManagerEmployeeId = manager == null ? null : people[manager].Id,
                EffectiveFrom = from ?? new DateOnly(2024, 1, 1),
                EffectiveTo = to,
            };
            context.EmployeeJobRecords.AddRange(
                Job("SectorHead", d1, p1),
                Job("DeptHead", d1, p1),
                Job("ManagerAbove", d3, p3),
                Job("Manager", d1, p1, manager: "ManagerAbove"),
                Job("Staff", d2, p2, manager: "Manager"),
                Job("Other", d1, p1, to: today.AddDays(-1)),
                Job("Other", d3, p3, from: today));

            admin.HeadEmployeeId = people["SectorHead"].Id;
            d1.HeadEmployeeId = people["DeptHead"].Id;

            var data = new OrgData
            {
                EliteId = elite.Id, MadarId = madar.Id, AdminSectorId = admin.Id,
                D1Id = d1.Id, D2Id = d2.Id, D3Id = d3.Id, D4Id = d4.Id, GradeId = grade.Id,
                P1Id = p1.Id, P2Id = p2.Id, P4Id = p4.Id,
                CairoId = cairo.Id, RiyadhId = riyadh.Id, AlexId = alex.Id,
            };
            foreach (var (name, employee) in people)
            {
                data.Employees[name] = employee.Id;
                data.Users[name] = AddUser(context, name, employee.Id);
            }
            data.Users["HrUser"] = AddUser(context, "HrUser", null);
            data.Users["NoFileUser"] = AddUser(context, "NoFileUser", null);
            await context.SaveChangesAsync();
            return data;
        }

        private static Location Branch(Company company, string country, string city, string timeZone) => new()
        {
            Company = company,
            Country = country,
            NameAr = $"فرع {city}",
            NameEn = $"Branch {city}",
            City = city,
            Address = city,
            Latitude = 30,
            Longitude = 31,
            AttendanceRadius = 150,
            TimeZone = timeZone,
        };

        private static string AddUser(Context context, string name, int? employeeId)
        {
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = $"t_{name}",
                NormalizedUserName = $"T_{name.ToUpperInvariant()}",
                Email = $"{name}@test.local",
                NormalizedEmail = $"{name.ToUpperInvariant()}@TEST.LOCAL",
                SecurityStamp = Guid.NewGuid().ToString(),
                NameAr = name,
                NameEn = name,
                EmployeeId = employeeId,
            };
            context.Users.Add(user);
            return user.Id;
        }
    }
}
