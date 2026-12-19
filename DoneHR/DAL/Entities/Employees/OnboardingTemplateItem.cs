using DAL.Entities.Identity;

namespace DAL.Entities.Employees
{
    /// <summary>
    /// An item of the onboarding template: what to do, who does it, and when, in days from the start date
    /// (negative before it). The seeder adds a starting list once; HR edits it. A checklist copies its items,
    /// so a change reaches the employees created after it only.
    /// </summary>
    public class OnboardingTemplateItem : BaseEntity
    {
        public string TitleAr { get; set; } = string.Empty;
        public string TitleEn { get; set; } = string.Empty;
        public OnboardingOwnerKind OwnerKind { get; set; }
        public string? OwnerUserId { get; set; }
        public ApplicationUser? OwnerUser { get; set; }
        public string? OwnerRoleId { get; set; }
        public ApplicationRole? OwnerRole { get; set; }
        public int OffsetDays { get; set; }
        public bool RequiresProof { get; set; }
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// Who does an item: HR (the holders of HrOnboarding.Manage who see the employee), the employee's line
    /// manager, one user, or every user of a role (IT, for example).
    /// </summary>
    public enum OnboardingOwnerKind
    {
        Hr,
        LineManager,
        User,
        Role,
    }
}
