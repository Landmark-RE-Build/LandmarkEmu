// The EF Core mapping of the definition_history table (one configuration class per table: docs/refactor-plan.md, "Database split";
// the world's definition tables: "Static data").

namespace LandmarkEmulator.Database.World.Configurations
{
    /// <summary>The <c>definition_history</c> table: <see cref="DefinitionHistoryModel"/>.</summary>
    public class DefinitionHistoryConfiguration : IEntityTypeConfiguration<DefinitionHistoryModel>
    {
        public void Configure(EntityTypeBuilder<DefinitionHistoryModel> entity)
        {
            entity.ToTable("definition_history");
            entity.HasKey(e => e.Id).HasName("PRIMARY");
            entity.HasIndex(e => new { e.Kind, e.DefKey }).HasDatabaseName("kindKey");
            entity.Property(e => e.Id).ValueGeneratedOnAdd().HasColumnName("id").HasColumnType("bigint(20) unsigned");
            entity.Property(e => e.Kind).IsRequired().HasColumnName("kind").HasColumnType("varchar(64)");
            entity.Property(e => e.DefKey).IsRequired().HasColumnName("defKey").HasColumnType("varchar(191)").HasDefaultValue("");
            entity.Property(e => e.ChangedAt).HasColumnName("changedAt").HasColumnType("datetime");
            entity.Property(e => e.ChangedBy).IsRequired().HasColumnName("changedBy").HasColumnType("varchar(64)").HasDefaultValue("");
            entity.Property(e => e.Action).IsRequired().HasColumnName("action").HasColumnType("varchar(32)").HasDefaultValue("");
            entity.Property(e => e.OldData).HasColumnName("oldData").HasColumnType("longtext");
            entity.Property(e => e.NewData).HasColumnName("newData").HasColumnType("longtext");
        }
    }
}
