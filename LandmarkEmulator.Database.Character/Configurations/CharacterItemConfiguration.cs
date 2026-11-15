// The EF Core mapping of the character_item table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>character_item</c> table: <see cref="CharacterItemModel"/>.</summary>
    public class CharacterItemConfiguration : IEntityTypeConfiguration<CharacterItemModel>
    {
        public void Configure(EntityTypeBuilder<CharacterItemModel> entity)
        {
            entity.ToTable("character_item");

            entity.HasKey(e => e.Id)
                .HasName("PRIMARY");

            entity.HasIndex(e => e.CharacterId)
                .HasDatabaseName("characterId");

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned")
                .ValueGeneratedNever();

            entity.Property(e => e.CharacterId)
                .HasColumnName("characterId")
                .HasColumnType("bigint(20) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.ItemDefinitionId)
                .HasColumnName("itemDefinitionId")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.Count)
                .HasColumnName("count")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.Container)
                .HasColumnName("container")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.Slot)
                .HasColumnName("slot")
                .HasColumnType("int(10) unsigned")
                .HasDefaultValue(0);

            entity.Property(e => e.Wear)
                .HasColumnName("wear")
                .HasColumnType("float")
                .HasDefaultValue(0f);

            entity.Property(e => e.TradeableAfter)
                .HasColumnName("tradeableAfter")
                .HasColumnType("datetime");

            entity.Property(e => e.ExpiresAt)
                .HasColumnName("expiresAt")
                .HasColumnType("datetime");

            entity.Property(e => e.AutoResupply)
                .HasColumnName("autoResupply")
                .HasColumnType("tinyint(1)")
                .HasDefaultValue(false);

            entity.HasOne(d => d.Character)
                .WithMany(p => p.Items)
                .HasForeignKey(d => d.CharacterId)
                .HasConstraintName("FK__character_item_characterId__character_id");
        }
    }
}
