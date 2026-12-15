using DAL.Config.Employees;
using DAL.Entities.Employees;
using DAL.Entities.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Config.Identity
{
    public class ApplicationUserConfig : IEntityTypeConfiguration<ApplicationUser>
    {
        /// <summary>Identity's index names; a save refused by one of them names it in the database error.</summary>
        public const string UserNameIndex = "UserNameIndex";
        public const string EmailIndex = "EmailIndex";

        public void Configure(EntityTypeBuilder<ApplicationUser> builder)
        {
            // Identity checks for a taken email before saving, so two requests at once could both pass;
            // the unique index refuses the second (the login box finds a user by email).
            builder.HasIndex(u => u.NormalizedEmail).HasDatabaseName(EmailIndex).IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL");

            builder.Property(u => u.NameAr).HasMaxLength(200).IsRequired();
            builder.Property(u => u.NameEn).HasMaxLength(200).IsRequired();
            builder.Property(u => u.PreferredLanguage).HasMaxLength(5).IsRequired();
            builder.Property(u => u.SearchName).HasMaxLength(EmployeeLengths.SearchName).IsRequired();

            // BR-01: one employee file per user.
            builder.HasIndex(u => u.EmployeeId).IsUnique().HasFilter("[EmployeeId] IS NOT NULL");
            builder.HasOne<Employee>().WithMany().HasForeignKey(u => u.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class ApplicationRoleConfig : IEntityTypeConfiguration<ApplicationRole>
    {
        public void Configure(EntityTypeBuilder<ApplicationRole> builder)
        {
            builder.Property(r => r.NameAr).HasMaxLength(200).IsRequired();
            builder.Property(r => r.NameEn).HasMaxLength(200).IsRequired();
            builder.Property(r => r.SystemKey).HasMaxLength(100);
            builder.HasIndex(r => r.SystemKey).IsUnique().HasFilter("[SystemKey] IS NOT NULL");
            builder.HasIndex(r => r.NameAr).IsUnique();
            builder.HasIndex(r => r.NameEn).IsUnique();
        }
    }

    public class PermissionDefinitionConfig : IEntityTypeConfiguration<PermissionDefinition>
    {
        public void Configure(EntityTypeBuilder<PermissionDefinition> builder)
        {
            builder.Property(p => p.Key).HasMaxLength(100).IsRequired();
            builder.Property(p => p.NameAr).HasMaxLength(200).IsRequired();
            builder.Property(p => p.NameEn).HasMaxLength(200).IsRequired();
            builder.Property(p => p.GroupKey).HasMaxLength(100).IsRequired();
            builder.Property(p => p.GroupNameAr).HasMaxLength(200).IsRequired();
            builder.Property(p => p.GroupNameEn).HasMaxLength(200).IsRequired();
            builder.HasIndex(p => p.Key).IsUnique();
        }
    }

    public class UserSessionConfig : IEntityTypeConfiguration<UserSession>
    {
        private const int Sha256HexLength = 64;

        public void Configure(EntityTypeBuilder<UserSession> builder)
        {
            builder.Property(s => s.UserId).HasMaxLength(450).IsRequired();

            // Concurrency token: two refreshes of the same token at once cannot both rotate it.
            builder.Property(s => s.TokenHash).HasMaxLength(Sha256HexLength).IsRequired().IsConcurrencyToken();
            builder.Property(s => s.PreviousTokenHash).HasMaxLength(Sha256HexLength);

            builder.HasIndex(s => s.TokenHash).IsUnique();
            builder.HasIndex(s => s.PreviousTokenHash);
            builder.HasIndex(s => s.UserId);

            builder.HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
