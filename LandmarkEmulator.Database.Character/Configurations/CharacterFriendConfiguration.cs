// The EF Core mapping of the character_friend table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>character_friend</c> table: <see cref="CharacterFriendModel"/>.</summary>
    public class CharacterFriendConfiguration : IEntityTypeConfiguration<CharacterFriendModel>
    {
        public void Configure(EntityTypeBuilder<CharacterFriendModel> entity)
        {
            entity.ToTable("character_friend");

            entity.HasKey(e => new { e.CharacterId, e.FriendId })
                .HasName("PRIMARY");

            entity.HasIndex(e => e.FriendId)
                .HasDatabaseName("friendId");

            entity.Property(e => e.CharacterId)
                .HasColumnName("characterId")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.FriendId)
                .HasColumnName("friendId")
                .HasColumnType("bigint(20) unsigned");
        }
    }
}
