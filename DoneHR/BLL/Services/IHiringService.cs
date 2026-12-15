using BLL.ViewModels.Employees;
using Helper;

namespace BLL.Services
{
    public interface IHiringService : IScopedService
    {
        Task<List<AccountOptionVM>> GetAccountPickerAsync(GetAccountPickerVM model);
        Task<List<ManagerOptionVM>> GetManagerPickerAsync(GetManagerPickerVM model);
        Task<PersonCheckVM> CheckPersonAsync(CheckPersonVM model);
        Task<CreateOptionsVM> GetCreateOptionsAsync();

        /// <summary>OverHeadcount: saved beyond the position's approved headcount (Org.HeadcountOverflow is Warn).</summary>
        Task<(EmployeeCreatedVM Employee, bool OverHeadcount)> CreateEmployeeAsync(CreateEmployeeVM model);
    }
}
