using DAL.Entities.Files;
using DAL.Entities.Identity;

namespace DAL.Entities.Employees
{
    /// <summary>The onboarding checklist of a new employee, made once from the template when the employee is created.</summary>
    public class OnboardingChecklist : BaseEntity
    {
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;
        public List<OnboardingItem> Items { get; set; } = [];
    }

    /// <summary>
    /// An item copied from the template. A line manager item names the manager's user when the checklist is
    /// made (HR's when the employee has no manager with an account). ExternalTaskId links the item to a task in
    /// Done (P15-A7).
    /// </summary>
    public class OnboardingItem : BaseEntity
    {
        public int ChecklistId { get; set; }
        public OnboardingChecklist Checklist { get; set; } = null!;
        public string TitleAr { get; set; } = string.Empty;
        public string TitleEn { get; set; } = string.Empty;
        public OnboardingOwnerKind OwnerKind { get; set; }
        public string? OwnerUserId { get; set; }
        public ApplicationUser? OwnerUser { get; set; }
        public string? OwnerRoleId { get; set; }
        public ApplicationRole? OwnerRole { get; set; }
        public DateOnly DueDate { get; set; }
        public OnboardingItemStatus Status { get; set; }
        public bool RequiresProof { get; set; }
        public int? ProofFileId { get; set; }
        public StoredFile? ProofFile { get; set; }
        public string? Notes { get; set; }
        public DateTime? DoneAt { get; set; }
        public string? DoneByUserId { get; set; }
        public ApplicationUser? DoneByUser { get; set; }
        public int SortOrder { get; set; }
        public int? ExternalTaskId { get; set; }
    }

    public enum OnboardingItemStatus
    {
        NotStarted,
        InProgress,
        WaitingProof,
        Done,
    }
}
