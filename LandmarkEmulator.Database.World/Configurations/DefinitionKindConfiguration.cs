// The EF Core mapping of the definition_kind table (one configuration class per table: docs/refactor-plan.md, "Database split";
// the world's definition tables: "Static data").

namespace LandmarkEmulator.Database.World.Configurations
{
    /// <summary>The <c>definition_kind</c> table: <see cref="DefinitionKindModel"/>.</summary>
    public class DefinitionKindConfiguration : IEntityTypeConfiguration<DefinitionKindModel>
    {
        public void Configure(EntityTypeBuilder<DefinitionKindModel> entity)
        {
            entity.ToTable("definition_kind");
            entity.HasKey(e => e.Kind).HasName("PRIMARY");
            entity.Property(e => e.Kind).HasColumnName("kind").HasColumnType("varchar(64)");
            entity.Property(e => e.SchemaVersion).HasColumnName("schemaVersion").HasColumnType("int(11)");
            entity.Property(e => e.BaselineVersion).IsRequired().HasColumnName("baselineVersion").HasColumnType("varchar(32)").HasDefaultValue("");
            entity.Property(e => e.BaselineHash).IsRequired().HasColumnName("baselineHash").HasColumnType("char(64)").HasDefaultValue("");
            entity.Property(e => e.Envelope).IsRequired().HasColumnName("envelope").HasColumnType("longtext");
            entity.Property(e => e.SeededAt).HasColumnName("seededAt").HasColumnType("datetime");
            entity.Property(e => e.MergedAt).HasColumnName("mergedAt").HasColumnType("datetime");
            entity.Property(e => e.Editable).HasColumnName("editable").HasColumnType("tinyint(1)").HasDefaultValue(true);
        }
    }
}
