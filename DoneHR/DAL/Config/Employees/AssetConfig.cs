using DAL.Entities.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DAL.Config.Employees
{
    public static class AssetLengths
    {
        public const int Description = 200;
        public const int SerialNumber = 100;
        public const int Condition = 200;
    }

    public class AssetConfig : IEntityTypeConfiguration<Asset>
    {
        public const string SerialIndex = "IX_Assets_SerialNumber";

        public void Configure(EntityTypeBuilder<Asset> builder)
        {
            builder.Property(a => a.Description).HasMaxLength(AssetLengths.Description).IsRequired();
            builder.Property(a => a.SerialNumber).HasMaxLength(AssetLengths.SerialNumber);
            builder.HasIndex(a => a.SerialNumber).IsUnique().HasFilter("[SerialNumber] IS NOT NULL").HasDatabaseName(SerialIndex);
            builder.HasOne(a => a.AssetType).WithMany().HasForeignKey(a => a.AssetTypeId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class AssetAssignmentConfig : IEntityTypeConfiguration<AssetAssignment>
    {
        public const string OpenIndex = "IX_AssetAssignments_Open";

        public void Configure(EntityTypeBuilder<AssetAssignment> builder)
        {
            builder.Property(a => a.HandedCondition).HasMaxLength(AssetLengths.Condition);
            builder.Property(a => a.ReturnedCondition).HasMaxLength(AssetLengths.Condition);
            builder.HasIndex(a => a.AssetId).IsUnique().HasFilter("[ReturnedOn] IS NULL").HasDatabaseName(OpenIndex);
            builder.HasIndex(a => new { a.EmployeeId, a.ReturnedOn });
            builder.HasOne(a => a.Asset).WithMany().HasForeignKey(a => a.AssetId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(a => a.Employee).WithMany().HasForeignKey(a => a.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(a => a.HandProofFile).WithMany().HasForeignKey(a => a.HandProofFileId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(a => a.ReturnProofFile).WithMany().HasForeignKey(a => a.ReturnProofFileId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
