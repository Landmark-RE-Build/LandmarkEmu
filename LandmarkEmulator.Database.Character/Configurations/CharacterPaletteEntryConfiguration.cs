// The EF Core mapping of the character_palette_entry table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>character_palette_entry</c> table: <see cref="CharacterPaletteEntryModel"/>.</summary>
    public class CharacterPaletteEntryConfiguration : IEntityTypeConfiguration<CharacterPaletteEntryModel>
    {
        public void Configure(EntityTypeBuilder<CharacterPaletteEntryModel> entity)
        {
            entity.ToTable("character_palette_entry");
            entity.HasKey(e => new { e.CharacterId, e.Slot }).HasName("PRIMARY");
            entity.Property(e => e.CharacterId).HasColumnName("characterId").HasColumnType("bigint(20) unsigned");
            entity.Property(e => e.Slot).HasColumnName("slot").HasColumnType("int(10) unsigned");
            entity.Property(e => e.Type).HasColumnName("type").HasColumnType("int(10) unsigned");
            entity.Property(e => e.Value).HasColumnName("value").HasColumnType("bigint(20) unsigned");
        }
    }
}
