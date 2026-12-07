using DAL.Entities.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Config.Files
{
    public class StoredFileConfig : IEntityTypeConfiguration<StoredFile>
    {
        public void Configure(EntityTypeBuilder<StoredFile> builder)
        {
            builder.Property(f => f.Area).HasMaxLength(50).IsRequired();
            builder.Property(f => f.StoredName).HasMaxLength(100).IsRequired();
            builder.Property(f => f.Folder).HasMaxLength(300).IsRequired();
            builder.Property(f => f.OriginalName).HasMaxLength(255).IsRequired();
            builder.Property(f => f.ContentType).HasMaxLength(100).IsRequired();
            builder.HasIndex(f => f.StoredName).IsUnique();
            builder.HasIndex(f => new { f.Area, f.OwnerId });
        }
    }
}
