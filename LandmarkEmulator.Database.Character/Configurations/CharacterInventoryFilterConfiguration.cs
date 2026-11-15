// The EF Core mapping of the character_inventory_filter table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>character_inventory_filter</c> table: <see cref="CharacterInventoryFilterModel"/>.</summary>
    public class CharacterInventoryFilterConfiguration : IEntityTypeConfiguration<CharacterInventoryFilterModel>
    {
        public void Configure(EntityTypeBuilder<CharacterInventoryFilterModel> entity)
        {
            entity.ToTable("character_inventory_filter");
            entity.HasKey(e => new { e.CharacterId, e.FilterId }).HasName("PRIMARY");
            entity.Property(e => e.CharacterId).HasColumnName("characterId").HasColumnType("bigint(20) unsigned");
            entity.Property(e => e.FilterId).HasColumnName("filterId").HasColumnType("int(10) unsigned");
            entity.Property(e => e.Name).IsRequired().HasColumnName("name").HasColumnType("varchar(255)");
            entity.Property(e => e.FilterString).IsRequired().HasColumnName("filterString").HasColumnType("varchar(2048)");
        }
    }
}
