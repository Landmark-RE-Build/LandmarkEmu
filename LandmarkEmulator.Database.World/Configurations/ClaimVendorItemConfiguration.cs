// The EF Core mapping of the claim_vendor_item table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.World.Configurations
{
    /// <summary>The <c>claim_vendor_item</c> table: <see cref="ClaimVendorItemModel"/>.</summary>
    public class ClaimVendorItemConfiguration : IEntityTypeConfiguration<ClaimVendorItemModel>
    {
        public void Configure(EntityTypeBuilder<ClaimVendorItemModel> entity)
        {
            entity.ToTable("claim_vendor_item");
            entity.HasKey(e => e.Id).HasName("PRIMARY");
            entity.HasIndex(e => e.VendorId).HasDatabaseName("vendorId");
            entity.Property(e => e.Id).HasColumnName("id").HasColumnType("bigint(20) unsigned").ValueGeneratedNever();
            entity.Property(e => e.VendorId).HasColumnName("vendorId").HasColumnType("bigint(20) unsigned");
            entity.Property(e => e.OwnerGuid).HasColumnName("ownerGuid").HasColumnType("bigint(20) unsigned");
            entity.Property(e => e.ItemDefinitionId).HasColumnName("itemDefinitionId").HasColumnType("int(10) unsigned");
            entity.Property(e => e.Count).HasColumnName("count").HasColumnType("int(10) unsigned");
            entity.Property(e => e.Price).HasColumnName("price").HasColumnType("int(10) unsigned");
            entity.Property(e => e.FeePaid).HasColumnName("feePaid").HasColumnType("int(10) unsigned");
            entity.Property(e => e.ListedAt).HasColumnName("listedAt").HasColumnType("datetime");
        }
    }
}
