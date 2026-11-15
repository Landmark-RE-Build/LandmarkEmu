// The EF Core mapping of the character_objective table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>character_objective</c> table: <see cref="CharacterObjectiveModel"/>.</summary>
    public class CharacterObjectiveConfiguration : IEntityTypeConfiguration<CharacterObjectiveModel>
    {
        public void Configure(EntityTypeBuilder<CharacterObjectiveModel> entity)
        {
            entity.ToTable("character_objective");

            entity.HasKey(e => new { e.CharacterId, e.ObjectiveId })
                .HasName("PRIMARY");

            entity.Property(e => e.CharacterId)
                .HasColumnName("characterId")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.ObjectiveId)
                .HasColumnName("objectiveId")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.AchievementId)
                .HasColumnName("achievementId")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.State)
                .HasColumnName("state")
                .HasColumnType("tinyint(3) unsigned");

            entity.Property(e => e.Current)
                .HasColumnName("current")
                .HasColumnType("int(10) unsigned");
        }
    }
}
