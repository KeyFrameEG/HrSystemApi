using DAL.Entities.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Config.Employees
{
    public static class EmployeeLengths
    {
        public const int Code = 30;
        public const int Name = 200;

        /// <summary>Both names normalized and joined (Helper.Text.SearchText.ForNames).</summary>
        public const int SearchName = 450;

        public const int Email = 256;
        public const int Phone = 30;
        public const int Status = 20;
        public const int Reason = 500;
    }

    public class EmployeeConfig : IEntityTypeConfiguration<Employee>
    {
        public const string CodeIndex = "IX_Employees_Code";
        public const string CreationRequestIndex = "IX_Employees_CreationRequestId";

        /// <summary>The one sequence of employee codes for every company; a number taken is never given again.</summary>
        public const string CodeSequence = "EmployeeCodeNumbers";

        public void Configure(EntityTypeBuilder<Employee> builder)
        {
            builder.Property(e => e.Code).HasMaxLength(EmployeeLengths.Code).IsRequired();
            builder.Property(e => e.NameAr).HasMaxLength(EmployeeLengths.Name).IsRequired();
            builder.Property(e => e.NameEn).HasMaxLength(EmployeeLengths.Name).IsRequired();
            builder.Property(e => e.SearchName).HasMaxLength(EmployeeLengths.SearchName).IsRequired();
            builder.Property(e => e.PersonalEmail).HasMaxLength(EmployeeLengths.Email);
            builder.Property(e => e.PersonalPhone).HasMaxLength(EmployeeLengths.Phone);
            builder.Property(e => e.ServiceStatus).HasConversion<string>().HasMaxLength(EmployeeLengths.Status);

            builder.HasIndex(e => e.Code).IsUnique().HasDatabaseName(CodeIndex);
            builder.HasIndex(e => e.CreationRequestId).IsUnique().HasFilter("[CreationRequestId] IS NOT NULL").HasDatabaseName(CreationRequestIndex);

            builder.HasOne(e => e.Gender).WithMany().HasForeignKey(e => e.GenderId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.Nationality).WithMany().HasForeignKey(e => e.NationalityId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.MaritalStatus).WithMany().HasForeignKey(e => e.MaritalStatusId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.Religion).WithMany().HasForeignKey(e => e.ReligionId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class EmployeeJobRecordConfig : IEntityTypeConfiguration<EmployeeJobRecord>
    {
        public void Configure(EntityTypeBuilder<EmployeeJobRecord> builder)
        {
            builder.Property(j => j.ChangeType).HasConversion<string>().HasMaxLength(EmployeeLengths.Status);
            builder.Property(j => j.Reason).HasMaxLength(EmployeeLengths.Reason);

            builder.HasIndex(j => new { j.EmployeeId, j.EffectiveFrom });

            builder.HasOne(j => j.Employee).WithMany().HasForeignKey(j => j.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(j => j.Company).WithMany().HasForeignKey(j => j.CompanyId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(j => j.Location).WithMany().HasForeignKey(j => j.LocationId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(j => j.Department).WithMany().HasForeignKey(j => j.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(j => j.Position).WithMany().HasForeignKey(j => j.PositionId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(j => j.Grade).WithMany().HasForeignKey(j => j.GradeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(j => j.Manager).WithMany().HasForeignKey(j => j.ManagerEmployeeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(j => j.EmploymentType).WithMany().HasForeignKey(j => j.EmploymentTypeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(j => j.CostCenter).WithMany().HasForeignKey(j => j.CostCenterId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class EmployeeStatusHistoryConfig : IEntityTypeConfiguration<EmployeeStatusHistory>
    {
        public void Configure(EntityTypeBuilder<EmployeeStatusHistory> builder)
        {
            builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(EmployeeLengths.Status);
            builder.Property(s => s.Reason).HasMaxLength(EmployeeLengths.Reason);
            builder.HasOne(s => s.Employee).WithMany().HasForeignKey(s => s.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class EmployeeContractConfig : IEntityTypeConfiguration<EmployeeContract>
    {
        public void Configure(EntityTypeBuilder<EmployeeContract> builder)
        {
            builder.HasIndex(c => new { c.EmployeeId, c.StartDate });
            builder.HasOne(c => c.Employee).WithMany().HasForeignKey(c => c.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(c => c.ContractType).WithMany().HasForeignKey(c => c.ContractTypeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(c => c.File).WithMany().HasForeignKey(c => c.FileId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class EmployeeDraftConfig : IEntityTypeConfiguration<EmployeeDraft>
    {
        public void Configure(EntityTypeBuilder<EmployeeDraft> builder)
        {
            builder.Property(d => d.NameAr).HasMaxLength(EmployeeLengths.Name);
            builder.Property(d => d.NameEn).HasMaxLength(EmployeeLengths.Name);
            builder.Property(d => d.Data).IsRequired();
        }
    }

    public class ScopedEmployeeConfig : IEntityTypeConfiguration<ScopedEmployee>
    {
        public void Configure(EntityTypeBuilder<ScopedEmployee> builder)
        {
            builder.HasNoKey().ToTable((string?)null);
        }
    }
}
