// The EF Core mapping of the gallery_comment table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.World.Configurations
{
    /// <summary>The <c>gallery_comment</c> table: <see cref="GalleryCommentModel"/>.</summary>
    public class GalleryCommentConfiguration : IEntityTypeConfiguration<GalleryCommentModel>
    {
        public void Configure(EntityTypeBuilder<GalleryCommentModel> entity)
        {
            entity.ToTable("gallery_comment");

            entity.HasKey(e => e.Id)
                .HasName("PRIMARY");

            entity.HasIndex(e => e.ClaimId)
                .HasDatabaseName("claimId");

            entity.Property(e => e.Id)
                .ValueGeneratedOnAdd()
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.ClaimId)
                .HasColumnName("claimId")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.AuthorGuid)
                .HasColumnName("authorGuid")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.AuthorName)
                .IsRequired()
                .HasColumnName("authorName")
                .HasColumnType("varchar(64)")
                .HasDefaultValue("");

            entity.Property(e => e.Text)
                .IsRequired()
                .HasColumnName("text")
                .HasColumnType("varchar(512)")
                .HasDefaultValue("");

            entity.Property(e => e.CreatedAt)
                .HasColumnName("createdAt")
                .HasColumnType("datetime");
        }
    }
}
