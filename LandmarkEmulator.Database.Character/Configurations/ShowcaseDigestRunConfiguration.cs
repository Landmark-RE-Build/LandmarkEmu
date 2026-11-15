// The EF Core mapping of the showcase_digest_run table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>showcase_digest_run</c> table: <see cref="ShowcaseDigestRunModel"/>.</summary>
    public class ShowcaseDigestRunConfiguration : IEntityTypeConfiguration<ShowcaseDigestRunModel>
    {
        public void Configure(EntityTypeBuilder<ShowcaseDigestRunModel> entity)
        {
            entity.ToTable("showcase_digest_run");

            entity.HasKey(e => e.Id)
                .HasName("PRIMARY");

            entity.HasIndex(e => e.Slot)
                .IsUnique()
                .HasDatabaseName("slot");

            entity.Property(e => e.Id)
                .ValueGeneratedOnAdd()
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.Slot)
                .IsRequired()
                .HasColumnName("slot")
                .HasColumnType("varchar(32)");

            entity.Property(e => e.RanAt)
                .HasColumnName("ranAt")
                .HasColumnType("datetime");

            entity.Property(e => e.Mails)
                .HasColumnName("mails")
                .HasColumnType("int(10) unsigned");
        }
    }
}
