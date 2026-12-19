using BLL.Infrastructure.Audit;
using BLL.Infrastructure.Employees;
using BLL.Infrastructure.Files;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Employees;
using DAL.Entities.Employees;
using DAL.Entities.Files;
using Helper;
using Helper.Auth;
using Helper.Exceptions;
using Helper.Lookups;
using Helper.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// Letters (screen ش08). The server fills the template of the type and language with the employee's data
    /// and wraps it in the header, footer, and logo of the employee's company; the browser turns that HTML into
    /// a PDF, and the issue saves the PDF as an employee document. A letter carrying the pay (a salary
    /// certificate, or any template using {{salary}}) needs HrPackage.View. Letters are issued for employees
    /// in scope, in service or not (an experience certificate follows the service), never for oneself.
    /// </summary>
    public class BLL_LettersService : ILettersService
    {
        private const string DateFormat = "dd/MM/yyyy";
        private const string ReferenceFormat = "{0}/{1}/{2:D4}";

        private readonly IUnitOfWork _uow;
        private readonly IEmployeeScope _scope;
        private readonly IFileStore _files;
        private readonly ISensitiveViewLogger _viewLogger;
        private readonly ICurrentUser _currentUser;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_LettersService(
            IUnitOfWork uow,
            IEmployeeScope scope,
            IFileStore files,
            ISensitiveViewLogger viewLogger,
            ICurrentUser currentUser,
            IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _scope = scope;
            _files = files;
            _viewLogger = viewLogger;
            _currentUser = currentUser;
            _localizer = localizer;
        }

        private sealed record LetterFacts(int CompanyId, string CompanyCode, LetterCompany Company, Dictionary<string, string?> Values);

        private sealed record JobFacts(
            int CompanyId, string CompanyCode, string? CompanyName, string? Header, string? Footer, StoredFile? Logo,
            string? EmployeeName, string Code, string? Position, string? Department, DateOnly HireDate, ServiceStatus ServiceStatus);

        private sealed record ComposedLetter(LetterType Type, LetterFacts Facts, int Year, int Number, string Reference, string Html, List<string> Missing, bool HasSalary);

        /// <summary>For the issuers and for who edits the templates (HrLetter.Issue or HrSettings.Manage).</summary>
        public async Task<LetterTemplatesVM> GetTemplatesAsync()
        {
            if (!_currentUser.IsSystemAdmin && !_currentUser.HasAnyPermission(Permission.HrLetter.Issue, Permission.HrSettings.Manage))
                throw new ForbiddenException();
            var templates = await _uow.DbContext.LetterTemplates.OrderBy(t => t.Type).ThenBy(t => t.Language).ToListAsync();
            return new LetterTemplatesVM
            {
                Templates = [.. templates.Select(ToView)],
                Placeholders = [.. LetterPlaceholders.All.Select(Placeholder)],
            };
        }

        public async Task<LetterTemplateVM> SaveTemplateAsync(SaveLetterTemplateVM model)
        {
            var type = Enum.Parse<LetterType>(model.Type!);
            var template = await _uow.DbContext.LetterTemplates.AsTracking().FirstOrDefaultAsync(t => t.Type == type && t.Language == model.Language);
            if (template == null)
            {
                template = new LetterTemplate { Type = type, Language = model.Language! };
                _uow.DbContext.LetterTemplates.Add(template);
            }
            template.Body = model.Body!.Trim();
            await _uow.SaveChangesAsync();
            return ToView(template);
        }

        public async Task<LetterPreviewVM> PreviewAsync(LetterRequestVM model)
        {
            var letter = await ComposeAsync(model);
            return new LetterPreviewVM
            {
                Html = letter.Html,
                Direction = LetterHtml.Direction(model.Language!),
                Reference = letter.Reference,
                Missing = [.. letter.Missing.Select(Placeholder)],
            };
        }

        /// <summary>
        /// The letter is composed again from the data of now: missing data and a reference taken since the
        /// preview are refused. A retry of the same issuer with the same key returns the letter already issued.
        /// </summary>
        public async Task<IssuedLetterVM> IssueAsync(IssueLetterVM model)
        {
            var issuerId = _currentUser.UserId;
            if (await IssuedViewAsync(l => l.IssueKey == model.IssueKey && l.CreatedBy == issuerId) is IssuedLetterVM issued)
                return issued;

            var letter = await ComposeAsync(model);
            if (letter.Missing.Count > 0)
                throw new ConflictException("LetterMissingData", new { missing = letter.Missing.Select(Placeholder) });
            if (letter.Reference != model.Reference)
                throw new ConflictException("LetterReferenceChanged", new { reference = letter.Reference });

            var saved = await SaveAsync(model, letter);
            return (await IssuedViewAsync(l => l.Id == saved.Id))!;
        }

        private async Task<ComposedLetter> ComposeAsync(LetterRequestVM model)
        {
            await _scope.RefuseChangeAsync(model.EmployeeId);
            var type = Enum.Parse<LetterType>(model.Type!);
            var template = await _uow.DbContext.LetterTemplates.FirstAsync(t => t.Type == type && t.Language == model.Language);
            var hasSalary = type == LetterType.SalaryCertificate || LetterPlaceholders.In(template.Body).Contains(LetterPlaceholders.Salary);
            if (hasSalary && !_currentUser.IsSystemAdmin && !_currentUser.HasAnyPermission(Permission.HrPackage.View))
                throw new ForbiddenException();

            var facts = await FactsAsync(model, hasSalary);
            var today = HrSettings.Today;
            var number = await NextNumberAsync(facts.CompanyId, today.Year);
            var reference = string.Format(ReferenceFormat, facts.CompanyCode, today.Year, number);
            facts.Values[LetterPlaceholders.Reference] = reference;
            facts.Values[LetterPlaceholders.IssueDate] = today.ToString(DateFormat);

            var (body, missing) = LetterHtml.Fill(template.Body, facts.Values, key => _localizer[LetterPlaceholders.Label(key)]);
            var html = LetterHtml.Wrap(model.Language!, facts.Company, body);
            return new ComposedLetter(type, facts, today.Year, number, reference, html, missing, hasSalary);
        }

        /// <summary>The employee's data on the day, in the letter's language; the pay only when the letter shows it (the view is logged).</summary>
        private async Task<LetterFacts> FactsAsync(LetterRequestVM model, bool hasSalary)
        {
            var job = await JobFactsAsync(model.EmployeeId, model.Language == LetterLanguages.Arabic);
            var values = new Dictionary<string, string?>
            {
                [LetterPlaceholders.EmployeeName] = job.EmployeeName,
                [LetterPlaceholders.EmployeeCode] = job.Code,
                [LetterPlaceholders.Position] = job.Position,
                [LetterPlaceholders.Department] = job.Department,
                [LetterPlaceholders.CompanyName] = job.CompanyName,
                [LetterPlaceholders.HireDate] = job.HireDate.ToString(DateFormat),
                [LetterPlaceholders.EndDate] = (await ServiceEndAsync(model.EmployeeId, job.ServiceStatus))?.ToString(DateFormat),
                [LetterPlaceholders.Salary] = hasSalary ? await PayTermsAsync(model.EmployeeId) : null,
                [LetterPlaceholders.Recipient] = model.Recipient?.Trim(),
                [LetterPlaceholders.Details] = model.Details?.Trim(),
            };
            var company = new LetterCompany(job.CompanyName, job.Header, job.Footer, await LogoDataUriAsync(job.Logo));
            return new LetterFacts(job.CompanyId, job.CompanyCode, company, values);
        }

        /// <summary>The company, position, and department of the current job record, and the employee's names, in one language.</summary>
        private Task<JobFacts> JobFactsAsync(int employeeId, bool arabic)
        {
            var context = _uow.DbContext;
            return context.EmployeeJobRecords.Where(j => j.EmployeeId == employeeId).Current(context, HrSettings.Today)
                .Select(j => new JobFacts(
                    j.CompanyId,
                    j.Company.Code,
                    arabic ? j.Company.NameAr : j.Company.NameEn,
                    arabic ? j.Company.PrintHeaderAr : j.Company.PrintHeaderEn,
                    arabic ? j.Company.PrintFooterAr : j.Company.PrintFooterEn,
                    j.Company.LogoFile,
                    arabic ? j.Employee.NameAr : j.Employee.NameEn,
                    j.Employee.Code,
                    arabic ? j.Position.NameAr : j.Position.NameEn,
                    arabic ? j.Department.NameAr : j.Department.NameEn,
                    j.Employee.HireDate,
                    j.Employee.ServiceStatus))
                .SingleAsync();
        }

        /// <summary>The day the service ended (the latest resignation or termination); none while the employee is in service.</summary>
        private async Task<DateOnly?> ServiceEndAsync(int employeeId, ServiceStatus status)
        {
            if (ServiceStatuses.InService.Contains(status) || status == ServiceStatus.Candidate)
                return null;
            return await _uow.DbContext.EmployeeStatusHistories
                .Where(h => h.EmployeeId == employeeId && (h.Status == ServiceStatus.Resigned || h.Status == ServiceStatus.Terminated))
                .OrderByDescending(h => h.EffectiveFrom).Select(h => (DateOnly?)h.EffectiveFrom).FirstOrDefaultAsync();
        }

        /// <summary>The pay terms of the latest standing contract, until the salary packages (P10-A2).</summary>
        private async Task<string?> PayTermsAsync(int employeeId)
        {
            var context = _uow.DbContext;
            var payTerms = await context.EmployeeContracts.Where(c => c.EmployeeId == employeeId).Standing(context)
                .OrderByDescending(c => c.StartDate).Select(c => c.PayTerms).FirstOrDefaultAsync();
            if (payTerms != null)
                await _viewLogger.LogAsync(employeeId, "Salary");
            return payTerms;
        }

        /// <summary>The logo inside the HTML, so the browser draws it into the PDF without fetching it from another origin.</summary>
        private async Task<string?> LogoDataUriAsync(StoredFile? logo)
        {
            if (logo == null || _files.PhysicalPath(logo) is not string path || !File.Exists(path))
                return null;
            return $"data:{logo.ContentType};base64,{Convert.ToBase64String(await File.ReadAllBytesAsync(path))}";
        }

        private async Task<int> NextNumberAsync(int companyId, int year) =>
            (await _uow.DbContext.IssuedLetters.Where(l => l.CompanyId == companyId && l.Year == year).MaxAsync(l => (int?)l.Number) ?? 0) + 1;

        /// <summary>The PDF as an employee document of type Letter, and the letter pointing to it, in one transaction.</summary>
        private async Task<IssuedLetter> SaveAsync(IssueLetterVM model, ComposedLetter letter)
        {
            var context = _uow.DbContext;
            var documentTypeId = await context.Lookups.Where(l => l.SystemKey == LookupKeys.DocumentType.Letter).Select(l => l.Id).SingleAsync();
            var document = new EmployeeDocument { EmployeeId = model.EmployeeId, DocumentTypeId = documentTypeId, IssueDate = HrSettings.Today, Notes = letter.Reference };
            var issued = NewLetter(model, letter, document);
            await _uow.InTransactionAsync(async () =>
            {
                document.File = await _files.AddAsync(new FileUpload(model.File!, UploadKind.Pdf, FileArea.EmployeeLetters, model.EmployeeId));
                context.IssuedLetters.Add(issued);
                await SaveRefusingTakenReferenceAsync(issued);
            });
            return issued;
        }

        private static IssuedLetter NewLetter(IssueLetterVM model, ComposedLetter letter, EmployeeDocument document) => new()
        {
            EmployeeId = model.EmployeeId,
            CompanyId = letter.Facts.CompanyId,
            Type = letter.Type,
            Language = model.Language!,
            Recipient = model.Recipient?.Trim(),
            HasSalary = letter.HasSalary,
            Year = letter.Year,
            Number = letter.Number,
            Reference = letter.Reference,
            IssueDate = HrSettings.Today,
            Html = letter.Html,
            Document = document,
            IssueKey = model.IssueKey,
        };

        /// <summary>Two issues at once may count the same number: the second is refused like a reference taken since its preview.</summary>
        private async Task SaveRefusingTakenReferenceAsync(IssuedLetter issued)
        {
            try
            {
                await _uow.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                if (await _uow.DbContext.IssuedLetters.AnyAsync(l => l.CompanyId == issued.CompanyId && l.Year == issued.Year && l.Number == issued.Number))
                    throw new ConflictException("LetterReferenceChanged");
                throw;
            }
        }

        private async Task<IssuedLetterVM?> IssuedViewAsync(System.Linq.Expressions.Expression<Func<IssuedLetter, bool>> which)
        {
            var found = await _uow.DbContext.IssuedLetters.Where(which).Select(l => new
            {
                View = new IssuedLetterVM
                {
                    Id = l.Id,
                    Reference = l.Reference,
                    Employee = new NamedRefVM { Id = l.EmployeeId, Code = l.Employee.Code, NameAr = l.Employee.NameAr, NameEn = l.Employee.NameEn },
                    Language = l.Language,
                    IssueDate = l.IssueDate,
                    DocumentId = l.DocumentId,
                    FileName = l.Document.File != null ? l.Document.File.StoredName : null,
                    FileOriginalName = l.Document.File != null ? l.Document.File.OriginalName : null,
                    CreatedAt = l.CreatedAt,
                },
                l.Type,
            }).FirstOrDefaultAsync();
            if (found == null)
                return null;
            found.View.Type = found.Type.ToString();
            return found.View;
        }

        private static LetterTemplateVM ToView(LetterTemplate template) => new()
        {
            Id = template.Id,
            Type = template.Type.ToString(),
            Language = template.Language,
            Body = template.Body,
            UpdatedAt = template.UpdatedAt,
        };

        private LetterPlaceholderVM Placeholder(string key) => new() { Key = key, Label = _localizer[LetterPlaceholders.Label(key)] };
    }
}
