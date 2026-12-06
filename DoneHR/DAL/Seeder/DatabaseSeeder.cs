using DAL.Entities.Identity;
using Helper.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DAL.Seeder
{
    /// <summary>
    /// Runs on every start after the migrations. Creates the System Admin role when it is missing,
    /// and the first System Admin user only while the database has no user at all. The other system
    /// roles and their default permissions belong to P1-A4.
    /// </summary>
    public class DatabaseSeeder
    {
        // The first admin is fixed in code like Done's SuperAdmin, so every fresh database has the
        // same login (the user's decision of 2026-12-06, an exception to the no-secrets-in-files rule).
        // Change the password after the first login on any customer installation.
        private const string AdminUserName = "admin";
        private const string AdminEmail = "admin@donehr.local";
        private const string AdminPassword = "123456";

        private readonly UserManager<ApplicationUser> _users;
        private readonly RoleManager<ApplicationRole> _roles;
        private readonly ILogger<DatabaseSeeder> _logger;

        public DatabaseSeeder(UserManager<ApplicationUser> users, RoleManager<ApplicationRole> roles, ILogger<DatabaseSeeder> logger)
        {
            _users = users;
            _roles = roles;
            _logger = logger;
        }

        public async Task SeedAsync()
        {
            var adminRole = await SeedSystemAdminRoleAsync();
            await SeedFirstAdminAsync(adminRole);
        }

        private async Task<ApplicationRole> SeedSystemAdminRoleAsync()
        {
            var role = await _roles.Roles.FirstOrDefaultAsync(r => r.SystemKey == SystemRoleKeys.SystemAdmin);
            if (role != null)
                return role;

            role = new ApplicationRole
            {
                Name = SystemRoleKeys.SystemAdmin,
                NameAr = "مسؤول النظام",
                NameEn = "System Admin",
                IsSystem = true,
                SystemKey = SystemRoleKeys.SystemAdmin,
            };
            EnsureSucceeded(await _roles.CreateAsync(role), "create the System Admin role");
            _logger.LogInformation("Seeded the System Admin role.");
            return role;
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
