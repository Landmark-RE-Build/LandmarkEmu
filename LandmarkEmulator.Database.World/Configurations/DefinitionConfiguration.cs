// The EF Core mapping of the definition table (one configuration class per table: docs/refactor-plan.md, "Database split";
// the world's definition tables: "Static data").

namespace LandmarkEmulator.Database.World.Configurations
{
    /// <summary>The <c>definition</c> table: <see cref="DefinitionModel"/>.</summary>
    public class DefinitionConfiguration : IEntityTypeConfiguration<DefinitionModel>
    {
        public void Configure(EntityTypeBuilder<DefinitionModel> entity)
        {
            entity.ToTable("definition");
            entity.HasKey(e => new { e.Kind, e.DefKey }).HasName("PRIMARY");
            entity.HasIndex(e => new { e.Kind, e.SortOrder }).HasDatabaseName("kindOrder");
            entity.Property(e => e.Kind).HasColumnName("kind").HasColumnType("varchar(64)");
            // 191 characters: the longest utf8mb4 key an index takes.
            entity.Property(e => e.DefKey).HasColumnName("defKey").HasColumnType("varchar(191)");
            entity.Property(e => e.SortOrder).HasColumnName("sortOrder").HasColumnType("int(11)");
            entity.Property(e => e.Baseline).HasColumnName("baseline").HasColumnType("longtext");
            entity.Property(e => e.BaselineHash).HasColumnName("baselineHash").HasColumnType("char(64)");
            entity.Property(e => e.Patch).HasColumnName("patch").HasColumnType("longtext");
            entity.Property(e => e.State).IsRequired().HasColumnName("state").HasColumnType("varchar(16)").HasDefaultValue(DefinitionRowState.Baseline);
            entity.Property(e => e.Conflict).HasColumnName("conflict").HasColumnType("tinyint(1)").HasDefaultValue(false);
            entity.Property(e => e.SchemaVersion).HasColumnName("schemaVersion").HasColumnType("int(11)");
            entity.Property(e => e.UpdatedBy).IsRequired().HasColumnName("updatedBy").HasColumnType("varchar(64)").HasDefaultValue("");
            entity.Property(e => e.UpdatedAt).HasColumnName("updatedAt").HasColumnType("datetime");
        }
    }
}
