using BLL.ViewModels.Employees;
using Helper;

namespace BLL.Services
{
    public interface IEmployeeSectionsService : IScopedService
    {
        Task EditSectionAsync(EditSectionVM model);
    }
}
