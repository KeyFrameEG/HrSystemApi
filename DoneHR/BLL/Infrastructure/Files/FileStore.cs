using DAL.Entities.Files;
using BLL.MangmentOpreation;
using Helper;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace BLL.Infrastructure.Files
{
    /// <param name="File">The form file; its field name is the key of the error when it is refused.</param>
    /// <param name="OwnerId">The id of the record the file belongs to in its area.</param>
    public sealed record FileUpload(IFormFile File, UploadKind Kind, FileArea Area, int OwnerId);

    /// <summary>The private files on disk and their StoredFile rows.</summary>
    public interface IFileStore : IScopedService
    {
        /// <summary>
        /// Checks the file (UploadRules), writes it under a new name, and adds its row to the context
        /// without saving: the caller saves it together with the record that points to it. A refused
        /// file answers 400 with the reason under the file's field name.
        /// </summary>
        Task<StoredFile> AddAsync(FileUpload upload);

        /// <summary>The rows of the given stored names that exist and are not deleted, by stored name.</summary>
        Task<Dictionary<string, StoredFile>> FindAsync(IReadOnlyCollection<string> storedNames);

        /// <summary>The file's full path, or null when its row points outside the storage root.</summary>
        string? PhysicalPath(StoredFile file);
    }

    public class FileStore : IFileStore
    {
        private readonly IUnitOfWork _uow;
        private readonly FileStorageOptions _options;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public FileStore(IUnitOfWork uow, IOptions<FileStorageOptions> options, IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _options = options.Value;
            _localizer = localizer;
        }

        public async Task<StoredFile> AddAsync(FileUpload upload)
        {
            await EnsureAcceptedAsync(upload);

            var originalName = UploadRules.OriginalName(upload.File);
            var storedFile = new StoredFile
            {
                Area = upload.Area.Key,
                OwnerId = upload.OwnerId,
                StoredName = UploadRules.NewStoredName(originalName),
                Folder = upload.Area.Folder(upload.OwnerId),
                OriginalName = originalName,
                ContentType = UploadRules.ContentType(originalName),
                SizeBytes = upload.File.Length,
            };

            var path = PhysicalPath(storedFile)
                ?? throw new InvalidOperationException($"The folder of area '{upload.Area.Key}' is outside the storage root.");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await using (var target = new FileStream(path, FileMode.CreateNew))
                await upload.File.CopyToAsync(target);

            _uow.DbContext.StoredFiles.Add(storedFile);
            return storedFile;
        }

        public async Task<Dictionary<string, StoredFile>> FindAsync(IReadOnlyCollection<string> storedNames) =>
            await _uow.DbContext.StoredFiles
                .Where(f => storedNames.Contains(f.StoredName))
                .ToDictionaryAsync(f => f.StoredName, StringComparer.OrdinalIgnoreCase);

        public string? PhysicalPath(StoredFile file) => UploadPaths.Resolve(_options.RootPath, file.Folder, file.StoredName);

        private async Task EnsureAcceptedAsync(FileUpload upload)
        {
            var refusal = await UploadRules.ValidateAsync(upload.File, upload.Kind, _options.MaxBytes(upload.Kind));
            if (refusal == null)
                return;

            var message = _localizer[refusal, _options.MaxMb(upload.Kind)].Value;
            throw new InputValidationException(new Dictionary<string, string[]> { [FieldNames.ToJson(upload.File.Name)] = [message] });
        }
    }
}
