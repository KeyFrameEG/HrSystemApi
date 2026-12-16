using BLL.ViewModels.Employees;
using Helper;

namespace BLL.Services
{
    public interface IDocumentsService : IScopedService
    {
        Task<(DocumentsPageVM Page, int TotalCount)> GetDocumentsAsync(GetDocumentsVM model);
        Task<List<DocumentVM>> GetExpiringAsync(GetExpiringVM model);
        Task<DocumentVM> AddDocumentAsync(AddDocumentVM model);
        Task<DocumentVM> ReplaceDocumentAsync(ReplaceDocumentVM model);
    }
}
