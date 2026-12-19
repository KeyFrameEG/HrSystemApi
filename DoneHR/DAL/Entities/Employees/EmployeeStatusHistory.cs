namespace DAL.Entities.Employees
{
    /// <summary>One service status of an employee from a day, with its reason; rows are only added.</summary>
    public class EmployeeStatusHistory : BaseEntity
    {
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;

        public ServiceStatus Status { get; set; }
        public DateOnly EffectiveFrom { get; set; }
        public string? Reason { get; set; }
    }
}
