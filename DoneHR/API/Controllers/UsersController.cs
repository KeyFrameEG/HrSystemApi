using BLL.Services;
using BLL.ViewModels.Users;
using Helper;
using Helper.Auth;
using Helper.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace API.Controllers
{
    /// <summary>The users tab of the users and permissions screen.</summary>
    [ApiController]
    [Authorize(Permission.HrUsers.Manage)]
    [Route("api/[controller]/[action]")]
    public class UsersController : ControllerBase
    {
        private readonly IUsersService _users;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public UsersController(IUsersService users, IStringLocalizer<SharedResource> localizer)
        {
            _users = users;
            _localizer = localizer;
        }

        [HttpPost]
        public async Task<RequestResponse<List<UserVM>>> GetUsers(GetUsersVM model)
        {
            var (users, totalCount) = await _users.GetUsersAsync(model);
            var response = Succeeded(users, "RequestSucceeded");
            response.TotalCount = totalCount;
            return response;
        }

        [HttpGet]
        public async Task<RequestResponse<UserVM>> GetUserById(string id) =>
            Succeeded(await _users.GetUserByIdAsync(id), "RequestSucceeded");

        [HttpPost]
        public async Task<RequestResponse<string>> AddUser(AddUserVM model) =>
            Succeeded(await _users.AddUserAsync(model), "UserAdded");

        [HttpPost]
        public async Task<RequestResponse> EditUser(EditUserVM model)
        {
            await _users.EditUserAsync(model);
            return Succeeded("UserEdited");
        }

        [HttpPost]
        public async Task<RequestResponse> SetActive(SetUserActiveVM model)
        {
            await _users.SetActiveAsync(model);
            return Succeeded(model.IsActive ? "UserActivated" : "UserDeactivated");
        }

        [HttpPost]
        public async Task<RequestResponse> SetRoles(SetUserRolesVM model)
        {
            await _users.SetRolesAsync(model);
            return Succeeded("UserRolesSaved");
        }

        [HttpPost]
        public async Task<RequestResponse> LinkEmployee(LinkEmployeeVM model)
        {
            await _users.LinkEmployeeAsync(model);
            return Succeeded("EmployeeLinked");
        }

        private RequestResponse<T> Succeeded<T>(T data, string messageKey) =>
            new() { IsDone = true, Message = _localizer[messageKey], Data = data };

        private RequestResponse Succeeded(string messageKey) =>
            new(isDone: true) { Message = _localizer[messageKey] };
    }
}
