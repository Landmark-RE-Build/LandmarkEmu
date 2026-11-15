// The EF Core mapping of the claim table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.World.Configurations
{
    /// <summary>The <c>claim</c> table: <see cref="ClaimModel"/>.</summary>
    public class ClaimConfiguration : IEntityTypeConfiguration<ClaimModel>
    {
        public void Configure(EntityTypeBuilder<ClaimModel> entity)
        {
            entity.ToTable("claim");

            entity.HasKey(e => e.Id)
                .HasName("PRIMARY");

            entity.HasIndex(e => e.OwnerGuid)
                .HasDatabaseName("ownerGuid");

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned")
                .ValueGeneratedNever();

            entity.Property(e => e.OwnerGuid)
                .HasColumnName("ownerGuid")
                .HasColumnType("bigint(20) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.Name)
                .HasColumnName("name")
                .HasColumnType("varchar(64)")
                .HasDefaultValue("");

            entity.Property(e => e.MinX)
                .HasColumnName("minX")
                .HasColumnType("double")
                .HasDefaultValue(0d);

            entity.Property(e => e.MinY)
                .HasColumnName("minY")
                .HasColumnType("double")
                .HasDefaultValue(0d);

            entity.Property(e => e.MinZ)
                .HasColumnName("minZ")
                .HasColumnType("double")
                .HasDefaultValue(0d);

            entity.Property(e => e.MaxX)
                .HasColumnName("maxX")
                .HasColumnType("double")
                .HasDefaultValue(0d);

            entity.Property(e => e.MaxY)
                .HasColumnName("maxY")
                .HasColumnType("double")
                .HasDefaultValue(0d);

            entity.Property(e => e.MaxZ)
                .HasColumnName("maxZ")
                .HasColumnType("double")
                .HasDefaultValue(0d);

            entity.Property(e => e.DefaultPermissions)
                .HasColumnName("defaultPermissions")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0u);

            entity.Property(e => e.GroupPermissions)
                .HasColumnName("groupPermissions")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0u);

            entity.Property(e => e.GuildPermissions)
                .HasColumnName("guildPermissions")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0u);

            entity.Property(e => e.ZoneId)
                .HasColumnName("zoneId")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(406u);

            entity.Property(e => e.TimeHour)
                .HasColumnName("timeHour")
                .HasColumnType("int(11)")
                .HasDefaultValue(-1);

            entity.Property(e => e.TimeRate)
                .HasColumnName("timeRate")
                .HasColumnType("float")
                .HasDefaultValue(1f);

            entity.Property(e => e.VisitorTimeHour)
                .HasColumnName("visitorTimeHour")
                .HasColumnType("int(11)")
                .HasDefaultValue(-1);

            entity.Property(e => e.VisitorTimeRate)
                .HasColumnName("visitorTimeRate")
                .HasColumnType("float")
                .HasDefaultValue(1f);

            entity.Property(e => e.Description)
                .IsRequired()
                .HasColumnName("description")
                .HasColumnType("varchar(512)")
                .HasDefaultValue("");

            entity.Property(e => e.Tags)
                .IsRequired()
                .HasColumnName("tags")
                .HasColumnType("varchar(512)")
                .HasDefaultValue("");

            entity.Property(e => e.PlayMode)
                .HasColumnName("playMode")
                .HasColumnType("tinyint(1)")
                .HasDefaultValue(false);

            entity.Property(e => e.AdventureFlags)
                .HasColumnName("adventureFlags")
                .HasColumnType("bigint(20) unsigned")
                .HasDefaultValue(0ul);

            entity.Property(e => e.Inventory)
                .IsRequired()
                .HasColumnName("inventory")
                .HasColumnType("varchar(4096)")
                .HasDefaultValue("");
        }
    }
}
