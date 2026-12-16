using System.Linq.Expressions;
using BLL.Infrastructure.Employees;
using BLL.Infrastructure.Files;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Employees;
using DAL.Entities.Employees;
using Helper;
using Helper.Auth;
using Helper.Exceptions;
using Helper.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace BLL.Business
{
    /// <summary>
    /// Onboarding checklists (screen ش11). HrOnboarding.Manage edits the template and sees and updates every
    /// item of the employees in scope (never of one's own file); an item's owner (its user, a user of its
    /// role) sees and updates that item wherever the employee is. Anyone else gets 404.
    /// </summary>
    public class BLL_OnboardingService : IOnboardingService
    {
        private readonly IUnitOfWork _uow;
        private readonly IEmployeeScope _scope;
        private readonly IFileStore _files;
        private readonly ICurrentUser _currentUser;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public BLL_OnboardingService(IUnitOfWork uow, IEmployeeScope scope, IFileStore files, ICurrentUser currentUser, IStringLocalizer<SharedResource> localizer)
        {
            _uow = uow;
            _scope = scope;
            _files = files;
            _currentUser = currentUser;
            _localizer = localizer;
        }

        private static readonly Expression<Func<OnboardingItem, ItemRow>> RowView = i => new ItemRow
        {
            OwnerKind = i.OwnerKind,
            Status = i.Status,
            OwnerUserId = i.OwnerUserId,
            OwnerRoleId = i.OwnerRoleId,
            View = new OnboardingItemVM
            {
                Id = i.Id,
                Employee = new NamedRefVM { Id = i.Checklist.EmployeeId, Code = i.Checklist.Employee.Code, NameAr = i.Checklist.Employee.NameAr, NameEn = i.Checklist.Employee.NameEn },
                TitleAr = i.TitleAr,
                TitleEn = i.TitleEn,
                OwnerUser = i.OwnerUser == null ? null : new IdentityRefVM { Id = i.OwnerUser.Id, NameAr = i.OwnerUser.NameAr, NameEn = i.OwnerUser.NameEn },
                OwnerRole = i.OwnerRole == null ? null : new IdentityRefVM { Id = i.OwnerRole.Id, NameAr = i.OwnerRole.NameAr, NameEn = i.OwnerRole.NameEn },
                DueDate = i.DueDate,
                RequiresProof = i.RequiresProof,
                ProofFileName = i.ProofFile != null ? i.ProofFile.StoredName : null,
                ProofOriginalName = i.ProofFile != null ? i.ProofFile.OriginalName : null,
                Notes = i.Notes,
                DoneAt = i.DoneAt,
                DoneBy = i.DoneByUser == null ? null : new IdentityRefVM { Id = i.DoneByUser.Id, NameAr = i.DoneByUser.NameAr, NameEn = i.DoneByUser.NameEn },
                ExternalTaskId = i.ExternalTaskId,
            },
        };

        /// <summary>An item's view with the values its owner check and its texts are computed from.</summary>
        private sealed class ItemRow
        {
            public OnboardingItemVM View { get; init; } = null!;
            public OnboardingOwnerKind OwnerKind { get; init; }
            public OnboardingItemStatus Status { get; init; }
            public string? OwnerUserId { get; init; }
            public string? OwnerRoleId { get; init; }
        }

        public async Task<List<OnboardingTemplateItemVM>> GetTemplateAsync()
        {
            var items = await _uow.DbContext.OnboardingTemplateItems.Include(i => i.OwnerUser).Include(i => i.OwnerRole)
                .OrderBy(i => i.SortOrder).ThenBy(i => i.Id).ToListAsync();
            return [.. items.Select(TemplateView)];
        }

        public async Task<List<OnboardingTemplateItemVM>> SaveTemplateAsync(SaveOnboardingTemplateVM model)
        {
            var context = _uow.DbContext;
            await RefuseUnknownOwnersAsync(model.Items);
            var existing = await context.OnboardingTemplateItems.AsTracking().ToListAsync();
            if (model.Items.Any(i => i.Id != 0 && !existing.Any(e => e.Id == i.Id)))
                throw new NotFoundException();

            foreach (var removed in existing.Where(e => !model.Items.Any(i => i.Id == e.Id)))
                removed.IsDeleted = true;
            for (var order = 0; order < model.Items.Count; order++)
            {
                var input = model.Items[order];
                var item = existing.FirstOrDefault(e => e.Id == input.Id) ?? context.OnboardingTemplateItems.Add(new OnboardingTemplateItem()).Entity;
                Fill(item, input, order + 1);
            }
            await _uow.SaveChangesAsync();
            return await GetTemplateAsync();
        }

        public async Task<OnboardingChecklistVM> GetChecklistAsync(int employeeId)
        {
            var context = _uow.DbContext;
            var checklist = await context.OnboardingChecklists.Where(c => c.EmployeeId == employeeId)
                .Select(c => new { c.Id, Employee = new NamedRefVM { Id = c.EmployeeId, Code = c.Employee.Code, NameAr = c.Employee.NameAr, NameEn = c.Employee.NameEn } })
                .FirstOrDefaultAsync() ?? throw new NotFoundException();

            var rows = await RowsAsync(context.OnboardingItems.Where(i => i.ChecklistId == checklist.Id));
            var managesAll = await ManagesAsync(employeeId);
            var myRoleIds = await MyRoleIdsAsync();
            var visible = managesAll ? rows : rows.Where(r => Owns(r.OwnerUserId, r.OwnerRoleId, myRoleIds)).ToList();
            if (visible.Count == 0)
                throw new NotFoundException();

            var doneCount = rows.Count(r => r.Status == OnboardingItemStatus.Done);
            return new OnboardingChecklistVM
            {
                Employee = checklist.Employee,
                ItemCount = rows.Count,
                DoneCount = doneCount,
                Progress = doneCount * 100 / rows.Count,
                Items = [.. visible.Select(r => Shown(r, managesAll || Owns(r.OwnerUserId, r.OwnerRoleId, myRoleIds)))],
            };
        }

        public async Task<OnboardingItemVM> UpdateItemAsync(UpdateOnboardingItemVM model)
        {
            var context = _uow.DbContext;
            var item = await context.OnboardingItems.AsTracking().Include(i => i.Checklist).FirstOrDefaultAsync(i => i.Id == model.Id) ?? throw new NotFoundException();
            await RefuseNotOwnerAsync(item);

            var status = Enum.Parse<OnboardingItemStatus>(model.Status!);
            if (status == OnboardingItemStatus.Done && item.RequiresProof && item.ProofFileId == null && model.ProofFile == null)
                throw new ConflictException("OnboardingProofRequired");
            SetStatus(item, status);
            item.Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim();
            await _uow.InTransactionAsync(async () =>
            {
                if (model.ProofFile != null)
                    item.ProofFile = await _files.AddAsync(new FileUpload(model.ProofFile, UploadKind.Document, FileArea.EmployeeOnboarding, item.Checklist.EmployeeId));
                await _uow.SaveChangesAsync();
            });

            var row = (await RowsAsync(context.OnboardingItems.Where(i => i.Id == item.Id))).Single();
            return Shown(row, true);
        }

        public async Task<(List<OnboardingItemVM> Items, int TotalCount)> GetMyItemsAsync(GetMyOnboardingItemsVM model)
        {
            var items = await MineAsync();
            if (model.OpenOnly)
                items = items.Where(i => i.Status != OnboardingItemStatus.Done);
            if (model.Status != null)
            {
                var status = Enum.Parse<OnboardingItemStatus>(model.Status);
                items = items.Where(i => i.Status == status);
            }

            var total = await items.CountAsync();
            var page = await RowsAsync(items.OrderBy(i => i.DueDate).ThenBy(i => i.Id).Skip((model.PageNumber - 1) * model.PageSize).Take(model.PageSize));
            return ([.. page.Select(r => Shown(r, true))], total);
        }

        /// <summary>The user's items: their own, their roles', and HR's of the employees they see when they hold HrOnboarding.Manage.</summary>
        private async Task<IQueryable<OnboardingItem>> MineAsync()
        {
            var context = _uow.DbContext;
            var userId = _currentUser.UserId;
            var myRoleIds = await MyRoleIdsAsync();
            var managesHr = _currentUser.HasAnyPermission(Permission.HrOnboarding.Manage);
            var managed = _scope.Employees();
            var ownFileId = await _scope.OwnEmployeeIdAsync();
            return context.OnboardingItems.Where(i => i.OwnerUserId == userId
                || (i.OwnerRoleId != null && myRoleIds.Contains(i.OwnerRoleId))
                || (managesHr && i.OwnerKind == OnboardingOwnerKind.Hr && i.Checklist.EmployeeId != ownFileId && managed.Any(e => e.Id == i.Checklist.EmployeeId)));
        }

        /// <summary>The owner may change an item; otherwise HrOnboarding.Manage in scope, never on one's own file (404 outside, 409 own).</summary>
        private async Task RefuseNotOwnerAsync(OnboardingItem item)
        {
            if (Owns(item.OwnerUserId, item.OwnerRoleId, await MyRoleIdsAsync()))
                return;
            if (!_currentUser.HasAnyPermission(Permission.HrOnboarding.Manage))
                throw new NotFoundException();
            await _scope.RefuseChangeAsync(item.Checklist.EmployeeId);
        }

        private async Task<bool> ManagesAsync(int employeeId) =>
            _currentUser.HasAnyPermission(Permission.HrOnboarding.Manage)
            && await _scope.CanViewAsync(employeeId)
            && await _scope.OwnEmployeeIdAsync() != employeeId;

        private Task<List<string>> MyRoleIdsAsync() =>
            _uow.DbContext.UserRoles.Where(ur => ur.UserId == _currentUser.UserId).Select(ur => ur.RoleId).ToListAsync();

        private bool Owns(string? ownerUserId, string? ownerRoleId, List<string> myRoleIds) =>
            ownerUserId == _currentUser.UserId || (ownerRoleId != null && myRoleIds.Contains(ownerRoleId));

        private static async Task<List<ItemRow>> RowsAsync(IQueryable<OnboardingItem> items) =>
            await items.OrderBy(i => i.SortOrder).ThenBy(i => i.Id)
                .Select(RowView)
                .ToListAsync();

        private static OnboardingItemVM Shown(ItemRow row, bool canUpdate)
        {
            var view = row.View;
            view.OwnerKind = row.OwnerKind.ToString();
            view.Status = row.Status.ToString();
            view.IsOverdue = row.Status != OnboardingItemStatus.Done && view.DueDate < HrSettings.Today;
            view.CanUpdate = canUpdate;
            return view;
        }

        private void SetStatus(OnboardingItem item, OnboardingItemStatus status)
        {
            if (status == OnboardingItemStatus.Done && item.Status != OnboardingItemStatus.Done)
            {
                item.DoneAt = DateTime.UtcNow;
                item.DoneByUserId = _currentUser.UserId;
            }
            else if (status != OnboardingItemStatus.Done)
            {
                item.DoneAt = null;
                item.DoneByUserId = null;
            }
            item.Status = status;
        }

        /// <summary>A User item names an active user, a Role item an existing role; both 400 otherwise.</summary>
        private async Task RefuseUnknownOwnersAsync(List<SaveOnboardingTemplateItemVM> items)
        {
            var context = _uow.DbContext;
            var errors = new Dictionary<string, string[]>();
            for (var index = 0; index < items.Count; index++)
            {
                var item = items[index];
                if (item.OwnerKind == nameof(OnboardingOwnerKind.User) && !await context.Users.AnyAsync(u => u.Id == item.OwnerUserId && u.IsActive))
                    errors[$"items[{index}].ownerUserId"] = [_localizer["OnboardingOwnerUserNotFound"]];
                if (item.OwnerKind == nameof(OnboardingOwnerKind.Role) && !await context.Roles.AnyAsync(r => r.Id == item.OwnerRoleId))
                    errors[$"items[{index}].ownerRoleId"] = [_localizer["OnboardingOwnerRoleNotFound"]];
            }
            if (errors.Count > 0)
                throw new InputValidationException(errors);
        }

        private static void Fill(OnboardingTemplateItem item, SaveOnboardingTemplateItemVM input, int sortOrder)
        {
            var kind = Enum.Parse<OnboardingOwnerKind>(input.OwnerKind!);
            item.TitleAr = input.TitleAr!.Trim();
            item.TitleEn = input.TitleEn!.Trim();
            item.OwnerKind = kind;
            item.OwnerUserId = kind == OnboardingOwnerKind.User ? input.OwnerUserId : null;
            item.OwnerRoleId = kind == OnboardingOwnerKind.Role ? input.OwnerRoleId : null;
            item.OffsetDays = input.OffsetDays;
            item.RequiresProof = input.RequiresProof;
            item.SortOrder = sortOrder;
        }

        private static OnboardingTemplateItemVM TemplateView(OnboardingTemplateItem item) => new()
        {
            Id = item.Id,
            TitleAr = item.TitleAr,
            TitleEn = item.TitleEn,
            OwnerKind = item.OwnerKind.ToString(),
            OwnerUser = item.OwnerUser == null ? null : new IdentityRefVM { Id = item.OwnerUser.Id, NameAr = item.OwnerUser.NameAr, NameEn = item.OwnerUser.NameEn },
            OwnerRole = item.OwnerRole == null ? null : new IdentityRefVM { Id = item.OwnerRole.Id, NameAr = item.OwnerRole.NameAr, NameEn = item.OwnerRole.NameEn },
            OffsetDays = item.OffsetDays,
            RequiresProof = item.RequiresProof,
        };
    }
}
