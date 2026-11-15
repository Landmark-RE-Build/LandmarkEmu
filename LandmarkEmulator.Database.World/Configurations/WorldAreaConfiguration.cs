// The EF Core mapping of the world_area table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.World.Configurations
{
    /// <summary>The <c>world_area</c> table: <see cref="WorldAreaModel"/>.</summary>
    public class WorldAreaConfiguration : IEntityTypeConfiguration<WorldAreaModel>
    {
        public void Configure(EntityTypeBuilder<WorldAreaModel> entity)
        {
            entity.ToTable("world_area");
            entity.HasKey(e => e.Id).HasName("PRIMARY");
            entity.Property(e => e.Id).HasColumnName("id").HasColumnType("bigint(20) unsigned").ValueGeneratedNever();
            entity.Property(e => e.ZoneId).HasColumnName("zoneId").HasColumnType("int(10) unsigned");
            entity.Property(e => e.OwnerId).HasColumnName("ownerId").HasColumnType("bigint(20) unsigned");
            entity.Property(e => e.PropId).HasColumnName("propId").HasColumnType("bigint(20) unsigned");
            entity.Property(e => e.Data).IsRequired().HasColumnName("data").HasColumnType("blob");
        }
    }
}
