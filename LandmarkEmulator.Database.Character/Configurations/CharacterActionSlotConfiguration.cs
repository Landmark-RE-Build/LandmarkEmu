// The EF Core mapping of the character_action_slot table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>character_action_slot</c> table: <see cref="CharacterActionSlotModel"/>.</summary>
    public class CharacterActionSlotConfiguration : IEntityTypeConfiguration<CharacterActionSlotModel>
    {
        public void Configure(EntityTypeBuilder<CharacterActionSlotModel> entity)
        {
            entity.ToTable("character_action_slot");

            entity.HasKey(e => new { e.CharacterId, e.BarId, e.SlotId })
                .HasName("PRIMARY");

            entity.Property(e => e.CharacterId)
                .HasColumnName("characterId")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.BarId)
                .HasColumnName("barId")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.SlotId)
                .HasColumnName("slotId")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.Type)
                .HasColumnName("type")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0u);

            entity.Property(e => e.Value)
                .HasColumnName("value")
                .HasColumnType("bigint(20) unsigned")
                .HasDefaultValue(0ul);
        }
    }
}
