using API.Filters;
using BLL.Services;
using BLL.ViewModels.Employees;
using Helper;
using Helper.Auth;
using Helper.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace API.Controllers
{
    /// <summary>Company assets handed to employees and returned (screen ش10), for HrAsset.Manage.</summary>
    [ApiController]
    [Phase(3)]
    [Route("api/[controller]/[action]")]
    [Authorize(Permission.HrAsset.Manage)]
    public class AssetsController : ControllerBase
    {
        private readonly IAssetsService _assets;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public AssetsController(IAssetsService assets, IStringLocalizer<SharedResource> localizer)
        {
            _assets = assets;
            _localizer = localizer;
        }

        [HttpPost]
        public async Task<RequestResponse<List<AssetVM>>> GetAssets(GetAssetsVM model)
        {
            var (assets, totalCount) = await _assets.GetAssetsAsync(model);
            return new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = assets, TotalCount = totalCount };
        }

        [HttpPost]
        public async Task<RequestResponse<AssetVM>> SaveAsset(SaveAssetVM model)
        {
            var asset = await _assets.SaveAssetAsync(model);
            return new() { IsDone = true, Message = _localizer["AssetSaved"], Data = asset, OutId = asset.Id };
        }

        [HttpPost]
        public async Task<RequestResponse<List<AssetAssignmentVM>>> GetAssignments(GetAssignmentsVM model)
        {
            var (assignments, totalCount) = await _assets.GetAssignmentsAsync(model);
            return new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = assignments, TotalCount = totalCount };
        }

        [HttpPost]
        public async Task<RequestResponse<AssetAssignmentVM>> Assign([FromForm] AssignAssetVM model)
        {
            var assignment = await _assets.AssignAsync(model);
            return new() { IsDone = true, Message = _localizer["AssetAssigned"], Data = assignment, OutId = assignment.Id };
        }

        [HttpPost]
        public async Task<RequestResponse<AssetAssignmentVM>> Return([FromForm] ReturnAssetVM model)
        {
            var assignment = await _assets.ReturnAsync(model);
            return new() { IsDone = true, Message = _localizer["AssetReturned"], Data = assignment, OutId = assignment.Id };
        }
    }
}
