namespace BLL.ViewModels.Roles
{
    /// <summary>A role on the roles screen. Permissions are the keys it holds.</summary>
    public class RoleVM
    {
        public string Id { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public bool IsSystem { get; set; }
        public string? SystemKey { get; set; }
        public int UsersCount { get; set; }
        public List<string> Permissions { get; set; } = [];
    }

    public class PermissionVM
    {
        public string Key { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
    }

    public class PermissionGroupVM
    {
        public string Key { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public List<PermissionVM> Permissions { get; set; } = [];
    }

    /// <summary>A new role gets only the permissions listed here (none when empty).</summary>
    public class AddRoleVM
    {
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public List<string> Permissions { get; set; } = [];
    }

    /// <summary>Only the names on screen; a system role keeps its SystemKey.</summary>
    public class EditRoleVM
    {
        public string Id { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
    }

    /// <summary>The full list of the role's permissions after the change.</summary>
    public class SetRolePermissionsVM
    {
        public string RoleId { get; set; } = string.Empty;
        public List<string> Permissions { get; set; } = [];
    }

    public class DeleteRoleVM
    {
        public string Id { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of the "who sees what" tab (plan section 4.5), in the request language. Permissions are
    /// the keys that open the field group; ViewIsLogged means each view writes a sensitive-view record.
    /// </summary>
    public class FieldAccessVM
    {
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string WhoSees { get; set; } = string.Empty;
        public List<string> Permissions { get; set; } = [];
        public bool ViewIsLogged { get; set; }
    }
}
