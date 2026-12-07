using BLL.ViewModels.Users;
using Helper;

namespace BLL.Services
{
    public interface IUsersService : IScopedService
    {
        Task<(List<UserVM> Users, int TotalCount)> GetUsersAsync(GetUsersVM model);
        Task<UserVM> GetUserByIdAsync(string id);
        Task<string> AddUserAsync(AddUserVM model);
        Task EditUserAsync(EditUserVM model);
        Task SetActiveAsync(SetUserActiveVM model);
        Task SetRolesAsync(SetUserRolesVM model);
        Task LinkEmployeeAsync(LinkEmployeeVM model);
    }
}
