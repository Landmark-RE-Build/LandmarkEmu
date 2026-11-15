// The EF Core mapping of the showcase_follow table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>showcase_follow</c> table: <see cref="ShowcaseFollowModel"/>.</summary>
    public class ShowcaseFollowConfiguration : IEntityTypeConfiguration<ShowcaseFollowModel>
    {
        public void Configure(EntityTypeBuilder<ShowcaseFollowModel> entity)
        {
            entity.ToTable("showcase_follow");

            entity.HasKey(e => e.Id)
                .HasName("PRIMARY");

            entity.HasIndex(e => new { e.FollowerGuid, e.CreatorGuid, e.Tags })
                .IsUnique()
                .HasDatabaseName("follow");

            entity.Property(e => e.Id)
                .ValueGeneratedOnAdd()
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.FollowerGuid)
                .HasColumnName("followerGuid")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.CreatorGuid)
                .HasColumnName("creatorGuid")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.CreatorName)
                .IsRequired()
                .HasColumnName("creatorName")
                .HasColumnType("varchar(64)")
                .HasDefaultValue("");

            entity.Property(e => e.Tags)
                .IsRequired()
                .HasColumnName("tags")
                .HasColumnType("varchar(160)")
                .HasDefaultValue("");

            entity.Property(e => e.FollowedAt)
                .HasColumnName("followedAt")
                .HasColumnType("datetime");
        }
    }
}
