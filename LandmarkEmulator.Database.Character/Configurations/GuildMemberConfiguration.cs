// The EF Core mapping of the guild_member table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>guild_member</c> table: <see cref="GuildMemberModel"/>.</summary>
    public class GuildMemberConfiguration : IEntityTypeConfiguration<GuildMemberModel>
    {
        public void Configure(EntityTypeBuilder<GuildMemberModel> entity)
        {
            entity.ToTable("guild_member");

            entity.HasKey(e => e.CharacterId)
                .HasName("PRIMARY");

            entity.HasIndex(e => e.GuildId)
                .HasDatabaseName("guildId");

            entity.Property(e => e.CharacterId)
                .HasColumnName("characterId")
                .HasColumnType("bigint(20) unsigned")
                .ValueGeneratedNever();

            entity.Property(e => e.GuildId)
                .HasColumnName("guildId")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.RankId)
                .HasColumnName("rankId")
                .HasColumnType("int(10) unsigned");
        }
    }
}
