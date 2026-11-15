// The EF Core mapping of the site_template_instance table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.World.Configurations
{
    /// <summary>The <c>site_template_instance</c> table: <see cref="SiteTemplateInstanceModel"/>.</summary>
    public class SiteTemplateInstanceConfiguration : IEntityTypeConfiguration<SiteTemplateInstanceModel>
    {
        public void Configure(EntityTypeBuilder<SiteTemplateInstanceModel> entity)
        {
            entity.ToTable("site_template_instance");

            entity.HasKey(e => e.Id)
                .HasName("PRIMARY");

            entity.HasIndex(e => new { e.ZoneId, e.SiteGuid })
                .HasDatabaseName("site");

            entity.Property(e => e.Id)
                .ValueGeneratedOnAdd()
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.ZoneId)
                .HasColumnName("zoneId")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.SiteGuid)
                .HasColumnName("siteGuid")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.TemplateGuid)
                .HasColumnName("templateGuid")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.PlacedBy)
                .HasColumnName("placedBy")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.MinX).HasColumnName("minX").HasColumnType("double");
            entity.Property(e => e.MinY).HasColumnName("minY").HasColumnType("double");
            entity.Property(e => e.MinZ).HasColumnName("minZ").HasColumnType("double");
            entity.Property(e => e.MaxX).HasColumnName("maxX").HasColumnType("double");
            entity.Property(e => e.MaxY).HasColumnName("maxY").HasColumnType("double");
            entity.Property(e => e.MaxZ).HasColumnName("maxZ").HasColumnType("double");

            entity.Property(e => e.PlacedAt)
                .HasColumnName("placedAt")
                .HasColumnType("datetime");
        }
    }
}
