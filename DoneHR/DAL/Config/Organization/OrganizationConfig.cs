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

        /// <summary>Money amounts (salary bands): 16 digits before the point and 2 after.</summary>
        public const int AmountPrecision = 18;
        public const int AmountScale = 2;

        public const int Address = 500;
        public const int TimeZone = 64;

        /// <summary>Coordinates in degrees with 6 decimals (about 0.1 meter).</summary>
        public const int CoordinatePrecision = 9;
        public const int CoordinateScale = 6;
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
            builder.HasOne(s => s.HeadEmployee).WithMany().HasForeignKey(s => s.HeadEmployeeId).OnDelete(DeleteBehavior.Restrict);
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
            builder.HasOne(d => d.HeadEmployee).WithMany().HasForeignKey(d => d.HeadEmployeeId).OnDelete(DeleteBehavior.Restrict);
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

    public class GradeConfig : IEntityTypeConfiguration<Grade>
    {
        public const string CodeIndex = "IX_Grades_Code";

        public void Configure(EntityTypeBuilder<Grade> builder)
        {
            builder.Property(g => g.NameAr).HasMaxLength(OrgLengths.Name);
            builder.Property(g => g.NameEn).HasMaxLength(OrgLengths.Name);
            builder.Property(g => g.Code).HasMaxLength(OrgLengths.Code).IsRequired();
            builder.Property(g => g.MinSalary).HasPrecision(OrgLengths.AmountPrecision, OrgLengths.AmountScale);
            builder.Property(g => g.MidSalary).HasPrecision(OrgLengths.AmountPrecision, OrgLengths.AmountScale);
            builder.Property(g => g.MaxSalary).HasPrecision(OrgLengths.AmountPrecision, OrgLengths.AmountScale);

            builder.HasIndex(g => g.Code).IsUnique().HasDatabaseName(CodeIndex);
            builder.HasIndex(g => g.NameAr).IsUnique().HasFilter("[NameAr] IS NOT NULL");
            builder.HasIndex(g => g.NameEn).IsUnique().HasFilter("[NameEn] IS NOT NULL");
        }
    }

    public class PositionConfig : IEntityTypeConfiguration<Position>
    {
        public void Configure(EntityTypeBuilder<Position> builder)
        {
            builder.Property(p => p.NameAr).HasMaxLength(OrgLengths.Name);
            builder.Property(p => p.NameEn).HasMaxLength(OrgLengths.Name);

            builder.HasIndex(p => new { p.DepartmentId, p.NameAr }).IsUnique().HasFilter("[NameAr] IS NOT NULL");
            builder.HasIndex(p => new { p.DepartmentId, p.NameEn }).IsUnique().HasFilter("[NameEn] IS NOT NULL");

            builder.HasOne(p => p.Department).WithMany().HasForeignKey(p => p.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(p => p.Grade).WithMany().HasForeignKey(p => p.GradeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(p => p.SuggestedRole).WithMany().HasForeignKey(p => p.SuggestedRoleId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class LocationConfig : IEntityTypeConfiguration<Location>
    {
        public void Configure(EntityTypeBuilder<Location> builder)
        {
            builder.Property(l => l.Country).HasMaxLength(2).IsRequired();
            builder.Property(l => l.NameAr).HasMaxLength(OrgLengths.Name);
            builder.Property(l => l.NameEn).HasMaxLength(OrgLengths.Name);
            builder.Property(l => l.City).HasMaxLength(OrgLengths.City).IsRequired();
            builder.Property(l => l.Address).HasMaxLength(OrgLengths.Address).IsRequired();
            builder.Property(l => l.Latitude).HasPrecision(OrgLengths.CoordinatePrecision, OrgLengths.CoordinateScale);
            builder.Property(l => l.Longitude).HasPrecision(OrgLengths.CoordinatePrecision, OrgLengths.CoordinateScale);
            builder.Property(l => l.TimeZone).HasMaxLength(OrgLengths.TimeZone).IsRequired();

            builder.HasIndex(l => new { l.CompanyId, l.NameAr }).IsUnique().HasFilter("[NameAr] IS NOT NULL");
            builder.HasIndex(l => new { l.CompanyId, l.NameEn }).IsUnique().HasFilter("[NameEn] IS NOT NULL");

            builder.HasOne(l => l.Company).WithMany().HasForeignKey(l => l.CompanyId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
