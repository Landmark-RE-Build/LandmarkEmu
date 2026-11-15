// The EF Core mapping of the world_prop table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.World.Configurations
{
    /// <summary>The <c>world_prop</c> table: <see cref="WorldPropModel"/>.</summary>
    public class WorldPropConfiguration : IEntityTypeConfiguration<WorldPropModel>
    {
        public void Configure(EntityTypeBuilder<WorldPropModel> entity)
        {
            entity.ToTable("world_prop");

            entity.HasKey(e => e.Id)
                .HasName("PRIMARY");

            entity.HasIndex(e => e.OwnerGuid)
                .HasDatabaseName("ownerGuid");

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned")
                .ValueGeneratedNever();

            entity.Property(e => e.PropId)
                .HasColumnName("propId")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.ModelId)
                .HasColumnName("modelId")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.NameId)
                .HasColumnName("nameId")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.OwnerGuid)
                .HasColumnName("ownerGuid")
                .HasColumnType("bigint(20) unsigned")
                .HasDefaultValue(0);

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
                .HasDefaultValue(1f);

            entity.Property(e => e.Scale)
                .HasColumnName("scale")
                .HasColumnType("float")
                .HasDefaultValue(1f);

            entity.Property(e => e.ZoneId)
                .HasColumnName("zoneId")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(406u);

            entity.Property(e => e.TintAlias)
                .IsRequired()
                .HasColumnName("tintAlias")
                .HasColumnType("varchar(64)")
                .HasDefaultValue("");

            entity.Property(e => e.CustomName)
                .IsRequired()
                .HasColumnName("customName")
                .HasColumnType("varchar(128)")
                .HasDefaultValue("");

            entity.Property(e => e.Text)
                .IsRequired()
                .HasColumnName("text")
                .HasColumnType("varchar(1024)")
                .HasDefaultValue("");

            entity.Property(e => e.Disabled)
                .HasColumnName("disabled")
                .HasColumnType("tinyint(1)")
                .HasDefaultValue(false);

            entity.Property(e => e.PackGroup)
                .HasColumnName("packGroup")
                .HasColumnType("bigint(20) unsigned")
                .HasDefaultValue(0ul);

            entity.Property(e => e.PackSpawner)
                .HasColumnName("packSpawner")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0u);

            entity.Property(e => e.PaidByItem)
                .HasColumnName("paidByItem")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0u);

            entity.Property(e => e.PaidByItemGuid)
                .HasColumnName("paidByItemGuid")
                .HasColumnType("bigint(20) unsigned")
                .HasDefaultValue(0ul);
        }
    }
}
