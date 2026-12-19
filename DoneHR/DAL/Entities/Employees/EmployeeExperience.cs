namespace DAL.Entities.Employees
{
    /// <summary>A job the employee held before joining; no end date for one still held.</summary>
    public class EmployeeExperience : BaseEntity
    {
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;
        public string CompanyName { get; set; } = string.Empty;
        public string JobTitle { get; set; } = string.Empty;
        public DateOnly StartDate { get; set; }
        public DateOnly? EndDate { get; set; }
    }
}
