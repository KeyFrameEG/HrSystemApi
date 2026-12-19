using System.Security.Cryptography;
using BLL.Infrastructure.Employees;
using BLL.Infrastructure.Files;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Employees;
using DAL.Entities.Employees;
using DAL.Entities.Identity;
using DAL.Seeder;
using Helper;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace BLL.Business
{
    /// <summary>
    /// Importing employees from Excel (screen ش02, HrEmployee.Import): upload, map the columns, validate the
    /// rows, commit, and read the error report. A batch is seen only by the user who uploaded it. The commit
    /// creates each Valid or Warning row through the create-employee service, in file order and in its own
    /// transaction, so one refused row never undoes or hides another; a row's RequestId makes a commit run
    /// again return the employees already made, and the codes and emails they took refuse a second import
    /// of the same file.
    /// </summary>
    public class BLL_EmployeeImportService : IEmployeeImportService
    {
        private const int PreviewSize = 10;
        private const string FileField = "file";
        private const int PasswordPartLength = 8;

        private static readonly ImportRowStatus[] Importable = [ImportRowStatus.Valid, ImportRowStatus.Warning];
        private static readonly ImportRowStatus[] Reported = [ImportRowStatus.Warning, ImportRowStatus.NeedsReview, ImportRowStatus.Error, ImportRowStatus.Failed];

        private readonly IUnitOfWork _uow;
        private readonly IHiringService _hiring;
        private readonly IImportRowReader _reader;
        private readonly IImportRowChecks _checks;
        private readonly IHrSettings _settings;
        private readonly FileStorageOptions _storage;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ICurrentUser _currentUser;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_EmployeeImportService(
            IUnitOfWork uow,
            IHiringService hiring,
            IImportRowReader reader,
            IImportRowChecks checks,
            IHrSettings settings,
            IOptions<FileStorageOptions> storage,
            UserManager<ApplicationUser> userManager,
            ICurrentUser currentUser,
            IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _hiring = hiring;
            _reader = reader;
            _checks = checks;
            _settings = settings;
            _storage = storage.Value;
            _userManager = userManager;
            _currentUser = currentUser;
            _localizer = localizer;
        }

        public async Task<ImportUploadedVM> UploadAsync(UploadImportVM model)
        {
            var file = model.File!;
            if (await UploadRules.ValidateAsync(file, UploadKind.Spreadsheet, _storage.MaxBytes(UploadKind.Spreadsheet)) is string refusal)
                throw Invalid(FileField, _localizer[refusal, _storage.MaxMb(UploadKind.Spreadsheet)]);

            var sheet = await ReadSheetAsync(file);
            var maxRows = int.Parse(await _settings.GetAsync(SettingKeys.ImportMaxRows));
            if (sheet.Headers.All(string.IsNullOrEmpty))
                throw Invalid(FileField, _localizer["ImportNoHeaders"]);
            if (sheet.Rows.Count == 0)
                throw Invalid(FileField, _localizer["ImportNoRows"]);
            if (sheet.Rows.Count > maxRows)
                throw Invalid(FileField, _localizer["ImportTooManyRows", maxRows]);

            var batch = await SaveBatchAsync(UploadRules.OriginalName(file), sheet);
            return new ImportUploadedVM
            {
                BatchId = batch.Id,
                FileName = batch.FileName,
                RowCount = batch.RowCount,
                Columns = Columns(sheet.Headers),
                Fields = Fields(),
                SuggestedMapping = ImportFields.SuggestMapping(sheet.Headers, Label),
                Preview = [.. sheet.Rows.Take(PreviewSize).Select(row => new ImportPreviewRowVM { RowNumber = row.RowNumber, Cells = row.Cells })],
            };
        }

        /// <summary>Maps again from any step before the commit: the rows wait for a new validation.</summary>
        public async Task<ImportMappedVM> MapColumnsAsync(MapImportColumnsVM model)
        {
            var batch = await OwnBatchAsync(model.BatchId);
            RefuseCommitted(batch);
            RefuseWrongMapping(model.Mapping, ImportJson.Read<List<string>>(batch.Columns).Count);

            batch.Mapping = ImportJson.Write(model.Mapping);
            batch.Status = ImportBatchStatus.Mapped;
            await _uow.InTransactionAsync(async () =>
            {
                await _uow.SaveChangesAsync();
                await _uow.DbContext.ImportRows.Where(r => r.BatchId == batch.Id)
                    .ExecuteUpdateAsync(set => set
                        .SetProperty(r => r.Status, ImportRowStatus.Pending)
                        .SetProperty(r => r.Issues, (string?)null)
                        .SetProperty(r => r.UserName, (string?)null));
            });

            return new ImportMappedVM { BatchId = batch.Id, Preview = await MappedPreviewAsync(batch.Id, model.Mapping) };
        }

        public async Task<ImportReportVM> ValidateAsync(ImportBatchIdVM model)
        {
            var batch = await OwnBatchAsync(model.BatchId);
            RefuseCommitted(batch);
            if (batch.Status == ImportBatchStatus.Uploaded)
                throw new ConflictException("ImportNotMapped");

            var mapping = ImportJson.Read<Dictionary<string, int>>(batch.Mapping!);
            var rows = await _uow.DbContext.ImportRows.AsTracking().Where(r => r.BatchId == batch.Id).OrderBy(r => r.RowNumber).ToListAsync();
            var values = rows.Select(r => new ImportValues(ImportJson.Read<List<string>>(r.Cells), mapping)).ToList();
            var catalog = await ImportCatalog.LoadAsync(_uow.DbContext);
            var state = new ImportCheckState(
                (await _settings.GetListAsync(SettingKeys.HiringRequiredFields)).ToHashSet(),
                values.Select(v => v[ImportFields.UserName]).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase));

            for (var index = 0; index < rows.Count; index++)
            {
                var result = _reader.Read(values[index], catalog);
                await _checks.CheckAsync(result, values[index], rows[index].RowNumber, state);
                rows[index].Status = result.Status;
                rows[index].Issues = IssuesJson(result.Issues);
                rows[index].UserName = result.Model.UserName;
            }
            batch.Status = ImportBatchStatus.Validated;
            await _uow.SaveChangesAsync();
            return await ReportAsync(batch);
        }

        public async Task<ImportReportVM> CommitAsync(ImportBatchIdVM model)
        {
            var batch = await OwnBatchAsync(model.BatchId);
            RefuseCommitted(batch);
            if (batch.Status != ImportBatchStatus.Validated)
                throw new ConflictException("ImportNotValidated");

            var mapping = ImportJson.Read<Dictionary<string, int>>(batch.Mapping!);
            var catalog = await ImportCatalog.LoadAsync(_uow.DbContext);
            var rows = await _uow.DbContext.ImportRows.Where(r => r.BatchId == batch.Id && Importable.Contains(r.Status))
                .OrderBy(r => r.RowNumber).ToListAsync();
            foreach (var row in rows)
                await CommitRowAsync(row, new ImportValues(ImportJson.Read<List<string>>(row.Cells), mapping), catalog);

            var committed = await OwnBatchAsync(batch.Id);
            var batchRows = _uow.DbContext.ImportRows.Where(r => r.BatchId == batch.Id);
            committed.ImportedCount = await batchRows.CountAsync(r => r.Status == ImportRowStatus.Imported);
            committed.FailedCount = await batchRows.CountAsync(r => r.Status == ImportRowStatus.Failed);
            committed.Status = ImportBatchStatus.Committed;
            await _uow.SaveChangesAsync();
            return await ReportAsync(committed);
        }

        public async Task<ImportReportVM> GetErrorsAsync(ImportBatchIdVM model) =>
            await ReportAsync(await OwnBatchAsync(model.BatchId));

        /// <summary>
        /// Reads the row again on today's data (a record may have been closed since the validation) and creates
        /// the employee with its line manager by code, the account of its email when one exists, and its code.
        /// A refusal rolls the row back and marks it Failed with the reason.
        /// </summary>
        private async Task CommitRowAsync(ImportRow row, ImportValues values, ImportCatalog catalog)
        {
            var result = _reader.Read(values, catalog);
            if (result.Errors.Count > 0 || result.Reviews.Count > 0)
            {
                await MarkAsync(row.Id, ImportRowStatus.Failed, [.. result.Errors, .. result.Reviews], null);
                return;
            }

            try
            {
                await _uow.InTransactionAsync(() => CreateEmployeeAsync(row, result));
            }
            catch (InputValidationException refused)
            {
                _uow.DbContext.ChangeTracker.Clear();
                await MarkAsync(row.Id, ImportRowStatus.Failed,
                    [.. refused.Errors.Select(e => ImportRowResult.Issue(ImportFields.FromFormField(e.Key), string.Join(" ", e.Value)))], null);
            }
            catch (ConflictException refused)
            {
                _uow.DbContext.ChangeTracker.Clear();
                await MarkAsync(row.Id, ImportRowStatus.Failed, [ImportRowResult.Issue(string.Empty, _localizer[refused.MessageKey!])], null);
            }
        }

        /// <summary>The row's warnings stay on it, with the position's headcount when the new holder goes over it.</summary>
        private async Task CreateEmployeeAsync(ImportRow row, ImportRowResult result)
        {
            var model = result.Model;
            model.RequestId = row.RequestId;
            model.UserName = row.UserName;
            model.Password = NewPassword();
            model.ManagerEmployeeId = await ManagerIdAsync(result.ManagerCode);
            model.UserId = await AccountIdAsync(model.Email!);
            var (created, overHeadcount) = await _hiring.CreateEmployeeAsync(model);
            if (result.Code != null)
                await SetCodeAsync(created.EmployeeId, result.Code);

            var issues = row.Issues == null ? [] : ImportJson.Read<List<ImportIssueVM>>(row.Issues);
            if (overHeadcount)
                issues.Add(ImportRowResult.Issue(ImportFields.Position, _localizer["PositionOverHeadcount"]));
            await MarkAsync(row.Id, ImportRowStatus.Imported, issues, created.EmployeeId);
        }

        /// <summary>The manager is made before this row when it is on an earlier one, so it is found by code here.</summary>
        private async Task<int?> ManagerIdAsync(string? managerCode)
        {
            if (managerCode == null)
                return null;
            return await _uow.DbContext.Employees.Where(e => e.Code == managerCode).Select(e => (int?)e.Id).FirstOrDefaultAsync()
                ?? throw Invalid("managerEmployeeId", _localizer["ImportManagerNotFound"]);
        }

        /// <summary>The account of the email: the create service links it, or refuses one with a file or an inactive one.</summary>
        private Task<string?> AccountIdAsync(string email)
        {
            var normalized = _userManager.NormalizeEmail(email);
            return _uow.DbContext.Users.Where(u => u.NormalizedEmail == normalized).Select(u => u.Id).FirstOrDefaultAsync();
        }

        private async Task SetCodeAsync(int employeeId, string code)
        {
            var employees = _uow.DbContext.Employees;
            if (await employees.IgnoreQueryFilters().AnyAsync(e => e.Code == code && e.Id != employeeId))
                throw new ConflictException("ImportCodeTaken");
            var employee = await employees.AsTracking().SingleAsync(e => e.Id == employeeId);
            employee.Code = code;
            await _uow.SaveChangesAsync();
        }

        private Task MarkAsync(int rowId, ImportRowStatus status, List<ImportIssueVM> issues, int? employeeId)
        {
            var issuesJson = IssuesJson(issues);
            return _uow.DbContext.ImportRows.Where(r => r.Id == rowId)
                .ExecuteUpdateAsync(set => set
                    .SetProperty(r => r.Status, status)
                    .SetProperty(r => r.Issues, issuesJson)
                    .SetProperty(r => r.EmployeeId, employeeId));
        }

        /// <summary>
        /// A random password the employee never sees: 8 upper-case letters, 8 lower-case, 8 digits, and 8
        /// symbols, shuffled, so any configured password rule is met. The employee sets their own through
        /// "forgot password".
        /// </summary>
        private static string NewPassword()
        {
            char[] password =
            [
                .. RandomNumberGenerator.GetString("ABCDEFGHJKLMNPQRSTUVWXYZ", PasswordPartLength),
                .. RandomNumberGenerator.GetString("abcdefghijkmnopqrstuvwxyz", PasswordPartLength),
                .. RandomNumberGenerator.GetString("23456789", PasswordPartLength),
                .. RandomNumberGenerator.GetString("!@#$%^&*-_", PasswordPartLength),
            ];
            RandomNumberGenerator.Shuffle(password.AsSpan());
            return new string(password);
        }

        private async Task<SheetContent> ReadSheetAsync(IFormFile file)
        {
            await using var stream = new MemoryStream();
            await file.CopyToAsync(stream);
            stream.Position = 0;
            try
            {
                return ImportSheet.Read(stream);
            }
            catch (Exception unreadable) when (unreadable is InvalidDataException or FileFormatException)
            {
                throw Invalid(FileField, _localizer["ImportFileUnreadable"]);
            }
        }

        private async Task<ImportBatch> SaveBatchAsync(string fileName, SheetContent sheet)
        {
            var batch = new ImportBatch
            {
                FileName = fileName,
                Status = ImportBatchStatus.Uploaded,
                Columns = ImportJson.Write(sheet.Headers),
                RowCount = sheet.Rows.Count,
            };
            await _uow.InTransactionAsync(async () =>
            {
                _uow.DbContext.ImportBatches.Add(batch);
                await _uow.SaveChangesAsync();
                _uow.DbContext.ImportRows.AddRange(sheet.Rows.Select(row => new ImportRow
                {
                    BatchId = batch.Id,
                    RowNumber = row.RowNumber,
                    Cells = ImportJson.Write(row.Cells),
                    Status = ImportRowStatus.Pending,
                    RequestId = Guid.NewGuid(),
                }));
                await _uow.SaveChangesAsync();
            });
            return batch;
        }

        /// <summary>Known fields, columns of the file, one field per column, and every required field mapped.</summary>
        private void RefuseWrongMapping(Dictionary<string, int> mapping, int columnCount)
        {
            var errors = new Dictionary<string, string[]>();
            foreach (var (field, column) in mapping)
            {
                if (!ImportFields.All.Contains(field) || column < 0 || column >= columnCount)
                    errors["mapping." + field] = [_localizer["InvalidFieldValue"]];
                else if (mapping.Count(pair => pair.Value == column) > 1)
                    errors["mapping." + field] = [_localizer["ImportColumnUsedTwice"]];
            }
            foreach (var field in ImportFields.Required.Where(field => !mapping.ContainsKey(field)))
                errors["mapping." + field] = [_localizer["FieldRequired"]];
            if (errors.Count > 0)
                throw new InputValidationException(errors);
        }

        private static void RefuseCommitted(ImportBatch batch)
        {
            if (batch.Status == ImportBatchStatus.Committed)
                throw new ConflictException("ImportAlreadyCommitted");
        }

        /// <summary>Tracked, for the step to change it; another user's batch is not found.</summary>
        private async Task<ImportBatch> OwnBatchAsync(int batchId) =>
            await _uow.DbContext.ImportBatches.AsTracking().FirstOrDefaultAsync(b => b.Id == batchId && b.CreatedBy == _currentUser.UserId)
            ?? throw new NotFoundException();

        private async Task<ImportReportVM> ReportAsync(ImportBatch batch)
        {
            var rows = _uow.DbContext.ImportRows.Where(r => r.BatchId == batch.Id);
            var counts = await rows.GroupBy(r => r.Status).Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.Status, g => g.Count);
            var reported = await rows.Where(r => Reported.Contains(r.Status)).OrderBy(r => r.RowNumber)
                .Select(r => new { r.RowNumber, r.Status, r.Cells, r.Issues, r.EmployeeId }).ToListAsync();

            return new ImportReportVM
            {
                BatchId = batch.Id,
                FileName = batch.FileName,
                Status = batch.Status.ToString(),
                Counts = new ImportCountsVM
                {
                    Total = batch.RowCount,
                    Valid = counts.GetValueOrDefault(ImportRowStatus.Valid),
                    Warning = counts.GetValueOrDefault(ImportRowStatus.Warning),
                    NeedsReview = counts.GetValueOrDefault(ImportRowStatus.NeedsReview),
                    Error = counts.GetValueOrDefault(ImportRowStatus.Error),
                    Imported = counts.GetValueOrDefault(ImportRowStatus.Imported),
                    Failed = counts.GetValueOrDefault(ImportRowStatus.Failed),
                },
                Columns = Columns(ImportJson.Read<List<string>>(batch.Columns)),
                Rows = [.. reported.Select(r => new ImportReportRowVM
                {
                    RowNumber = r.RowNumber,
                    Status = r.Status.ToString(),
                    Cells = ImportJson.Read<List<string>>(r.Cells),
                    Issues = r.Issues == null ? [] : ImportJson.Read<List<ImportIssueVM>>(r.Issues),
                    EmployeeId = r.EmployeeId,
                })],
            };
        }

        private List<ImportFieldVM> Fields() =>
            [.. ImportFields.All.Select(key => new ImportFieldVM { Key = key, Label = Label(key), Required = ImportFields.Required.Contains(key) })];

        private string Label(string field) => _localizer[ImportFields.LabelKey(field)];

        private async Task<List<ImportMappedRowVM>> MappedPreviewAsync(int batchId, Dictionary<string, int> mapping)
        {
            var rows = await _uow.DbContext.ImportRows.Where(r => r.BatchId == batchId)
                .OrderBy(r => r.RowNumber).Take(PreviewSize).Select(r => new { r.RowNumber, r.Cells }).ToListAsync();
            return [.. rows.Select(r => new ImportMappedRowVM
            {
                RowNumber = r.RowNumber,
                Values = new ImportValues(ImportJson.Read<List<string>>(r.Cells), mapping).ToDictionary(),
            })];
        }

        private static List<ImportColumnVM> Columns(List<string> headers) =>
            [.. headers.Select((header, index) => new ImportColumnVM { Index = index, Header = header })];

        private static string? IssuesJson(List<ImportIssueVM> issues) => issues.Count == 0 ? null : ImportJson.Write(issues);

        private static InputValidationException Invalid(string field, string message) =>
            new(new Dictionary<string, string[]> { [field] = [message] });
    }
}
