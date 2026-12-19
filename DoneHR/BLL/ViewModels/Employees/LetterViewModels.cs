using Microsoft.AspNetCore.Http;

namespace BLL.ViewModels.Employees
{
    /// <summary>The templates, and the placeholders a template may use with their labels in the request's language.</summary>
    public class LetterTemplatesVM
    {
        public List<LetterTemplateVM> Templates { get; set; } = [];
        public List<LetterPlaceholderVM> Placeholders { get; set; } = [];
    }

    /// <summary>Type is Offer, SalaryCertificate, ExperienceCertificate, Warning, or Contract; Language is ar or en.</summary>
    public class LetterTemplateVM
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Language { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public DateTime? UpdatedAt { get; set; }
    }

    public class LetterPlaceholderVM
    {
        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
    }

    /// <summary>The template of the type and language is replaced by Body.</summary>
    public class SaveLetterTemplateVM
    {
        public string? Type { get; set; }
        public string? Language { get; set; }
        public string? Body { get; set; }
    }

    /// <summary>A letter of the type, in the language, for the employee; Recipient and Details fill their placeholders.</summary>
    public class LetterRequestVM
    {
        public int EmployeeId { get; set; }
        public string? Type { get; set; }
        public string? Language { get; set; }
        public string? Recipient { get; set; }
        public string? Details { get; set; }
    }

    /// <summary>
    /// The letter of the preview, with the PDF the browser made from it. IssueKey is made by the screen once per
    /// letter: a retry with it returns the letter already issued. Reference is the one the preview showed.
    /// </summary>
    public class IssueLetterVM : LetterRequestVM
    {
        public Guid IssueKey { get; set; }
        public string? Reference { get; set; }
        public IFormFile? File { get; set; }
    }

    /// <summary>The filled HTML to show and print, its direction, the reference the issue will take, and the missing data.</summary>
    public class LetterPreviewVM
    {
        public string Html { get; set; } = string.Empty;
        public string Direction { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public List<LetterPlaceholderVM> Missing { get; set; } = [];
    }

    /// <summary>An issued letter; DocumentId is the employee document holding its PDF.</summary>
    public class IssuedLetterVM
    {
        public int Id { get; set; }
        public string Reference { get; set; } = string.Empty;
        public NamedRefVM Employee { get; set; } = new();
        public string Type { get; set; } = string.Empty;
        public string Language { get; set; } = string.Empty;
        public DateOnly IssueDate { get; set; }
        public int DocumentId { get; set; }
        public string? FileName { get; set; }
        public string? FileOriginalName { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
