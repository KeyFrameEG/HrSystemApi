namespace DAL.Entities.Audit
{
    /// <summary>One time a user was shown a sensitive field group of an employee. CreatedBy is the viewer.</summary>
    public class SensitiveViewLog : BaseEntity
    {
        public int EmployeeId { get; set; }
        public string FieldGroup { get; set; } = string.Empty;

        /// <summary>The request that showed it, such as "POST /api/Employees/GetEmployeeById".</summary>
        public string Endpoint { get; set; } = string.Empty;
    }
}
