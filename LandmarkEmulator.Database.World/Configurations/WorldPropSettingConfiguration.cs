// The EF Core mapping of the world_prop_setting table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.World.Configurations
{
    /// <summary>The <c>world_prop_setting</c> table: <see cref="WorldPropSettingModel"/>.</summary>
    public class WorldPropSettingConfiguration : IEntityTypeConfiguration<WorldPropSettingModel>
    {
        public void Configure(EntityTypeBuilder<WorldPropSettingModel> entity)
        {
            entity.ToTable("world_prop_setting");
            entity.HasKey(e => new { e.PropId, e.Key }).HasName("PRIMARY");
            entity.Property(e => e.PropId).HasColumnName("propId").HasColumnType("bigint(20) unsigned");
            entity.Property(e => e.Key).HasColumnName("key").HasColumnType("varchar(64)");
            entity.Property(e => e.Value).HasColumnName("value").HasColumnType("float");
        }
    }
}
