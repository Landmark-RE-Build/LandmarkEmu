// The EF Core mapping of the template table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>template</c> table: <see cref="TemplateModel"/>.</summary>
    public class TemplateConfiguration : IEntityTypeConfiguration<TemplateModel>
    {
        public void Configure(EntityTypeBuilder<TemplateModel> entity)
        {
            entity.ToTable("template");

            entity.HasKey(e => e.Id)
                .HasName("PRIMARY");

            entity.HasIndex(e => e.OwnerGuid)
                .HasDatabaseName("ownerGuid");

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned")
                .ValueGeneratedOnAdd();

            entity.Property(e => e.AuthorName)
                .IsRequired()
                .HasColumnName("authorName")
                .HasColumnType("varchar(64)")
                .HasDefaultValue("");

            entity.Property(e => e.Name)
                .IsRequired()
                .HasColumnName("name")
                .HasColumnType("varchar(128)")
                .HasDefaultValue("");

            entity.Property(e => e.Tags)
                .IsRequired()
                .HasColumnName("tags")
                .HasColumnType("varchar(512)")
                .HasDefaultValue("");

            entity.Property(e => e.SizeX)
                .HasColumnName("sizeX")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.SizeY)
                .HasColumnName("sizeY")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.SizeZ)
                .HasColumnName("sizeZ")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.Materials)
                .IsRequired()
                .HasColumnName("materials")
                .HasColumnType("varchar(1024)")
                .HasDefaultValue("");

            entity.Property(e => e.Blocks)
                .IsRequired()
                .HasColumnName("blocks")
                .HasColumnType("longblob");

            entity.Property(e => e.CreatedAt)
                .HasColumnName("createdAt")
                .HasColumnType("datetime");

            entity.Property(e => e.OwnerGuid)
                .HasColumnName("ownerGuid")
                .HasColumnType("bigint(20) unsigned");
        }
    }
}
