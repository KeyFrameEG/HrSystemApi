using System.Linq.Expressions;
using BLL.ViewModels.Employees;
using DAL;
using DAL.Entities.Employees;
using Microsoft.EntityFrameworkCore;

namespace BLL.Infrastructure.Employees
{
    /// <summary>
    /// The job card of a record (the "بيانات الوظيفة" card of the file, the before and after of a job change,
    /// and each step of the history), and the fields that differ between two cards.
    /// </summary>
    public static class JobCards
    {
        public static readonly Expression<Func<EmployeeJobRecord, EmployeeJobCardVM>> Card = j => new EmployeeJobCardVM
        {
            Company = new NamedRefVM { Id = j.CompanyId, Code = j.Company.Code, NameAr = j.Company.NameAr, NameEn = j.Company.NameEn },
            Sector = new NamedRefVM { Id = j.Department.SectorId, Code = j.Department.Sector.Code, NameAr = j.Department.Sector.NameAr, NameEn = j.Department.Sector.NameEn },
            Department = new NamedRefVM { Id = j.DepartmentId, Code = j.Department.Code, NameAr = j.Department.NameAr, NameEn = j.Department.NameEn },
            Position = new NamedRefVM { Id = j.PositionId, NameAr = j.Position.NameAr, NameEn = j.Position.NameEn },
            Grade = new NamedRefVM { Id = j.GradeId, Code = j.Grade.Code, NameAr = j.Grade.NameAr, NameEn = j.Grade.NameEn },
            EmploymentType = j.EmploymentType == null ? null : new NamedRefVM { Id = j.EmploymentType.Id, NameAr = j.EmploymentType.NameAr, NameEn = j.EmploymentType.NameEn },
            Manager = j.Manager == null ? null : new NamedRefVM { Id = j.Manager.Id, Code = j.Manager.Code, NameAr = j.Manager.NameAr, NameEn = j.Manager.NameEn },
            CostCenter = j.CostCenter == null ? null : new NamedRefVM { Id = j.CostCenter.Id, Code = j.CostCenter.Code, NameAr = j.CostCenter.NameAr, NameEn = j.CostCenter.NameEn },
            Location = new BranchRefVM { Id = j.LocationId, NameAr = j.Location.NameAr, NameEn = j.Location.NameEn, City = j.Location.City, Country = j.Location.Country },
            HireDate = j.Employee.HireDate,
            ProbationEndDate = j.Employee.ProbationEndDate,
            EffectiveFrom = j.EffectiveFrom,
            NoManagerReason = j.NoManagerReason,
        };

        /// <summary>The card of a record not saved yet (the "after" of a preview), its names read by id (a removed record keeps its name).</summary>
        public static async Task<EmployeeJobCardVM> DescribeAsync(this Context context, EmployeeJobRecord record, DateOnly hireDate, DateOnly? probationEndDate)
        {
            var card = await context.Departments.IgnoreQueryFilters().Where(d => d.Id == record.DepartmentId).Select(d => new EmployeeJobCardVM
            {
                Sector = new NamedRefVM { Id = d.SectorId, Code = d.Sector.Code, NameAr = d.Sector.NameAr, NameEn = d.Sector.NameEn },
                Department = new NamedRefVM { Id = d.Id, Code = d.Code, NameAr = d.NameAr, NameEn = d.NameEn },
            }).SingleAsync();
            card.Company = await context.Companies.IgnoreQueryFilters().Where(c => c.Id == record.CompanyId)
                .Select(c => new NamedRefVM { Id = c.Id, Code = c.Code, NameAr = c.NameAr, NameEn = c.NameEn }).SingleAsync();
            card.Location = await context.Locations.IgnoreQueryFilters().Where(l => l.Id == record.LocationId)
                .Select(l => new BranchRefVM { Id = l.Id, NameAr = l.NameAr, NameEn = l.NameEn, City = l.City, Country = l.Country }).SingleAsync();
            card.Position = await context.Positions.IgnoreQueryFilters().Where(p => p.Id == record.PositionId)
                .Select(p => new NamedRefVM { Id = p.Id, NameAr = p.NameAr, NameEn = p.NameEn }).SingleAsync();
            card.Grade = await context.Grades.IgnoreQueryFilters().Where(g => g.Id == record.GradeId)
                .Select(g => new NamedRefVM { Id = g.Id, Code = g.Code, NameAr = g.NameAr, NameEn = g.NameEn }).SingleAsync();
            card.Manager = await context.Employees.IgnoreQueryFilters().Where(e => e.Id == record.ManagerEmployeeId)
                .Select(e => new NamedRefVM { Id = e.Id, Code = e.Code, NameAr = e.NameAr, NameEn = e.NameEn }).SingleOrDefaultAsync();
            card.CostCenter = await context.CostCenters.IgnoreQueryFilters().Where(c => c.Id == record.CostCenterId)
                .Select(c => new NamedRefVM { Id = c.Id, Code = c.Code, NameAr = c.NameAr, NameEn = c.NameEn }).SingleOrDefaultAsync();
            card.EmploymentType = await context.Lookups.IgnoreQueryFilters().Where(l => l.Id == record.EmploymentTypeId)
                .Select(l => new NamedRefVM { Id = l.Id, NameAr = l.NameAr, NameEn = l.NameEn }).SingleOrDefaultAsync();
            card.HireDate = hireDate;
            card.ProbationEndDate = probationEndDate;
            card.EffectiveFrom = record.EffectiveFrom;
            card.NoManagerReason = record.NoManagerReason;
            return card;
        }

