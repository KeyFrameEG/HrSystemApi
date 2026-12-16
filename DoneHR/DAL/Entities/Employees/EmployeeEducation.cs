using DAL.Entities.Lookups;

namespace DAL.Entities.Employees
{
    /// <summary>A degree or certificate of the employee; no end date while it is still in progress.</summary>
    public class EmployeeEducation : BaseEntity
    {
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;
        public int EducationLevelId { get; set; }
        public Lookup EducationLevel { get; set; } = null!;
        public string Institution { get; set; } = string.Empty;
        public string? Major { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
    }
}
