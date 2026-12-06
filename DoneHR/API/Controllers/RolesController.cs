using BLL.Services;
using BLL.ViewModels.Roles;
using Helper;
using Helper.Auth;
using Helper.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace API.Controllers
{
    /// <summary>Roles, their permissions, and the "who sees what" tab of the users and permissions screen.</summary>
    [ApiController]
    [Authorize(Permission.HrRoles.Manage)]
    [Route("api/[controller]/[action]")]
    public class RolesController : ControllerBase
    {
        private readonly IRolesService _roles;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public RolesController(IRolesService roles, IStringLocalizer<SharedResource> localizer)
        {
            _roles = roles;
            _localizer = localizer;
        }

        [HttpGet]
        public async Task<RequestResponse<List<RoleVM>>> GetRoles() =>
            Succeeded(await _roles.GetRolesAsync(), "RequestSucceeded");

        [HttpGet]
        public async Task<RequestResponse<List<PermissionGroupVM>>> GetPermissions() =>
            Succeeded(await _roles.GetPermissionsAsync(), "RequestSucceeded");

        [HttpPost]
        public async Task<RequestResponse<string>> AddRole(AddRoleVM model) =>
            Succeeded(await _roles.AddRoleAsync(model), "RoleAdded");

        [HttpPost]
        public async Task<RequestResponse> EditRole(EditRoleVM model)
        {
            await _roles.EditRoleAsync(model);
            return Succeeded("RoleEdited");
        }

        [HttpPost]
        public async Task<RequestResponse> SetRolePermissions(SetRolePermissionsVM model)
        {
            await _roles.SetRolePermissionsAsync(model);
            return Succeeded("RolePermissionsSaved");
        }

        [HttpPost]
        public async Task<RequestResponse> DeleteRole(DeleteRoleVM model)
        {
            await _roles.DeleteRoleAsync(model);
            return Succeeded("RoleDeleted");
        }

        [HttpGet]
        public RequestResponse<List<FieldAccessVM>> GetFieldAccessMatrix() =>
            Succeeded(_roles.GetFieldAccessMatrix(), "RequestSucceeded");

        private RequestResponse<T> Succeeded<T>(T data, string messageKey) =>
            new() { IsDone = true, Message = _localizer[messageKey], Data = data };

        private RequestResponse Succeeded(string messageKey) =>
            new(isDone: true) { Message = _localizer[messageKey] };
    }
}
