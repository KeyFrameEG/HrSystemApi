using System.Linq.Expressions;
using BLL.Infrastructure.Employees;
using BLL.Infrastructure.Files;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Employees;
using DAL.Config.Employees;
using DAL.Entities.Employees;
using DAL.Entities.Files;
using Helper;
using Helper.Exceptions;
using Helper.Lookups;
using Helper.Resources;
using Helper.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// Company assets and their hand-over (screen ش10), for HrAsset.Manage. An asset is with one employee at
    /// most: handing it again waits for its return. Assets are handed to employees in scope and in service,
    /// never to oneself, and a return is recorded for any employee in scope (a leaving one too), never by the
    /// holder. An asset with an employee is not deactivated.
    /// </summary>
    public class BLL_AssetsService : IAssetsService
    {
        public const string Handed = "Handed";
        public const string Returned = "Returned";

        private readonly IUnitOfWork _uow;
        private readonly IEmployeeScope _scope;
        private readonly IFileStore _files;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_AssetsService(IUnitOfWork uow, IEmployeeScope scope, IFileStore files, IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _scope = scope;
            _files = files;
            _localizer = localizer;
        }

        private static readonly Expression<Func<AssetAssignment, AssetAssignmentVM>> AssignmentView = a => new AssetAssignmentVM
        {
            Id = a.Id,
            Asset = new AssetVM
            {
                Id = a.AssetId,
                AssetType = new NamedRefVM { Id = a.Asset.AssetTypeId, NameAr = a.Asset.AssetType.NameAr, NameEn = a.Asset.AssetType.NameEn },
                Description = a.Asset.Description,
                SerialNumber = a.Asset.SerialNumber,
                IsActive = a.Asset.IsActive,
                IsHanded = a.ReturnedOn == null,
            },
            Employee = new NamedRefVM { Id = a.EmployeeId, Code = a.Employee.Code, NameAr = a.Employee.NameAr, NameEn = a.Employee.NameEn },
            Status = a.ReturnedOn == null ? Handed : Returned,
            HandedOn = a.HandedOn,
            HandedCondition = a.HandedCondition,
            HandProofFileName = a.HandProofFile != null ? a.HandProofFile.StoredName : null,
            HandProofOriginalName = a.HandProofFile != null ? a.HandProofFile.OriginalName : null,
            ReturnedOn = a.ReturnedOn,
            ReturnedCondition = a.ReturnedCondition,
            ReturnProofFileName = a.ReturnProofFile != null ? a.ReturnProofFile.StoredName : null,
            ReturnProofOriginalName = a.ReturnProofFile != null ? a.ReturnProofFile.OriginalName : null,
        };

        public async Task<(List<AssetVM> Assets, int TotalCount)> GetAssetsAsync(GetAssetsVM model)
        {
            var context = _uow.DbContext;
            var assets = context.Assets.AsQueryable();
            if (!model.IncludeInactive || model.AvailableOnly)
                assets = assets.Where(a => a.IsActive);
            if (model.AvailableOnly)
                assets = assets.Where(a => !context.AssetAssignments.Any(x => x.AssetId == a.Id && x.ReturnedOn == null));
            if (model.AssetTypeId != null)
                assets = assets.Where(a => a.AssetTypeId == model.AssetTypeId);
            if (!string.IsNullOrWhiteSpace(model.Search))
            {
                var search = model.Search.Trim();
                assets = assets.Where(a => a.Description.Contains(search) || (a.SerialNumber != null && a.SerialNumber.Contains(search)));
            }

            var total = await assets.CountAsync();
            var page = await AssetViews(assets.OrderBy(a => a.AssetType.NameEn).ThenBy(a => a.Description).ThenBy(a => a.Id)
                .Skip((model.PageNumber - 1) * model.PageSize).Take(model.PageSize)).ToListAsync();
            return (page, total);
        }

        public async Task<AssetVM> SaveAssetAsync(SaveAssetVM model)
        {
            var context = _uow.DbContext;
            if (!await context.IsAvailableAsync(model.AssetTypeId, LookupCategoryKeys.AssetType, null))
                throw Invalid("assetTypeId", "AssetTypeNotAvailable");
            var serial = string.IsNullOrWhiteSpace(model.SerialNumber) ? null : model.SerialNumber.Trim();
            if (serial != null && await context.Assets.Where(a => a.SerialNumber == serial && a.Id != model.Id).Select(a => (int?)a.Id).FirstOrDefaultAsync() is int taken)
                throw new ConflictException("AssetSerialTaken", new { id = taken });

            var asset = model.Id == 0 ? new Asset() : await context.Assets.AsTracking().FirstOrDefaultAsync(a => a.Id == model.Id) ?? throw new NotFoundException();
            if (!model.IsActive && asset.IsActive && await IsHandedAsync(asset.Id))
                throw new ConflictException("AssetHanded");
            asset.AssetTypeId = model.AssetTypeId;
            asset.Description = model.Description!.Trim();
            asset.SerialNumber = serial;
            asset.IsActive = model.IsActive;
            if (model.Id == 0)
                context.Assets.Add(asset);
            await _uow.SaveChangesAsync();
            return await AssetViews(context.Assets.Where(a => a.Id == asset.Id)).SingleAsync();
        }

        public async Task<(List<AssetAssignmentVM> Assignments, int TotalCount)> GetAssignmentsAsync(GetAssignmentsVM model)
        {
            var assignments = await FilteredAsync(model);
            var total = await assignments.CountAsync();
            var ordered = model.Status == Returned
                ? assignments.OrderByDescending(a => a.ReturnedOn).ThenByDescending(a => a.Id)
                : assignments.OrderByDescending(a => a.HandedOn).ThenByDescending(a => a.Id);
            var page = await ordered.Skip((model.PageNumber - 1) * model.PageSize).Take(model.PageSize).Select(AssignmentView).ToListAsync();
            return (page, total);
        }

        public async Task<AssetAssignmentVM> AssignAsync(AssignAssetVM model)
        {
            var context = _uow.DbContext;
            await _scope.RefuseChangeAsync(model.EmployeeId);
            var status = await context.Employees.Where(e => e.Id == model.EmployeeId).Select(e => e.ServiceStatus).SingleAsync();
            if (!ServiceStatuses.InService.Contains(status))
                throw new ConflictException("AssetEmployeeNotInService");
            var asset = await context.Assets.FirstOrDefaultAsync(a => a.Id == model.AssetId) ?? throw new NotFoundException();
            if (!asset.IsActive)
                throw new ConflictException("AssetInactive");
            await RefuseHandedAsync(asset.Id);

            var assignment = new AssetAssignment
            {
                AssetId = asset.Id,
                EmployeeId = model.EmployeeId,
                HandedOn = model.HandedOn!.Value,
                HandedCondition = Trimmed(model.Condition),
            };
            await _uow.InTransactionAsync(async () =>
            {
                assignment.HandProofFile = await ProofAsync(model.ProofFile, model.EmployeeId);
                context.AssetAssignments.Add(assignment);
                await SaveRefusingSecondHolderAsync(asset.Id);
            });
            return await context.AssetAssignments.Where(a => a.Id == assignment.Id).Select(AssignmentView).SingleAsync();
        }

        public async Task<AssetAssignmentVM> ReturnAsync(ReturnAssetVM model)
        {
            var context = _uow.DbContext;
            var assignment = await context.AssetAssignments.AsTracking().FirstOrDefaultAsync(a => a.Id == model.Id) ?? throw new NotFoundException();
            await _scope.RefuseChangeAsync(assignment.EmployeeId);
            if (assignment.ReturnedOn != null)
                throw new ConflictException("AssetAlreadyReturned");
            if (model.ReturnedOn < assignment.HandedOn)
                throw Invalid("returnedOn", "AssetReturnBeforeHand");

            assignment.ReturnedOn = model.ReturnedOn;
            assignment.ReturnedCondition = Trimmed(model.Condition);
            await _uow.InTransactionAsync(async () =>
            {
                assignment.ReturnProofFile = await ProofAsync(model.ProofFile, assignment.EmployeeId);
                await _uow.SaveChangesAsync();
            });
            return await context.AssetAssignments.Where(a => a.Id == assignment.Id).Select(AssignmentView).SingleAsync();
        }

        /// <summary>The assignments of the employees in scope (one of them: 404 when outside it), by status, type, and text.</summary>
        private async Task<IQueryable<AssetAssignment>> FilteredAsync(GetAssignmentsVM model)
        {
            var assignments = _uow.DbContext.AssetAssignments.Where(a => _scope.Employees().Any(e => e.Id == a.EmployeeId));
            if (model.EmployeeId is int employeeId)
            {
                if (!await _scope.CanViewAsync(employeeId))
                    throw new NotFoundException();
                assignments = assignments.Where(a => a.EmployeeId == employeeId);
            }
            if (model.Status != null)
                assignments = model.Status == Handed ? assignments.Where(a => a.ReturnedOn == null) : assignments.Where(a => a.ReturnedOn != null);
            if (model.AssetTypeId != null)
                assignments = assignments.Where(a => a.Asset.AssetTypeId == model.AssetTypeId);
            if (string.IsNullOrWhiteSpace(model.Search))
                return assignments;

            var search = model.Search.Trim();
            var searchName = SearchText.Normalize(search);
            return assignments.Where(a => a.Employee.SearchName.Contains(searchName) || a.Employee.Code.Contains(search)
                || a.Asset.Description.Contains(search) || (a.Asset.SerialNumber != null && a.Asset.SerialNumber.Contains(search)));
        }

        /// <summary>The assets with who holds them now; the holder's name only when the user sees that employee.</summary>
        private IQueryable<AssetVM> AssetViews(IQueryable<Asset> assets)
        {
            var context = _uow.DbContext;
            var visible = _scope.Employees();
            return assets.Select(a => new AssetVM
            {
                Id = a.Id,
                AssetType = new NamedRefVM { Id = a.AssetTypeId, NameAr = a.AssetType.NameAr, NameEn = a.AssetType.NameEn },
                Description = a.Description,
                SerialNumber = a.SerialNumber,
                IsActive = a.IsActive,
                IsHanded = context.AssetAssignments.Any(x => x.AssetId == a.Id && x.ReturnedOn == null),
                Holder = context.AssetAssignments.Where(x => x.AssetId == a.Id && x.ReturnedOn == null && visible.Any(e => e.Id == x.EmployeeId))
                    .Select(x => new NamedRefVM { Id = x.EmployeeId, Code = x.Employee.Code, NameAr = x.Employee.NameAr, NameEn = x.Employee.NameEn })
                    .FirstOrDefault(),
            });
        }

        private Task<bool> IsHandedAsync(int assetId) =>
            _uow.DbContext.AssetAssignments.AnyAsync(a => a.AssetId == assetId && a.ReturnedOn == null);

        private async Task RefuseHandedAsync(int assetId)
        {
            if (await IsHandedAsync(assetId))
                throw new ConflictException("AssetAlreadyHanded");
        }

        /// <summary>Two hand-overs of one asset at once meet the open-assignment index: the second is refused like the first check.</summary>
        private async Task SaveRefusingSecondHolderAsync(int assetId)
        {
            try
            {
                await _uow.SaveChangesAsync();
            }
            catch (DbUpdateException exception) when (exception.InnerException?.Message.Contains(AssetAssignmentConfig.OpenIndex) == true)
            {
                throw new ConflictException("AssetAlreadyHanded");
            }
        }

        private async Task<StoredFile?> ProofAsync(IFormFile? file, int employeeId) =>
            file == null ? null : await _files.AddAsync(new FileUpload(file, UploadKind.Document, FileArea.EmployeeAssets, employeeId));

        private static string? Trimmed(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

        private InputValidationException Invalid(string field, string messageKey) =>
            new(new Dictionary<string, string[]> { [field] = [_localizer[messageKey]] });
    }
}
