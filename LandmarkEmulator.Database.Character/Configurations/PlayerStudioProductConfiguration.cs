// The EF Core mapping of the player_studio_product table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>player_studio_product</c> table: <see cref="PlayerStudioProductModel"/>.</summary>
    public class PlayerStudioProductConfiguration : IEntityTypeConfiguration<PlayerStudioProductModel>
    {
        public void Configure(EntityTypeBuilder<PlayerStudioProductModel> entity)
        {
            entity.ToTable("player_studio_product");

            entity.HasKey(e => e.Id)
                .HasName("PRIMARY");

            entity.HasIndex(e => e.OwnerGuid)
                .HasDatabaseName("ownerGuid");

            entity.HasIndex(e => e.TemplateId)
                .HasDatabaseName("templateId");

            entity.Property(e => e.Id)
                .ValueGeneratedOnAdd()
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.OwnerGuid)
                .HasColumnName("ownerGuid")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.TemplateId)
                .HasColumnName("templateId")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.Name)
                .IsRequired()
                .HasColumnName("name")
                .HasColumnType("varchar(128)")
                .HasDefaultValue("");

            entity.Property(e => e.Description)
                .IsRequired()
                .HasColumnName("description")
                .HasColumnType("varchar(1024)")
                .HasDefaultValue("");

            entity.Property(e => e.Headline)
                .IsRequired()
                .HasColumnName("headline")
                .HasColumnType("varchar(256)")
                .HasDefaultValue("");

            entity.Property(e => e.Tags)
                .IsRequired()
                .HasColumnName("tags")
                .HasColumnType("varchar(512)")
                .HasDefaultValue("");

            entity.Property(e => e.Price)
                .HasColumnName("price")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.Status)
                .HasColumnName("status")
                .HasColumnType("tinyint(3) unsigned");

            entity.Property(e => e.ItemType)
                .HasColumnName("itemType")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(2u);

            entity.Property(e => e.Approvals)
                .HasColumnName("approvals")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.Rejections)
                .HasColumnName("rejections")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.CreatedAt)
                .HasColumnName("createdAt")
                .HasColumnType("datetime");

            entity.Property(e => e.ListedAt)
                .HasColumnName("listedAt")
                .HasColumnType("datetime");

            // Decision D1 (migration ProductWorldId): the world of a gallery listing; the filter is CharacterContext's.
            entity.Property(e => e.WorldId)
                .HasColumnName("worldId")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0u);
        }
    }
}
