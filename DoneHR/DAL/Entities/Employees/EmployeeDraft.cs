namespace DAL.Entities.Employees
{
    /// <summary>
    /// An employee being created and saved before it is complete. It is not an employee: it is counted and
    /// listed nowhere but in the drafts. Data is the form as JSON, without the password and the contract
    /// file; the names are kept apart for the drafts list.
    /// </summary>
    public class EmployeeDraft : BaseEntity
    {
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }
        public string Data { get; set; } = string.Empty;
    }
}
