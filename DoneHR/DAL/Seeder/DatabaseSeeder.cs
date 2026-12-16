using DAL.Entities.Employees;
using DAL.Entities.Identity;
using DAL.Entities.Organization;
using Helper.Auth;
using Helper.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DAL.Seeder
{
    /// <summary>
    /// Runs on every start after the migrations, in one transaction: creates the missing system roles,
    /// writes the permission names, grants the default permissions, seeds the lookups (LookupSeeder) and
    /// the system and country settings (SettingSeeder), creates the first company once, adds the missing
    /// starting letter templates (LetterTemplateCatalog), adds the starting onboarding template once
    /// (OnboardingTemplateCatalog), and creates the
    /// first System Admin user only while the database has no user at all.
    /// A default permission is granted once only: in the run that creates its role, or in the run that
    /// adds the permission. A permission the admin later removes from a role is therefore never granted
    /// again, because by then both already exist.
    /// </summary>
    public class DatabaseSeeder
    {
        private const string AdminUserName = "admin";
        private const string AdminEmail = "admin@donehr.local";
        private const string AdminPassword = "123456";

        private readonly Context _context;
        private readonly UserManager<ApplicationUser> _users;
        private readonly RoleManager<ApplicationRole> _roles;
        private readonly ILogger<DatabaseSeeder> _logger;

        public DatabaseSeeder(Context context, UserManager<ApplicationUser> users, RoleManager<ApplicationRole> roles, ILogger<DatabaseSeeder> logger)
        {
            _context = context;
            _users = users;
            _roles = roles;
            _logger = logger;
        }

        public async Task SeedAsync()
        {
            EnsureEveryPermissionHasNames();

            await using var transaction = await _context.Database.BeginTransactionAsync();
            var systemRoles = await SeedSystemRolesAsync();
            var addedPermissions = await SeedPermissionNamesAsync();
            await GrantDefaultPermissionsAsync(systemRoles, addedPermissions);
            await new LookupSeeder(_context, _logger).SeedAsync();
            await new SettingSeeder(_context, _logger).SeedAsync();
            await SeedFirstCompanyAsync();
            await SeedLetterTemplatesAsync();
            await SeedOnboardingTemplateAsync();
            await SeedFirstAdminAsync(systemRoles.Single(r => r.Role.SystemKey == SystemRoleKeys.SystemAdmin).Role);
            await FillMissingSearchNamesAsync();
            await transaction.CommitAsync();
        }

        /// <summary>Users made before the search column existed get it once; every later save fills it (Context).</summary>
        private async Task FillMissingSearchNamesAsync()
        {
            var users = await _context.Users.AsTracking().Where(u => u.SearchName == string.Empty).ToListAsync();
            foreach (var user in users)
                user.SearchName = SearchText.ForNames(user.NameAr, user.NameEn);
            if (users.Count > 0)
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Filled the search names of {Count} users.", users.Count);
            }
        }

        private sealed record SeededRole(ApplicationRole Role, bool Created);

        private static void EnsureEveryPermissionHasNames()
        {
            var catalogKeys = PermissionCatalog.Groups.SelectMany(g => g.Permissions).Select(p => p.Key);
            var missing = Permission.All.Except(catalogKeys).ToList();
            if (missing.Count > 0)
                throw new InvalidOperationException($"PermissionCatalog has no names for: {string.Join(", ", missing)}.");
        }

        private async Task<List<SeededRole>> SeedSystemRolesAsync()
        {
            var existing = await _context.Roles.Where(r => r.SystemKey != null).ToListAsync();
            var seeded = new List<SeededRole>();
            foreach (var entry in SystemRoleCatalog.Roles)
            {
                var role = existing.FirstOrDefault(r => r.SystemKey == entry.Key);
                if (role != null)
                {
                    seeded.Add(new SeededRole(role, Created: false));
                    continue;
                }

                role = new ApplicationRole { Name = entry.Key, NameAr = entry.NameAr, NameEn = entry.NameEn, IsSystem = true, SystemKey = entry.Key };
                EnsureSucceeded(await _roles.CreateAsync(role), $"create the {entry.Key} role");
                _logger.LogInformation("Seeded the {RoleKey} role.", entry.Key);
                seeded.Add(new SeededRole(role, Created: true));
            }

            return seeded;
        }

        /// <summary>Adds the missing permissions and keeps the names of the others in step with the catalog. Returns the added keys.</summary>
        private async Task<HashSet<string>> SeedPermissionNamesAsync()
        {
            var existing = await _context.PermissionDefinitions.AsTracking().ToDictionaryAsync(p => p.Key);
            var added = new HashSet<string>();
            var sortOrder = 0;
            foreach (var group in PermissionCatalog.Groups)
            {
                foreach (var entry in group.Permissions)
                {
                    if (!existing.TryGetValue(entry.Key, out var row))
                    {
                        row = new PermissionDefinition { Key = entry.Key, IsSystem = true };
                        _context.PermissionDefinitions.Add(row);
                        added.Add(entry.Key);
                    }

                    CopyNames(row, group, entry, ++sortOrder);
                }
            }

            await _context.SaveChangesAsync();
            if (added.Count > 0)
                _logger.LogInformation("Seeded {Count} permission(s).", added.Count);
            return added;
        }

        private static void CopyNames(PermissionDefinition row, PermissionGroupEntry group, PermissionEntry entry, int sortOrder)
        {
            row.NameAr = entry.NameAr;
            row.NameEn = entry.NameEn;
            row.GroupKey = group.Key;
            row.GroupNameAr = group.NameAr;
            row.GroupNameEn = group.NameEn;
            row.SortOrder = sortOrder;
        }

        private async Task GrantDefaultPermissionsAsync(List<SeededRole> systemRoles, HashSet<string> addedPermissions)
        {
            var grants = PermissionCatalog.Groups
                .SelectMany(g => g.Permissions)
                .SelectMany(permission => systemRoles
                    .Where(r => r.Created || addedPermissions.Contains(permission.Key))
                    .Where(r => r.Role.SystemKey == SystemRoleKeys.SystemAdmin || permission.DefaultRoles.Contains(r.Role.SystemKey!))
                    .Select(r => new IdentityRoleClaim<string> { RoleId = r.Role.Id, ClaimType = HrClaimTypes.Permission, ClaimValue = permission.Key }))
                .ToList();
            if (grants.Count == 0)
                return;

            _context.RoleClaims.AddRange(grants);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Granted {Count} default permission(s) to the system roles.", grants.Count);
        }

        /// <summary>The first company starts with general names that HR replaces; HR adds the other companies.</summary>
        /// <summary>A starting template for each letter type and language that has none; one HR has edited stays as it is.</summary>
        private async Task SeedLetterTemplatesAsync()
        {
            var existing = await _context.LetterTemplates.IgnoreQueryFilters().Select(t => new { t.Type, t.Language }).ToListAsync();
            var missing = LetterTemplateCatalog.Templates.Where(entry => !existing.Any(t => t.Type == entry.Type && t.Language == entry.Language)).ToList();
            foreach (var entry in missing)
                _context.LetterTemplates.Add(new LetterTemplate { Type = entry.Type, Language = entry.Language, Body = entry.Body });
            if (missing.Count > 0)
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Added {Count} letter templates.", missing.Count);
            }
        }

        /// <summary>Only into an empty table: once HR edits the template, even to remove every item, it is theirs.</summary>
        private async Task SeedOnboardingTemplateAsync()
        {
            if (await _context.OnboardingTemplateItems.IgnoreQueryFilters().AnyAsync())
                return;

            var order = 0;
            foreach (var entry in OnboardingTemplateCatalog.Items)
                _context.OnboardingTemplateItems.Add(new OnboardingTemplateItem
                {
                    TitleAr = entry.TitleAr,
                    TitleEn = entry.TitleEn,
                    OwnerKind = entry.OwnerKind,
                    OffsetDays = entry.OffsetDays,
                    RequiresProof = entry.RequiresProof,
                    SortOrder = ++order,
                });
            await _context.SaveChangesAsync();
            _logger.LogInformation("Added the onboarding template.");
        }

        private async Task SeedFirstCompanyAsync()
        {
            if (await _context.Companies.IgnoreQueryFilters().AnyAsync())
                return;

            _context.Companies.Add(new Company { Code = Company.FirstCompanyCode, NameAr = "الشركة", NameEn = "Company" });
            await _context.SaveChangesAsync();
            _logger.LogInformation("Seeded the first company.");
        }

        private async Task SeedFirstAdminAsync(ApplicationRole adminRole)
        {
            if (await _users.Users.AnyAsync())
                return;

            var admin = new ApplicationUser
            {
                UserName = AdminUserName,
                Email = AdminEmail,
                EmailConfirmed = true,
                NameAr = "مسؤول النظام",
                NameEn = "System Admin",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
            };
            // The hash is set directly because the password rules (8 characters, upper case, symbol)
            // would refuse this short password; the rules still apply to every other user and to any
            // later change of this one.
            admin.PasswordHash = _users.PasswordHasher.HashPassword(admin, AdminPassword);
            EnsureSucceeded(await _users.CreateAsync(admin), "create the first System Admin");
            EnsureSucceeded(await _users.AddToRoleAsync(admin, adminRole.Name!), "give the first System Admin its role");
            _logger.LogInformation("Seeded the first System Admin user {UserId}.", admin.Id);
        }

        /// <summary>Stops the start with the Identity error codes only (never the values that failed).</summary>
        private static void EnsureSucceeded(IdentityResult result, string action)
        {
            if (!result.Succeeded)
                throw new InvalidOperationException($"Seeder could not {action}: {string.Join(", ", result.Errors.Select(e => e.Code))}.");
        }
    }
}
