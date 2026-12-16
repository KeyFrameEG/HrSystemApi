using DAL.Entities.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Config.Employees
{
    public static class OnboardingLengths
    {
        public const int Title = 200;
        public const int Notes = 1000;
        public const int Enum = 20;
    }

    public class OnboardingTemplateItemConfig : IEntityTypeConfiguration<OnboardingTemplateItem>
    {
        public void Configure(EntityTypeBuilder<OnboardingTemplateItem> builder)
        {
            builder.Property(i => i.TitleAr).HasMaxLength(OnboardingLengths.Title).IsRequired();
            builder.Property(i => i.TitleEn).HasMaxLength(OnboardingLengths.Title).IsRequired();
            builder.Property(i => i.OwnerKind).HasConversion<string>().HasMaxLength(OnboardingLengths.Enum);
            builder.HasOne(i => i.OwnerUser).WithMany().HasForeignKey(i => i.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(i => i.OwnerRole).WithMany().HasForeignKey(i => i.OwnerRoleId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class OnboardingChecklistConfig : IEntityTypeConfiguration<OnboardingChecklist>
    {
        public void Configure(EntityTypeBuilder<OnboardingChecklist> builder)
        {
            builder.HasIndex(c => c.EmployeeId).IsUnique();
            builder.HasOne(c => c.Employee).WithMany().HasForeignKey(c => c.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class OnboardingItemConfig : IEntityTypeConfiguration<OnboardingItem>
    {
        public void Configure(EntityTypeBuilder<OnboardingItem> builder)
        {
            builder.Property(i => i.TitleAr).HasMaxLength(OnboardingLengths.Title).IsRequired();
            builder.Property(i => i.TitleEn).HasMaxLength(OnboardingLengths.Title).IsRequired();
            builder.Property(i => i.OwnerKind).HasConversion<string>().HasMaxLength(OnboardingLengths.Enum);
            builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(OnboardingLengths.Enum);
            builder.Property(i => i.Notes).HasMaxLength(OnboardingLengths.Notes);
            builder.HasIndex(i => new { i.OwnerUserId, i.Status });
            builder.HasIndex(i => new { i.OwnerRoleId, i.Status });
            builder.HasOne(i => i.Checklist).WithMany(c => c.Items).HasForeignKey(i => i.ChecklistId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(i => i.OwnerUser).WithMany().HasForeignKey(i => i.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(i => i.OwnerRole).WithMany().HasForeignKey(i => i.OwnerRoleId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(i => i.DoneByUser).WithMany().HasForeignKey(i => i.DoneByUserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(i => i.ProofFile).WithMany().HasForeignKey(i => i.ProofFileId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
