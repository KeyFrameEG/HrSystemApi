namespace BLL.ViewModels.Audit
{
    /// <summary>Every filter is optional; the dates are inclusive (UTC days). Newest first.</summary>
    public class GetAuditLogVM
    {
        public string? EntityType { get; set; }
        public string? EntityId { get; set; }
        public string? UserId { get; set; }
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class AuditLogVM
    {
        public int Id { get; set; }
        public string EntityType { get; set; } = string.Empty;
        public string EntityId { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public List<AuditChangeVM> Changes { get; set; } = [];

        /// <summary>Null for a change made by the system (the seeder or a job).</summary>
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public DateTime At { get; set; }
    }

    public class AuditChangeVM
    {
        public string Field { get; set; } = string.Empty;
        public string? Old { get; set; }
        public string? New { get; set; }
    }

    public class GetSensitiveViewsVM
    {
        public int? EmployeeId { get; set; }
        public string? UserId { get; set; }
        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class SensitiveViewVM
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string FieldGroup { get; set; } = string.Empty;
        public string Endpoint { get; set; } = string.Empty;
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public DateTime At { get; set; }
    }
}
