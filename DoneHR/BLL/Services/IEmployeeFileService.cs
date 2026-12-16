using BLL.ViewModels.Employees;
using Helper;

namespace BLL.Services
{
    public interface IEmployeeFileService : IScopedService
    {
        Task<EmployeeFileVM> GetEmployeeByIdAsync(int id);
        Task<EmployeeSectionVM> GetSectionAsync(GetSectionVM model);
        Task<MyDataExportVM> ExportMyDataAsync();
        Task SetPhotoAsync(SetPhotoVM model);
    }
}
