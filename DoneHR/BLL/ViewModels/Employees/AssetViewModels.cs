using Helper;
using Microsoft.AspNetCore.Http;

namespace BLL.ViewModels.Employees
{
    /// <summary>AvailableOnly keeps the active assets nobody holds (to hand one); Search matches the description or the serial.</summary>
    public class GetAssetsVM : PagingParameters
    {
        public int? AssetTypeId { get; set; }
        public string? Search { get; set; }
        public bool AvailableOnly { get; set; }
        public bool IncludeInactive { get; set; }
    }

    /// <summary>An asset. Holder is the employee who has it now, given only when the user sees that employee; IsHanded is always given.</summary>
    public class AssetVM
    {
        public int Id { get; set; }
        public NamedRefVM AssetType { get; set; } = new();
        public string Description { get; set; } = string.Empty;
        public string? SerialNumber { get; set; }
        public bool IsActive { get; set; }
        public bool IsHanded { get; set; }
        public NamedRefVM? Holder { get; set; }
    }

    /// <summary>Id 0 adds an asset; otherwise the asset is edited.</summary>
    public class SaveAssetVM
    {
        public int Id { get; set; }
        public int AssetTypeId { get; set; }
        public string? Description { get; set; }
        public string? SerialNumber { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>Status is Handed (open) or Returned; Search matches the employee's name or code, or the asset's description or serial.</summary>
    public class GetAssignmentsVM : PagingParameters
    {
        public string? Status { get; set; }
        public int? EmployeeId { get; set; }
        public int? AssetTypeId { get; set; }
        public string? Search { get; set; }
    }

    public class AssetAssignmentVM
    {
        public int Id { get; set; }
        public AssetVM Asset { get; set; } = new();
        public NamedRefVM Employee { get; set; } = new();
        public string Status { get; set; } = string.Empty;
        public DateOnly HandedOn { get; set; }
        public string? HandedCondition { get; set; }
        public string? HandProofFileName { get; set; }
        public string? HandProofOriginalName { get; set; }
        public DateOnly? ReturnedOn { get; set; }
        public string? ReturnedCondition { get; set; }
        public string? ReturnProofFileName { get; set; }
        public string? ReturnProofOriginalName { get; set; }
    }

    public class AssignAssetVM
    {
        public int AssetId { get; set; }
        public int EmployeeId { get; set; }
        public DateOnly? HandedOn { get; set; }
        public string? Condition { get; set; }
        public IFormFile? ProofFile { get; set; }
    }

    /// <summary>Id is the open assignment.</summary>
    public class ReturnAssetVM
    {
        public int Id { get; set; }
        public DateOnly? ReturnedOn { get; set; }
        public string? Condition { get; set; }
        public IFormFile? ProofFile { get; set; }
    }

    /// <summary>An asset the employee holds now, on the employee file.</summary>
    public class OpenAssetVM
    {
        public int AssignmentId { get; set; }
        public NamedRefVM AssetType { get; set; } = new();
        public string Description { get; set; } = string.Empty;
        public string? SerialNumber { get; set; }
        public DateOnly HandedOn { get; set; }
    }
}
