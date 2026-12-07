using Helper;

namespace BLL.ViewModels.Users
{
    /// <summary>
    /// The filters of the users list. Search looks in the user name, the email, and both names;
    /// HasEmployee filters users with or without a linked employee file. SortBy is one of userName,
    /// email, nameAr, nameEn, createdAt (the default, newest first).
    /// </summary>
    public class GetUsersVM : PagingParameters
    {
        public string? Search { get; set; }
        public string? RoleId { get; set; }
        public bool? IsActive { get; set; }
        public bool? HasEmployee { get; set; }
    }

    /// <summary>
    /// A user on the users screen. EmployeeCode is filled from P3-A1 (the employee table) and
    /// DoneLink from Phase 15 (the link to the Done account); both are null until then.
    /// </summary>
    public class UserVM
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string PreferredLanguage { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool IsLockedOut { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? EmployeeId { get; set; }
        public string? EmployeeCode { get; set; }
        public string? DoneLink { get; set; }
        public List<UserRoleVM> Roles { get; set; } = [];
    }

    public class UserRoleVM
    {
        public string Id { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string? SystemKey { get; set; }
    }

    /// <summary>The admin sets the first password; the user changes it after logging in.</summary>
    public class AddUserVM
    {
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string PreferredLanguage { get; set; } = "ar";
        public List<string> RoleIds { get; set; } = [];
    }

    /// <summary>The user name is the login and does not change.</summary>
    public class EditUserVM
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string PreferredLanguage { get; set; } = "ar";
    }

    public class SetUserActiveVM
    {
        public string Id { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    /// <summary>The full list of the user's roles after the change.</summary>
    public class SetUserRolesVM
    {
        public string UserId { get; set; } = string.Empty;
        public List<string> RoleIds { get; set; } = [];
    }

    public class LinkEmployeeVM
    {
        public string UserId { get; set; } = string.Empty;
        public int EmployeeId { get; set; }
    }
}
