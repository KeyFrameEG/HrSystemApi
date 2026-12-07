using DAL.Entities.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Config.Settings
{
    public class HrSettingConfig : IEntityTypeConfiguration<HrSetting>
    {
        public void Configure(EntityTypeBuilder<HrSetting> builder)
        {
            builder.Property(s => s.Key).HasMaxLength(100).IsRequired();
            builder.Property(s => s.Value).HasMaxLength(500).IsRequired();
            builder.Property(s => s.Country).HasMaxLength(2);
            builder.HasIndex(s => new { s.Key, s.Country, s.EffectiveFrom });
        }
    }
}