        /// <summary>The job fields that differ; with no card before (the hire), every field that has a value.</summary>
        public static List<JobFieldChangeVM> Changes(EmployeeJobCardVM? before, EmployeeJobCardVM after)
        {
            var changes = new List<JobFieldChangeVM>();
            void Compare(string field, NamedRefVM? old, NamedRefVM? updated)
            {
                if (old?.Id != updated?.Id)
                    changes.Add(new JobFieldChangeVM { Field = field, Before = old, After = updated });
            }

            Compare(JobFields.Company, before?.Company, after.Company);
            Compare(JobFields.Location, before?.Location, after.Location);
            Compare(JobFields.Department, before?.Department, after.Department);
            Compare(JobFields.Position, before?.Position, after.Position);
            Compare(JobFields.Grade, before?.Grade, after.Grade);
            Compare(JobFields.Manager, before?.Manager, after.Manager);
            Compare(JobFields.CostCenter, before?.CostCenter, after.CostCenter);
            Compare(JobFields.EmploymentType, before?.EmploymentType, after.EmploymentType);
            if (before?.NoManagerReason != after.NoManagerReason)
                changes.Add(new JobFieldChangeVM { Field = JobFields.NoManagerReason, BeforeText = before?.NoManagerReason, AfterText = after.NoManagerReason });
            return changes;
        }

        public static JobFieldChangeVM StatusChange(ServiceStatus? before, ServiceStatus after) =>
            new() { Field = JobFields.ServiceStatus, BeforeText = before?.ToString(), AfterText = after.ToString() };

        /// <summary>What a change waiting for its date will change, against the employee's latest record.</summary>
        public static async Task<List<JobFieldChangeVM>> PendingChangesAsync(this Context context, IJobChangeApplier applier, JobChange change)
        {
            var before = await applier.LatestRecordAsync(change.EmployeeId);
            var beforeCard = await context.EmployeeJobRecords.Where(j => j.Id == before.Id).Select(Card).SingleAsync();
            var afterCard = await context.DescribeAsync(await applier.BuildRecordAsync(change, before), beforeCard.HireDate, beforeCard.ProbationEndDate);
            var changes = Changes(beforeCard, afterCard);
            if (change.NewStatus is ServiceStatus status)
                changes.Add(StatusChange(await context.Employees.Where(e => e.Id == change.EmployeeId).Select(e => e.ServiceStatus).FirstAsync(), status));
            return changes;
        }

        /// <summary>The names of the users who made changes, by user id.</summary>
        public static Task<Dictionary<string, NamedRefVM>> AuthorsAsync(this Context context, IEnumerable<string?> userIds)
        {
            var ids = userIds.OfType<string>().Distinct().ToList();
            return context.Users.Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => new NamedRefVM { NameAr = u.NameAr, NameEn = u.NameEn });
        }
    }

    /// <summary>The field keys of a job change's before and after.</summary>
    public static class JobFields
    {
        public const string Company = "Company";
        public const string Location = "Location";
        public const string Department = "Department";
        public const string Position = "Position";
        public const string Grade = "Grade";
        public const string Manager = "Manager";
        public const string NoManagerReason = "NoManagerReason";
        public const string CostCenter = "CostCenter";
        public const string EmploymentType = "EmploymentType";
        public const string ServiceStatus = "ServiceStatus";
    }
}
