using BLL.ViewModels.Employees;
using Helper;

namespace BLL.Services
{
    public interface IContractsService : IScopedService
    {
        Task<(List<ContractVM> Contracts, int TotalCount)> GetContractsAsync(GetContractsVM model);
        Task<List<ContractVM>> GetVersionsAsync(GetContractVersionsVM model);
        Task<ContractVM> AddContractAsync(AddContractVM model);
        Task<ContractVM> EditContractAsync(EditContractVM model);
        Task<ContractVM> RenewContractAsync(RenewContractVM model);
    }
}
