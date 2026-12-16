using DAL.Entities.Employees;
using DAL.Entities.Lookups;
using DAL.Entities.Organization;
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
        public const int Address = 500;
        public const int Institution = 200;
        public const int DocumentNumber = 50;
        public const int Iban = 34;
        public const int MessageKey = 100;
        public const int FileName = 255;

        /// <summary>The text entered; the column holds it encrypted, without a length.</summary>
        public const int PayTerms = 200;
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
            builder.Property(e => e.WorkPhone).HasMaxLength(EmployeeLengths.Phone);
            builder.Property(e => e.Address).HasMaxLength(EmployeeLengths.Address);
            builder.Property(e => e.ServiceStatus).HasConversion<string>().HasMaxLength(EmployeeLengths.Status);

            builder.HasIndex(e => e.Code).IsUnique().HasDatabaseName(CodeIndex);
            builder.HasIndex(e => e.CreationRequestId).IsUnique().HasFilter("[CreationRequestId] IS NOT NULL").HasDatabaseName(CreationRequestIndex);

            builder.HasOne(e => e.Gender).WithMany().HasForeignKey(e => e.GenderId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.Nationality).WithMany().HasForeignKey(e => e.NationalityId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.MaritalStatus).WithMany().HasForeignKey(e => e.MaritalStatusId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.Religion).WithMany().HasForeignKey(e => e.ReligionId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.Photo).WithMany().HasForeignKey(e => e.PhotoFileId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class EmployeeJobRecordConfig : IEntityTypeConfiguration<EmployeeJobRecord>
    {
        public void Configure(EntityTypeBuilder<EmployeeJobRecord> builder)
        {
            builder.Property(j => j.ChangeType).HasConversion<string>().HasMaxLength(EmployeeLengths.Status);
            builder.Property(j => j.Reason).HasMaxLength(EmployeeLengths.Reason);
            builder.Property(j => j.NoManagerReason).HasMaxLength(EmployeeLengths.Reason);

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

    public class JobChangeConfig : IEntityTypeConfiguration<JobChange>
    {
        public void Configure(EntityTypeBuilder<JobChange> builder)
        {
            builder.Property(c => c.Type).HasConversion<string>().HasMaxLength(EmployeeLengths.Status);
            builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(EmployeeLengths.Status);
            builder.Property(c => c.PreviousStatus).HasConversion<string>().HasMaxLength(EmployeeLengths.Status);
            builder.Property(c => c.NewStatus).HasConversion<string>().HasMaxLength(EmployeeLengths.Status);
            builder.Property(c => c.Reason).HasMaxLength(EmployeeLengths.Reason);
            builder.Property(c => c.NoManagerReason).HasMaxLength(EmployeeLengths.Reason);
            builder.Property(c => c.OverrideReason).HasMaxLength(EmployeeLengths.Reason);
            builder.Property(c => c.FailureKey).HasMaxLength(EmployeeLengths.MessageKey);

            builder.HasIndex(c => new { c.Status, c.EffectiveDate });
            builder.HasIndex(c => new { c.EmployeeId, c.EffectiveDate });

            builder.HasOne(c => c.Employee).WithMany().HasForeignKey(c => c.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(c => c.JobRecord).WithMany().HasForeignKey(c => c.JobRecordId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Company>().WithMany().HasForeignKey(c => c.CompanyId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Location>().WithMany().HasForeignKey(c => c.LocationId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Department>().WithMany().HasForeignKey(c => c.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Position>().WithMany().HasForeignKey(c => c.PositionId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Grade>().WithMany().HasForeignKey(c => c.GradeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Employee>().WithMany().HasForeignKey(c => c.ManagerEmployeeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Lookup>().WithMany().HasForeignKey(c => c.EmploymentTypeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<CostCenter>().WithMany().HasForeignKey(c => c.CostCenterId).OnDelete(DeleteBehavior.Restrict);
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
            // Many versions share their first version; without this the convention keeps the index of a one-to-one guess.
            builder.HasIndex(c => c.FirstVersionId).IsUnique(false);
            builder.HasIndex(c => c.PreviousVersionId).IsUnique().HasFilter("[PreviousVersionId] IS NOT NULL");
            builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(EmployeeLengths.Status);
            builder.Property(c => c.Change).HasConversion<string>().HasMaxLength(EmployeeLengths.Status);
            builder.HasOne(c => c.Employee).WithMany().HasForeignKey(c => c.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(c => c.ContractType).WithMany().HasForeignKey(c => c.ContractTypeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(c => c.File).WithMany().HasForeignKey(c => c.FileId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(c => c.FirstVersion).WithMany().HasForeignKey(c => c.FirstVersionId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(c => c.PreviousVersion).WithMany().HasForeignKey(c => c.PreviousVersionId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class EmergencyContactConfig : IEntityTypeConfiguration<EmergencyContact>
    {
        public void Configure(EntityTypeBuilder<EmergencyContact> builder)
        {
            builder.Property(c => c.Name).HasMaxLength(EmployeeLengths.Name).IsRequired();
            builder.Property(c => c.Phone).HasMaxLength(EmployeeLengths.Phone).IsRequired();
            builder.HasOne(c => c.Employee).WithMany().HasForeignKey(c => c.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(c => c.Relationship).WithMany().HasForeignKey(c => c.RelationshipId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class EmployeeDependentConfig : IEntityTypeConfiguration<EmployeeDependent>
    {
        public void Configure(EntityTypeBuilder<EmployeeDependent> builder)
        {
            builder.Property(d => d.Name).HasMaxLength(EmployeeLengths.Name).IsRequired();
            builder.HasOne(d => d.Employee).WithMany().HasForeignKey(d => d.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(d => d.Relationship).WithMany().HasForeignKey(d => d.RelationshipId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(d => d.Gender).WithMany().HasForeignKey(d => d.GenderId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class EmployeeEducationConfig : IEntityTypeConfiguration<EmployeeEducation>
    {
        public void Configure(EntityTypeBuilder<EmployeeEducation> builder)
        {
            builder.Property(e => e.Institution).HasMaxLength(EmployeeLengths.Institution).IsRequired();
            builder.Property(e => e.Major).HasMaxLength(EmployeeLengths.Institution);
            builder.HasOne(e => e.Employee).WithMany().HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(e => e.EducationLevel).WithMany().HasForeignKey(e => e.EducationLevelId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class EmployeeExperienceConfig : IEntityTypeConfiguration<EmployeeExperience>
    {
        public void Configure(EntityTypeBuilder<EmployeeExperience> builder)
        {
            builder.Property(e => e.CompanyName).HasMaxLength(EmployeeLengths.Institution).IsRequired();
            builder.Property(e => e.JobTitle).HasMaxLength(EmployeeLengths.Name).IsRequired();
            builder.HasOne(e => e.Employee).WithMany().HasForeignKey(e => e.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class EmployeeBankAccountConfig : IEntityTypeConfiguration<EmployeeBankAccount>
    {
        public void Configure(EntityTypeBuilder<EmployeeBankAccount> builder)
        {
            builder.Property(b => b.AccountHolderName).HasMaxLength(EmployeeLengths.Name).IsRequired();
            builder.HasIndex(b => b.EmployeeId).IsUnique().HasFilter("[IsDeleted] = 0");
            builder.HasOne(b => b.Employee).WithMany().HasForeignKey(b => b.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(b => b.Bank).WithMany().HasForeignKey(b => b.BankId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class EmployeeDocumentConfig : IEntityTypeConfiguration<EmployeeDocument>
    {
        public void Configure(EntityTypeBuilder<EmployeeDocument> builder)
        {
            builder.Property(d => d.Notes).HasMaxLength(EmployeeLengths.Reason);
            builder.HasIndex(d => new { d.EmployeeId, d.DocumentTypeId });
            builder.HasIndex(d => new { d.ReplacedById, d.ExpiryDate });
            builder.HasOne(d => d.Employee).WithMany().HasForeignKey(d => d.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(d => d.DocumentType).WithMany().HasForeignKey(d => d.DocumentTypeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(d => d.File).WithMany().HasForeignKey(d => d.FileId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(d => d.ReplacedBy).WithMany().HasForeignKey(d => d.ReplacedById).OnDelete(DeleteBehavior.Restrict);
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

    public class ImportBatchConfig : IEntityTypeConfiguration<ImportBatch>
    {
        public void Configure(EntityTypeBuilder<ImportBatch> builder)
        {
            builder.Property(b => b.FileName).HasMaxLength(EmployeeLengths.FileName);
            builder.Property(b => b.Status).HasConversion<string>().HasMaxLength(EmployeeLengths.Status);
            builder.Property(b => b.Columns).IsRequired();
            builder.HasIndex(b => b.CreatedBy);
        }
    }

    public class ImportRowConfig : IEntityTypeConfiguration<ImportRow>
    {
        public void Configure(EntityTypeBuilder<ImportRow> builder)
        {
            builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(EmployeeLengths.Status);
            builder.Property(r => r.Cells).IsRequired();
            builder.Property(r => r.UserName).HasMaxLength(EmployeeLengths.Name);
            builder.HasIndex(r => new { r.BatchId, r.RowNumber }).IsUnique();
            builder.HasOne(r => r.Batch).WithMany().HasForeignKey(r => r.BatchId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(r => r.Employee).WithMany().HasForeignKey(r => r.EmployeeId).OnDelete(DeleteBehavior.Restrict);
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
