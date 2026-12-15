using DAL.Entities.Identity;

namespace DAL.Entities.Organization
{
    /// <summary>
    /// A position of a department with its grade and approved headcount. Each title is unique inside its
    /// department. The suggested role is offered when the holder's account is made; it grants nothing by
    /// itself. An active position has an active department and grade. It is deactivated, never deleted.
    /// </summary>
    public class Position : BaseEntity
    {
        public string? NameAr { get; set; }
        public string? NameEn { get; set; }

        public int DepartmentId { get; set; }
        public Department Department { get; set; } = null!;

        public int GradeId { get; set; }
        public Grade Grade { get; set; } = null!;

        public string? SuggestedRoleId { get; set; }
        public ApplicationRole? SuggestedRole { get; set; }

        public int ApprovedHeadcount { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
