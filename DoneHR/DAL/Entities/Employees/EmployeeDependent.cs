using DAL.Entities.Lookups;

namespace DAL.Entities.Employees
{
    /// <summary>A family member who depends on the employee (insurance, allowances); only what a policy needs is kept.</summary>
    public class EmployeeDependent : BaseEntity
    {
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;
        public string Name { get; set; } = string.Empty;
        public int RelationshipId { get; set; }
        public Lookup Relationship { get; set; } = null!;
        public int? GenderId { get; set; }
        public Lookup? Gender { get; set; }
        public DateOnly? BirthDate { get; set; }
    }
}
