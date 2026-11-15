// The EF Core mapping of the world_prop_binding table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.World.Configurations
{
    /// <summary>The <c>world_prop_binding</c> table: <see cref="WorldPropBindingModel"/>.</summary>
    public class WorldPropBindingConfiguration : IEntityTypeConfiguration<WorldPropBindingModel>
    {
        public void Configure(EntityTypeBuilder<WorldPropBindingModel> entity)
        {
            entity.ToTable("world_prop_binding");
            entity.HasKey(e => e.Id).HasName("PRIMARY");
            entity.Property(e => e.Id).HasColumnName("id").HasColumnType("bigint(20) unsigned").ValueGeneratedNever();
            entity.Property(e => e.SourceId).HasColumnName("sourceId").HasColumnType("bigint(20) unsigned");
            entity.Property(e => e.EventId).HasColumnName("eventId").HasColumnType("int(10) unsigned");
            entity.Property(e => e.TargetId).HasColumnName("targetId").HasColumnType("bigint(20) unsigned");
            entity.Property(e => e.ActionId).HasColumnName("actionId").HasColumnType("int(10) unsigned");
        }
    }
}
