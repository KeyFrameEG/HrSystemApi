using BLL.ViewModels.Employees;
using Helper;

namespace BLL.Services
{
    public interface IEmployeeImportService : IScopedService
    {
        Task<ImportUploadedVM> UploadAsync(UploadImportVM model);
        Task<ImportMappedVM> MapColumnsAsync(MapImportColumnsVM model);
        Task<ImportReportVM> ValidateAsync(ImportBatchIdVM model);
        Task<ImportReportVM> CommitAsync(ImportBatchIdVM model);
        Task<ImportReportVM> GetErrorsAsync(ImportBatchIdVM model);
    }
}
