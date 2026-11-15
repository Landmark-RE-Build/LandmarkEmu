// The EF Core mapping of the character_preference table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>character_preference</c> table: <see cref="CharacterPreferenceModel"/>.</summary>
    public class CharacterPreferenceConfiguration : IEntityTypeConfiguration<CharacterPreferenceModel>
    {
        public void Configure(EntityTypeBuilder<CharacterPreferenceModel> entity)
        {
            entity.ToTable("character_preference");
            entity.HasKey(e => new { e.CharacterId, e.Kind }).HasName("PRIMARY");
            entity.Property(e => e.CharacterId).HasColumnName("characterId").HasColumnType("bigint(20) unsigned");
            entity.Property(e => e.Kind).HasColumnName("kind").HasColumnType("int(10) unsigned");
            entity.Property(e => e.Xml).IsRequired().HasColumnName("xml").HasColumnType("blob");
            entity.Property(e => e.UpdatedAt).HasColumnName("updatedAt").HasColumnType("datetime");
        }
    }
}
