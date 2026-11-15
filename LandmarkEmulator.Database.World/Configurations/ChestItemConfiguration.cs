// The EF Core mapping of the chest_item table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.World.Configurations
{
    /// <summary>The <c>chest_item</c> table: <see cref="ChestItemModel"/>.</summary>
    public class ChestItemConfiguration : IEntityTypeConfiguration<ChestItemModel>
    {
        public void Configure(EntityTypeBuilder<ChestItemModel> entity)
        {
            entity.ToTable("chest_item");

            entity.HasKey(e => e.Id)
                .HasName("PRIMARY");

            entity.HasIndex(e => e.ChestGuid)
                .HasDatabaseName("chestGuid");

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned")
                .ValueGeneratedNever();

            entity.Property(e => e.ChestGuid)
                .HasColumnName("chestGuid")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.ItemDefinitionId)
                .HasColumnName("itemDefinitionId")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.Count)
                .HasColumnName("count")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.Slot)
                .HasColumnName("slot")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.Wear)
                .HasColumnName("wear")
                .HasColumnType("float")
                .HasDefaultValue(0f);

            entity.Property(e => e.DepositorGuid)
                .HasColumnName("depositorGuid")
                .HasColumnType("bigint(20) unsigned")
                .HasDefaultValue(0ul);

            entity.Property(e => e.AutoResupply)
                .HasColumnName("autoResupply")
                .HasColumnType("tinyint(1)")
                .HasDefaultValue(false);
        }
    }
}
