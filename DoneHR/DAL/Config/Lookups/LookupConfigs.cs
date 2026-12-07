using DAL.Entities.Lookups;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Config.Lookups
{
    public class LookupCategoryConfig : IEntityTypeConfiguration<LookupCategory>
    {
        public void Configure(EntityTypeBuilder<LookupCategory> builder)
        {
            builder.Property(c => c.SystemKey).IsRequired();
            builder.Property(c => c.NameAr).HasMaxLength(200).IsRequired();
            builder.Property(c => c.NameEn).HasMaxLength(200).IsRequired();
            builder.HasIndex(c => c.SystemKey).IsUnique();
        }
    }

    public class LookupConfig : IEntityTypeConfiguration<Lookup>
    {
        public void Configure(EntityTypeBuilder<Lookup> builder)
        {
            builder.Property(l => l.NameAr).HasMaxLength(200).IsRequired();
            builder.Property(l => l.NameEn).HasMaxLength(200).IsRequired();
            builder.Property(l => l.CountryCode).HasMaxLength(2);
            builder.HasIndex(l => l.SystemKey).IsUnique().HasFilter("[SystemKey] IS NOT NULL");
            builder.HasIndex(l => new { l.CategoryId, l.NameAr }).IsUnique();
            builder.HasIndex(l => new { l.CategoryId, l.NameEn }).IsUnique();

            builder.HasOne(l => l.Category).WithMany(c => c.Values).HasForeignKey(l => l.CategoryId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
