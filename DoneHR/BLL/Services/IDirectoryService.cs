using BLL.ViewModels.Employees;
using Helper;

namespace BLL.Services
{
    public interface IDirectoryService : IScopedService
    {
        Task<(List<EmployeeListItemVM> Employees, int TotalCount)> GetEmployeesAsync(GetEmployeesVM model);
        Task<OrgChartVM> GetOrgChartAsync(GetOrgChartVM model);
        Task<List<EmployeePickerItemVM>> GetEmployeePickerAsync(GetEmployeePickerVM model);
    }
}
