// The EF Core mapping of the zone_server table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Auth.Configurations
{
    /// <summary>The <c>zone_server</c> table: <see cref="ZoneServerModel"/>.</summary>
    public class ZoneServerConfiguration : IEntityTypeConfiguration<ZoneServerModel>
    {
        public void Configure(EntityTypeBuilder<ZoneServerModel> entity)
        {
            entity.ToTable("zone_server");

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned")
                .ValueGeneratedOnAdd();

            entity.Property(e => e.NameId)
                .IsRequired()
                .HasColumnName("nameId")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(62147);

            entity.Property(e => e.Host)
                .IsRequired()
                .HasColumnName("host")
                .HasColumnType("varchar(64)")
                .HasDefaultValue("127.0.0.1");

            entity.Property(e => e.Port)
                .IsRequired()
                .HasColumnName("port")
                .HasColumnType("smallint(5) unsigned")
                .HasDefaultValue(19000);

            entity.Property(e => e.Flags)
                .HasColumnName("flags")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.Heartbeat)
                .HasColumnName("heartbeat")
                .HasColumnType("datetime");

            entity.Property(e => e.PlayersOnline)
                .HasColumnName("playersOnline")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0u);

            entity.Property(e => e.MaxPlayers)
                .HasColumnName("maxPlayers")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0u);

            entity.HasData(new ZoneServerModel
            {
                Id     = 1,
                NameId = 62147,
                Host   = "127.0.0.1",
                Port   = 19000,
                Flags  = 1
            });
        }
    }
}
