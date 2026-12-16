using DAL.Entities.Files;

namespace DAL.Entities.Employees
{
    /// <summary>
    /// An asset handed to an employee, open until its return is recorded; an asset has one open assignment at
    /// most. Each side keeps its date, the asset's condition, and an optional proof of receipt (a signed paper
    /// scanned). Open assignments block the clearance of a leaving employee (P6-A2).
    /// </summary>
    public class AssetAssignment : BaseEntity
    {
        public int AssetId { get; set; }
        public Asset Asset { get; set; } = null!;

        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;

        public DateOnly HandedOn { get; set; }
        public string? HandedCondition { get; set; }
        public int? HandProofFileId { get; set; }
        public StoredFile? HandProofFile { get; set; }

        public DateOnly? ReturnedOn { get; set; }
        public string? ReturnedCondition { get; set; }
        public int? ReturnProofFileId { get; set; }
        public StoredFile? ReturnProofFile { get; set; }
    }
}
