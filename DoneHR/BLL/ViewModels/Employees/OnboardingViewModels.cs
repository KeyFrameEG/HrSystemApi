using Helper;
using Microsoft.AspNetCore.Http;

namespace BLL.ViewModels.Employees
{
    /// <summary>
    /// An item of the template. OwnerKind is Hr, LineManager, User (OwnerUser), or Role (OwnerRole);
    /// OffsetDays counts from the start date, negative before it.
    /// </summary>
    public class OnboardingTemplateItemVM
    {
        public int Id { get; set; }
        public string TitleAr { get; set; } = string.Empty;
        public string TitleEn { get; set; } = string.Empty;
        public string OwnerKind { get; set; } = string.Empty;
        public IdentityRefVM? OwnerUser { get; set; }
        public IdentityRefVM? OwnerRole { get; set; }
        public int OffsetDays { get; set; }
        public bool RequiresProof { get; set; }
    }

    /// <summary>The whole template in its order: an item with Id 0 is added, an existing item left out is removed.</summary>
    public class SaveOnboardingTemplateVM
    {
        public List<SaveOnboardingTemplateItemVM> Items { get; set; } = [];
    }

    /// <summary>OwnerUserId only for User, OwnerRoleId only for Role.</summary>
    public class SaveOnboardingTemplateItemVM
    {
        public int Id { get; set; }
        public string? TitleAr { get; set; }
        public string? TitleEn { get; set; }
        public string? OwnerKind { get; set; }
        public string? OwnerUserId { get; set; }
        public string? OwnerRoleId { get; set; }
        public int OffsetDays { get; set; }
        public bool RequiresProof { get; set; }
    }

    /// <summary>A user or a role, by its identity id.</summary>
    public class IdentityRefVM
    {
        public string Id { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
    }

    public class GetOnboardingChecklistVM
    {
        public int EmployeeId { get; set; }
    }

    /// <summary>A new employee's checklist: Progress is the percent of items done; Items are those the user may see.</summary>
    public class OnboardingChecklistVM
    {
        public NamedRefVM Employee { get; set; } = new();
        public int Progress { get; set; }
        public int ItemCount { get; set; }
        public int DoneCount { get; set; }
        public List<OnboardingItemVM> Items { get; set; } = [];
    }

    /// <summary>
    /// An item of a checklist. Status is NotStarted, InProgress, WaitingProof, or Done; CanUpdate tells whether
    /// the user may change it; ExternalTaskId links it to a task in Done (empty until P15-A7).
    /// </summary>
    public class OnboardingItemVM
    {
        public int Id { get; set; }
        public NamedRefVM Employee { get; set; } = new();
        public string TitleAr { get; set; } = string.Empty;
        public string TitleEn { get; set; } = string.Empty;
        public string OwnerKind { get; set; } = string.Empty;
        public IdentityRefVM? OwnerUser { get; set; }
        public IdentityRefVM? OwnerRole { get; set; }
        public DateOnly DueDate { get; set; }
        public bool IsOverdue { get; set; }
        public string Status { get; set; } = string.Empty;
        public bool RequiresProof { get; set; }
        public string? ProofFileName { get; set; }
        public string? ProofOriginalName { get; set; }
        public string? Notes { get; set; }
        public DateTime? DoneAt { get; set; }
        public IdentityRefVM? DoneBy { get; set; }
        public int? ExternalTaskId { get; set; }
        public bool CanUpdate { get; set; }
    }

    /// <summary>Notes replace the item's notes (empty clears them); ProofFile replaces its proof.</summary>
    public class UpdateOnboardingItemVM
    {
        public int Id { get; set; }
        public string? Status { get; set; }
        public string? Notes { get; set; }
        public IFormFile? ProofFile { get; set; }
    }

    /// <summary>The items the user owns (their own, their roles', and HR's for the employees they see with HrOnboarding.Manage); OpenOnly leaves out the done ones.</summary>
    public class GetMyOnboardingItemsVM : PagingParameters
    {
        public string? Status { get; set; }
        public bool OpenOnly { get; set; } = true;
    }
}
