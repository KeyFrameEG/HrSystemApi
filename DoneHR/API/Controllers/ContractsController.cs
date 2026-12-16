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
    /// <summary>Contracts (screens ش06 and ش07): HrContract.List within the user's scope, HrContract.Manage to add, amend, and renew.</summary>
    [ApiController]
    [Phase(3)]
    [Route("api/[controller]/[action]")]
    public class ContractsController : ControllerBase
    {
        private readonly IContractsService _contracts;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public ContractsController(IContractsService contracts, IStringLocalizer<SharedResource> localizer)
        {
            _contracts = contracts;
            _localizer = localizer;
        }

        [HttpPost]
        [Authorize(Permission.HrContract.List)]
        public async Task<RequestResponse<List<ContractVM>>> GetContracts(GetContractsVM model)
        {
            var (contracts, totalCount) = await _contracts.GetContractsAsync(model);
            return new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = contracts, TotalCount = totalCount };
        }

        [HttpGet]
        [Authorize(Permission.HrContract.List)]
        public async Task<RequestResponse<List<ContractVM>>> GetVersions([FromQuery] GetContractVersionsVM model) =>
            new() { IsDone = true, Message = _localizer["RequestSucceeded"], Data = await _contracts.GetVersionsAsync(model) };

        [HttpPost]
        [Authorize(Permission.HrContract.Manage)]
        public async Task<RequestResponse<ContractVM>> AddContract([FromForm] AddContractVM model)
        {
            var contract = await _contracts.AddContractAsync(model);
            return new() { IsDone = true, Message = _localizer["ContractAdded"], Data = contract, OutId = contract.Id };
        }

        [HttpPost]
        [Authorize(Permission.HrContract.Manage)]
        public async Task<RequestResponse<ContractVM>> EditContract([FromForm] EditContractVM model)
        {
            var contract = await _contracts.EditContractAsync(model);
            return new() { IsDone = true, Message = _localizer["ContractSaved"], Data = contract, OutId = contract.Id };
        }

        [HttpPost]
        [Authorize(Permission.HrContract.Manage)]
        public async Task<RequestResponse<ContractVM>> RenewContract([FromForm] RenewContractVM model)
        {
            var contract = await _contracts.RenewContractAsync(model);
            return new() { IsDone = true, Message = _localizer["ContractRenewed"], Data = contract, OutId = contract.Id };
        }
    }
}
