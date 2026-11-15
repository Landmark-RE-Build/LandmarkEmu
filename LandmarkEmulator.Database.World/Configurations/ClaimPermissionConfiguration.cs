// The EF Core mapping of the claim_permission table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.World.Configurations
{
    /// <summary>The <c>claim_permission</c> table: <see cref="ClaimPermissionModel"/>.</summary>
    public class ClaimPermissionConfiguration : IEntityTypeConfiguration<ClaimPermissionModel>
    {
        public void Configure(EntityTypeBuilder<ClaimPermissionModel> entity)
        {
            entity.ToTable("claim_permission");

            entity.HasKey(e => new { e.ClaimId, e.CharacterId })
                .HasName("PRIMARY");

            entity.Property(e => e.ClaimId)
                .HasColumnName("claimId")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.CharacterId)
                .HasColumnName("characterId")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.Mask)
                .HasColumnName("mask")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0u);
        }
    }
}
