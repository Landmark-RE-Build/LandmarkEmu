// The EF Core mapping of the character_unlock table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>character_unlock</c> table: <see cref="CharacterUnlockModel"/>.</summary>
    public class CharacterUnlockConfiguration : IEntityTypeConfiguration<CharacterUnlockModel>
    {
        public void Configure(EntityTypeBuilder<CharacterUnlockModel> entity)
        {
            entity.ToTable("character_unlock");
            entity.HasKey(e => new { e.CharacterId, e.Kind, e.Value }).HasName("PRIMARY");
            entity.Property(e => e.CharacterId).HasColumnName("characterId").HasColumnType("bigint(20) unsigned");
            entity.Property(e => e.Kind).HasColumnName("kind").HasColumnType("int(10) unsigned");
            entity.Property(e => e.Value).HasColumnName("value").HasColumnType("int(10) unsigned");
        }
    }
}
