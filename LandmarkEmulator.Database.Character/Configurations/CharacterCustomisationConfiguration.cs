// The EF Core mapping of the character_customisation table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>character_customisation</c> table: <see cref="CharacterCustomisationModel"/>.</summary>
    public class CharacterCustomisationConfiguration : IEntityTypeConfiguration<CharacterCustomisationModel>
    {
        public void Configure(EntityTypeBuilder<CharacterCustomisationModel> entity)
        {
            entity.ToTable("character_customisation");

            entity.HasKey(e => new { e.Id, e.Slot })
                .HasName("PRIMARY");

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.Slot)
                .HasColumnName("slot")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.Option)
                .HasColumnName("option")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.Tint)
                .HasColumnName("tint")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0);

            entity.HasOne(d => d.Character)
                .WithMany(p => p.Customisation)
                .HasForeignKey(d => d.Id)
                .HasConstraintName("FK__character_customisation_id__character_id");
        }
    }
}
