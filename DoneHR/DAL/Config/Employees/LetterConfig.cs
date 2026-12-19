using DAL.Entities.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Config.Employees
{
    public static class LetterLengths
    {
        public const int Language = 2;
        public const int Type = 30;
        public const int Body = 20000;
        public const int Recipient = 200;
        public const int Details = 2000;
        public const int Reference = 60;
    }

    public class LetterTemplateConfig : IEntityTypeConfiguration<LetterTemplate>
    {
        public void Configure(EntityTypeBuilder<LetterTemplate> builder)
        {
            builder.Property(t => t.Type).HasConversion<string>().HasMaxLength(LetterLengths.Type);
            builder.Property(t => t.Language).HasMaxLength(LetterLengths.Language).IsRequired();
            builder.Property(t => t.Body).HasMaxLength(LetterLengths.Body).IsRequired();
            builder.HasIndex(t => new { t.Type, t.Language }).IsUnique();
        }
    }

    public class IssuedLetterConfig : IEntityTypeConfiguration<IssuedLetter>
    {
        public void Configure(EntityTypeBuilder<IssuedLetter> builder)
        {
            builder.Property(l => l.Type).HasConversion<string>().HasMaxLength(LetterLengths.Type);
            builder.Property(l => l.Language).HasMaxLength(LetterLengths.Language).IsRequired();
            builder.Property(l => l.Recipient).HasMaxLength(LetterLengths.Recipient);
            builder.Property(l => l.Reference).HasMaxLength(LetterLengths.Reference).IsRequired();
            builder.HasIndex(l => new { l.CompanyId, l.Year, l.Number }).IsUnique();
            builder.HasIndex(l => l.IssueKey).IsUnique();
            builder.HasIndex(l => l.DocumentId).IsUnique();
            builder.HasOne(l => l.Employee).WithMany().HasForeignKey(l => l.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(l => l.Company).WithMany().HasForeignKey(l => l.CompanyId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(l => l.Document).WithMany().HasForeignKey(l => l.DocumentId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
