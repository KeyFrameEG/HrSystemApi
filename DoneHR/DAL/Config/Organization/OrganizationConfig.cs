using DAL.Entities.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Config.Organization
{
    /// <summary>Name and code lengths shared by the organization records (companies, sectors, departments, positions, grades, locations).</summary>
    public static class OrgLengths
    {
        public const int Name = 200;
        public const int Code = 20;
        public const int City = 100;
        public const int PrintText = 500;
    }

    public class CompanyConfig : IEntityTypeConfiguration<Company>
    {
        public const string CodeIndex = "IX_Companies_Code";

        public void Configure(EntityTypeBuilder<Company> builder)
        {
            builder.Property(c => c.NameAr).HasMaxLength(OrgLengths.Name);
            builder.Property(c => c.NameEn).HasMaxLength(OrgLengths.Name);
            builder.Property(c => c.Code).HasMaxLength(OrgLengths.Code).IsRequired();
            builder.Property(c => c.HeadquartersCity).HasMaxLength(OrgLengths.City);
            builder.Property(c => c.PrintHeaderAr).HasMaxLength(OrgLengths.PrintText);
            builder.Property(c => c.PrintHeaderEn).HasMaxLength(OrgLengths.PrintText);
            builder.Property(c => c.PrintFooterAr).HasMaxLength(OrgLengths.PrintText);
            builder.Property(c => c.PrintFooterEn).HasMaxLength(OrgLengths.PrintText);

            builder.HasIndex(c => c.Code).IsUnique().HasDatabaseName(CodeIndex);
            builder.HasIndex(c => c.NameAr).IsUnique().HasFilter("[NameAr] IS NOT NULL");
            builder.HasIndex(c => c.NameEn).IsUnique().HasFilter("[NameEn] IS NOT NULL");

            builder.HasOne(c => c.LogoFile).WithMany().HasForeignKey(c => c.LogoFileId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class SectorConfig : IEntityTypeConfiguration<Sector>
    {
        public const string CodeIndex = "IX_Sectors_Code";

        public void Configure(EntityTypeBuilder<Sector> builder)
        {
            builder.Property(s => s.NameAr).HasMaxLength(OrgLengths.Name);
            builder.Property(s => s.NameEn).HasMaxLength(OrgLengths.Name);
            builder.Property(s => s.Code).HasMaxLength(OrgLengths.Code).IsRequired();

            builder.HasIndex(s => s.Code).IsUnique().HasDatabaseName(CodeIndex);
            builder.HasIndex(s => new { s.CompanyId, s.NameAr }).IsUnique().HasFilter("[NameAr] IS NOT NULL");
            builder.HasIndex(s => new { s.CompanyId, s.NameEn }).IsUnique().HasFilter("[NameEn] IS NOT NULL");

            builder.HasOne(s => s.Company).WithMany().HasForeignKey(s => s.CompanyId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class DepartmentConfig : IEntityTypeConfiguration<Department>
    {
        public const string CodeIndex = "IX_Departments_Code";

        public void Configure(EntityTypeBuilder<Department> builder)
        {
            builder.Property(d => d.NameAr).HasMaxLength(OrgLengths.Name);
            builder.Property(d => d.NameEn).HasMaxLength(OrgLengths.Name);
            builder.Property(d => d.Code).HasMaxLength(OrgLengths.Code).IsRequired();
            builder.HasIndex(d => d.Code).IsUnique().HasDatabaseName(CodeIndex);

            // Root departments of a sector have no parent: SQL Server treats the null parents as equal, so their names are unique too.
            builder.HasIndex(d => new { d.SectorId, d.ParentDepartmentId, d.NameAr }).IsUnique().HasFilter("[NameAr] IS NOT NULL");
            builder.HasIndex(d => new { d.SectorId, d.ParentDepartmentId, d.NameEn }).IsUnique().HasFilter("[NameEn] IS NOT NULL");

            builder.HasOne(d => d.Sector).WithMany().HasForeignKey(d => d.SectorId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(d => d.ParentDepartment).WithMany().HasForeignKey(d => d.ParentDepartmentId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(d => d.CostCenter).WithMany().HasForeignKey(d => d.CostCenterId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class CostCenterConfig : IEntityTypeConfiguration<CostCenter>
    {
        public const string CodeIndex = "IX_CostCenters_Code";

        public void Configure(EntityTypeBuilder<CostCenter> builder)
        {
            builder.Property(c => c.NameAr).HasMaxLength(OrgLengths.Name);
            builder.Property(c => c.NameEn).HasMaxLength(OrgLengths.Name);
            builder.Property(c => c.Code).HasMaxLength(OrgLengths.Code).IsRequired();

            builder.HasIndex(c => c.Code).IsUnique().HasDatabaseName(CodeIndex);
            builder.HasIndex(c => new { c.CompanyId, c.NameAr }).IsUnique().HasFilter("[NameAr] IS NOT NULL");
            builder.HasIndex(c => new { c.CompanyId, c.NameEn }).IsUnique().HasFilter("[NameEn] IS NOT NULL");

            builder.HasOne(c => c.Company).WithMany().HasForeignKey(c => c.CompanyId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
