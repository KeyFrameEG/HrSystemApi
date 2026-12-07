using DAL.Entities.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Config.Notifications
{
    public class NotificationConfig : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            builder.Property(n => n.Type).HasMaxLength(100).IsRequired();
            builder.Property(n => n.Params).IsRequired();
            builder.Property(n => n.EntityType).HasMaxLength(50);
            builder.HasIndex(n => new { n.UserId, n.IsRead });
            builder.HasOne(n => n.User).WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class NotificationSettingConfig : IEntityTypeConfiguration<NotificationSetting>
    {
        public void Configure(EntityTypeBuilder<NotificationSetting> builder)
        {
            builder.Property(s => s.Group).HasMaxLength(50).IsRequired();
            builder.HasIndex(s => new { s.UserId, s.Group }).IsUnique();
            builder.HasOne(s => s.User).WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
