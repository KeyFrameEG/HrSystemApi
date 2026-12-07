using DAL.Entities.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Config.Audit
{
    public class AuditLogConfig : IEntityTypeConfiguration<AuditLog>
    {
        public void Configure(EntityTypeBuilder<AuditLog> builder)
        {
            builder.Property(a => a.EntityType).HasMaxLength(100).IsRequired();
            builder.Property(a => a.EntityId).HasMaxLength(450).IsRequired();
            builder.Property(a => a.Action).HasMaxLength(20).IsRequired();
            builder.Property(a => a.Changes).IsRequired();
            builder.HasIndex(a => new { a.EntityType, a.EntityId });
            builder.HasIndex(a => a.CreatedBy);
            builder.HasIndex(a => a.CreatedAt);
        }
    }

    public class SensitiveViewLogConfig : IEntityTypeConfiguration<SensitiveViewLog>
    {
        public void Configure(EntityTypeBuilder<SensitiveViewLog> builder)
        {
            builder.Property(v => v.FieldGroup).HasMaxLength(50).IsRequired();
            builder.Property(v => v.Endpoint).HasMaxLength(300).IsRequired();
            builder.HasIndex(v => v.EmployeeId);
            builder.HasIndex(v => v.CreatedBy);
            builder.HasIndex(v => v.CreatedAt);
        }
    }
}
