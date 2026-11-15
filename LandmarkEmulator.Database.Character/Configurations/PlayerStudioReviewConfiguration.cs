// The EF Core mapping of the player_studio_review table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>player_studio_review</c> table: <see cref="PlayerStudioReviewModel"/>.</summary>
    public class PlayerStudioReviewConfiguration : IEntityTypeConfiguration<PlayerStudioReviewModel>
    {
        public void Configure(EntityTypeBuilder<PlayerStudioReviewModel> entity)
        {
            entity.ToTable("player_studio_review");

            entity.HasKey(e => e.Id)
                .HasName("PRIMARY");

            entity.HasIndex(e => new { e.ProductId, e.ReviewerGuid })
                .IsUnique()
                .HasDatabaseName("productReviewer");

            entity.Property(e => e.Id)
                .ValueGeneratedOnAdd()
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.ProductId)
                .HasColumnName("productId")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.ReviewerGuid)
                .HasColumnName("reviewerGuid")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.Verdict)
                .HasColumnName("verdict")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.CreatedAt)
                .HasColumnName("createdAt")
                .HasColumnType("datetime");
        }
    }
}
