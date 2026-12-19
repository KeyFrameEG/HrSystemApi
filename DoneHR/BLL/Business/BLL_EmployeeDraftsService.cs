using System.Text.Json;
using BLL.Infrastructure.Settings;
using BLL.MangmentOpreation;
using BLL.Services;
using BLL.ViewModels.Employees;
using DAL.Entities.Employees;
using DAL.Seeder;
using Helper.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace BLL.Business
{
    /// <summary>
    /// Incomplete create-employee forms, shared by everyone who creates employees. A draft is only kept
    /// while Hiring.AllowDrafts is on; drafts kept before it was switched off can still be finished or
    /// deleted. Creating the employee removes its draft (BLL_HiringService).
    /// </summary>
    public class BLL_EmployeeDraftsService : IEmployeeDraftsService
    {
        private readonly IUnitOfWork _uow;
        private readonly IHrSettings _settings;

        public BLL_EmployeeDraftsService(IUnitOfWork uow, IHrSettings settings)
        {
            _uow = uow;
            _settings = settings;
        }

        public async Task<List<DraftListItemVM>> GetDraftsAsync()
        {
            var users = _uow.DbContext.Users;
            return await _uow.DbContext.EmployeeDrafts
                .OrderByDescending(d => d.UpdatedAt ?? d.CreatedAt)
                .Select(d => new DraftListItemVM
                {
                    Id = d.Id,
                    NameAr = d.NameAr,
                    NameEn = d.NameEn,
                    SavedBy = users.Where(u => u.Id == (d.UpdatedBy ?? d.CreatedBy)).Select(u => u.UserName).FirstOrDefault(),
                    SavedAt = d.UpdatedAt ?? d.CreatedAt,
                })
                .ToListAsync();
        }

        public async Task<EmployeeDraftVM> GetDraftAsync(DraftIdVM model)
        {
            var users = _uow.DbContext.Users;
            var draft = await _uow.DbContext.EmployeeDrafts.Where(d => d.Id == model.Id)
                .Select(d => new
                {
                    d.Id,
                    d.NameAr,
                    d.NameEn,
                    d.Data,
                    SavedBy = users.Where(u => u.Id == (d.UpdatedBy ?? d.CreatedBy)).Select(u => u.UserName).FirstOrDefault(),
                    SavedAt = d.UpdatedAt ?? d.CreatedAt,
                })
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException();
            return new EmployeeDraftVM
            {
                Id = draft.Id,
                NameAr = draft.NameAr,
                NameEn = draft.NameEn,
                SavedBy = draft.SavedBy,
                SavedAt = draft.SavedAt,
                Data = JsonSerializer.Deserialize<EmployeeFormVM>(draft.Data)!,
            };
        }

        /// <summary>The names shown in the list are the form's, or the linked account's.</summary>
        public async Task<int> SaveDraftAsync(SaveDraftVM model)
        {
            if (!await _settings.GetBoolAsync(SettingKeys.HiringAllowDrafts))
                throw new ConflictException("DraftsNotAllowed");

            var draft = model.Id == null
                ? _uow.DbContext.EmployeeDrafts.Add(new EmployeeDraft()).Entity
                : await _uow.DbContext.EmployeeDrafts.AsTracking().FirstOrDefaultAsync(d => d.Id == model.Id) ?? throw new NotFoundException();

            var form = model.Data;
            var account = form.UserId == null ? null : await _uow.DbContext.Users.Where(u => u.Id == form.UserId)
                .Select(u => new { u.NameAr, u.NameEn }).FirstOrDefaultAsync();
            draft.NameAr = account?.NameAr ?? Trimmed(form.NameAr);
            draft.NameEn = account?.NameEn ?? Trimmed(form.NameEn);
            draft.Data = JsonSerializer.Serialize(form);
            await _uow.SaveChangesAsync();
            return draft.Id;
        }

        public async Task DeleteDraftAsync(DraftIdVM model)
        {
            var draft = await _uow.DbContext.EmployeeDrafts.AsTracking().FirstOrDefaultAsync(d => d.Id == model.Id)
                ?? throw new NotFoundException();
            _uow.DbContext.EmployeeDrafts.Remove(draft);
            await _uow.SaveChangesAsync();
        }

        private static string? Trimmed(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
