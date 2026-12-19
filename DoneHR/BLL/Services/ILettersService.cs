using BLL.ViewModels.Employees;
using Helper;

namespace BLL.Services
{
    public interface ILettersService : IScopedService
    {
        Task<LetterTemplatesVM> GetTemplatesAsync();
        Task<LetterTemplateVM> SaveTemplateAsync(SaveLetterTemplateVM model);
        Task<LetterPreviewVM> PreviewAsync(LetterRequestVM model);
        Task<IssuedLetterVM> IssueAsync(IssueLetterVM model);
    }
}
