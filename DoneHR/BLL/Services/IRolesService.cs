using BLL.ViewModels.Roles;
using Helper;

namespace BLL.Services
{
    public interface IRolesService : IScopedService
    {
        Task<List<RoleVM>> GetRolesAsync();
        Task<List<PermissionGroupVM>> GetPermissionsAsync();
        Task<string> AddRoleAsync(AddRoleVM model);
        Task EditRoleAsync(EditRoleVM model);
        Task SetRolePermissionsAsync(SetRolePermissionsVM model);
        Task DeleteRoleAsync(DeleteRoleVM model);
        List<FieldAccessVM> GetFieldAccessMatrix();
    }
}
