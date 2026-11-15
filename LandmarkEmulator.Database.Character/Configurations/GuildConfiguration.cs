// The EF Core mapping of the guild table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>guild</c> table: <see cref="GuildModel"/>.</summary>
    public class GuildConfiguration : IEntityTypeConfiguration<GuildModel>
    {
        public void Configure(EntityTypeBuilder<GuildModel> entity)
        {
            entity.ToTable("guild");

            entity.HasKey(e => e.Id)
                .HasName("PRIMARY");

            entity.HasIndex(e => e.Name)
                .IsUnique()
                .HasDatabaseName("name");

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned")
                .ValueGeneratedNever();

            entity.Property(e => e.Name)
                .IsRequired()
                .HasColumnName("name")
                .HasColumnType("varchar(64)");

            entity.Property(e => e.Motd)
                .IsRequired()
                .HasColumnName("motd")
                .HasColumnType("varchar(512)")
                .HasDefaultValue("");

            entity.Property(e => e.LeaderId)
                .HasColumnName("leaderId")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.CreateTime)
                .HasColumnName("createTime")
                .HasColumnType("datetime");

            entity.Property(e => e.Description)
                .IsRequired()
                .HasColumnName("description")
                .HasColumnType("varchar(1024)")
                .HasDefaultValue("");

            entity.Property(e => e.AppData)
                .IsRequired()
                .HasColumnName("appData")
                .HasColumnType("varchar(2048)")
                .HasDefaultValue("");

            entity.Property(e => e.Ranks)
                .HasColumnName("ranks")
                .HasColumnType("text");

            entity.Property(e => e.Log)
                .HasColumnName("log")
                .HasColumnType("mediumtext");
        }
    }
}
