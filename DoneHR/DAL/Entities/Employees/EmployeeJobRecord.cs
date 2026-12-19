using DAL.Entities.Lookups;
using DAL.Entities.Organization;

namespace DAL.Entities.Employees
{
    /// <summary>
    /// The job data of an employee from a day: a change adds a record and closes the one before it, never
    /// edits it. The record in force on a day has EffectiveFrom on or before it and EffectiveTo empty or
    /// on or after it. The department and the branch are of the record's company.
    /// </summary>
    public class EmployeeJobRecord : BaseEntity
    {
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;

        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
        public int LocationId { get; set; }
        public Location Location { get; set; } = null!;
        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;
        public int PositionId { get; set; }
        public Position Position { get; set; } = null!;
        public int GradeId { get; set; }
        public Grade Grade { get; set; } = null!;

        public int? ManagerEmployeeId { get; set; }
        public Employee? Manager { get; set; }

        public int? EmploymentTypeId { get; set; }
        public Lookup? EmploymentType { get; set; }
        public int? CostCenterId { get; set; }
        public CostCenter? CostCenter { get; set; }

        public DateOnly EffectiveFrom { get; set; }
        public DateOnly? EffectiveTo { get; set; }
        public JobChangeType ChangeType { get; set; }

        /// <summary>Why the change was made (the hire has none).</summary>
        public string? Reason { get; set; }

        /// <summary>Why the employee has no line manager: the top of the structure.</summary>
        public string? NoManagerReason { get; set; }
    }
}
