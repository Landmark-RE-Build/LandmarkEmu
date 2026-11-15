// The EF Core mapping of the character_npc_flag table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>character_npc_flag</c> table: <see cref="CharacterNpcFlagModel"/>.</summary>
    public class CharacterNpcFlagConfiguration : IEntityTypeConfiguration<CharacterNpcFlagModel>
    {
        public void Configure(EntityTypeBuilder<CharacterNpcFlagModel> entity)
        {
            entity.ToTable("character_npc_flag");
            entity.HasKey(e => new { e.CharacterId, e.NpcId, e.Key }).HasName("PRIMARY");
            entity.Property(e => e.CharacterId).HasColumnName("characterId").HasColumnType("bigint(20) unsigned");
            entity.Property(e => e.NpcId).IsRequired().HasColumnName("npcId").HasColumnType("varchar(64)");
            entity.Property(e => e.Key).IsRequired().HasColumnName("key").HasColumnType("varchar(64)");
            entity.Property(e => e.Value).HasColumnName("value").HasColumnType("int(11)");
        }
    }
}
