// The EF Core mapping of the character_ignore table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>character_ignore</c> table: <see cref="CharacterIgnoreModel"/>.</summary>
    public class CharacterIgnoreConfiguration : IEntityTypeConfiguration<CharacterIgnoreModel>
    {
        public void Configure(EntityTypeBuilder<CharacterIgnoreModel> entity)
        {
            entity.ToTable("character_ignore");

            entity.HasKey(e => new { e.CharacterId, e.IgnoredId })
                .HasName("PRIMARY");

            entity.Property(e => e.CharacterId)
                .HasColumnName("characterId")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.IgnoredId)
                .HasColumnName("ignoredId")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.Name)
                .IsRequired()
                .HasColumnName("name")
                .HasColumnType("varchar(64)")
                .HasDefaultValue("");
        }
    }
}
