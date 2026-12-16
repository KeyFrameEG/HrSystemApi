using DAL.Entities.Lookups;

namespace DAL.Entities.Employees
{
    /// <summary>A person to call for an employee; one of an employee's contacts is the primary one.</summary>
    public class EmergencyContact : BaseEntity
    {
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;
        public string Name { get; set; } = string.Empty;
        public int RelationshipId { get; set; }
        public Lookup Relationship { get; set; } = null!;
        public string Phone { get; set; } = string.Empty;
        public bool IsPrimary { get; set; }
    }
}
