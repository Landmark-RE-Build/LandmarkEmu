// The EF Core mapping of the character table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>character</c> table: <see cref="CharacterModel"/>.</summary>
    public class CharacterConfiguration : IEntityTypeConfiguration<CharacterModel>
    {
        public void Configure(EntityTypeBuilder<CharacterModel> entity)
        {
            entity.ToTable("character");

            entity.HasIndex(e => e.AccountId)
                .HasDatabaseName("accountId");

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.AccountId)
                .HasColumnName("accountId")
                .HasColumnType("bigint(20) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.CreateTime)
                .HasColumnName("createTime")
                .HasColumnType("datetime")
                .HasDefaultValueSql("current_timestamp()");

            entity.Property(e => e.DeleteTime)
                .HasColumnName("deleteTime")
                .HasColumnType("datetime")
                .HasDefaultValue(null);

            entity.Property(e => e.Gender)
                .HasColumnName("gender")
                .HasColumnType("tinyint(3) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.LastOnline)
                .HasColumnName("lastOnline")
                .HasColumnType("datetime");

            entity.Property(e => e.LastServerId)
                .HasColumnName("lastServerId")
                .HasColumnType("bigint(20) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.ZoneId)
                .HasColumnName("zoneId")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(406u);

            entity.Property(e => e.LoginCount)
                .HasColumnName("loginCount")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0u);

            entity.Property(e => e.PlayedMinutes)
                .HasColumnName("playedMinutes")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0u);

            entity.Property(e => e.Bio)
                .IsRequired()
                .HasColumnName("bio")
                .HasColumnType("varchar(512)")
                .HasDefaultValue("");

            entity.Property(e => e.ChatBubbleForeground)
                .HasColumnName("chatBubbleFg")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0xFFFFFFu);

            entity.Property(e => e.ChatBubbleBackground)
                .HasColumnName("chatBubbleBg")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0xD4E2F0u);

            entity.Property(e => e.ChatBubbleSize)
                .HasColumnName("chatBubbleSize")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(1u);

            entity.Property(e => e.PositionX)
                .HasColumnName("positionX")
                .HasColumnType("float")
                .HasDefaultValue(0f);

            entity.Property(e => e.PositionY)
                .HasColumnName("positionY")
                .HasColumnType("float")
                .HasDefaultValue(0f);

            entity.Property(e => e.PositionZ)
                .HasColumnName("positionZ")
                .HasColumnType("float")
                .HasDefaultValue(0f);

            entity.Property(e => e.RotationX)
                .HasColumnName("rotationX")
                .HasColumnType("float")
                .HasDefaultValue(0f);

            entity.Property(e => e.RotationY)
                .HasColumnName("rotationY")
                .HasColumnType("float")
                .HasDefaultValue(0f);

            entity.Property(e => e.RotationZ)
                .HasColumnName("rotationZ")
                .HasColumnType("float")
                .HasDefaultValue(0f);

            entity.Property(e => e.RotationW)
                .HasColumnName("rotationW")
                .HasColumnType("float")
                .HasDefaultValue(0f);

            entity.Property(e => e.Name)
                .HasColumnName("name")
                .HasColumnType("varchar(50)")
                .HasDefaultValue("");

            entity.Property(e => e.OriginalName)
                .HasColumnName("originalName")
                .HasColumnType("varchar(50)")
                .HasDefaultValue(null);

            entity.Property(e => e.ProfileTypeId)
                .HasColumnName("profileTypeId")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.Race)
                .HasColumnName("race")
                .HasColumnType("tinyint(3) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.SkinTint)
                .HasColumnName("skinTint")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0);
        }
    }
}
