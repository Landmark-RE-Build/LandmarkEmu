// The EF Core mapping of the character_recipe table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>character_recipe</c> table: <see cref="CharacterRecipeModel"/>.</summary>
    public class CharacterRecipeConfiguration : IEntityTypeConfiguration<CharacterRecipeModel>
    {
        public void Configure(EntityTypeBuilder<CharacterRecipeModel> entity)
        {
            entity.ToTable("character_recipe");

            entity.HasKey(e => new { e.CharacterId, e.RecipeId })
                .HasName("PRIMARY");

            entity.Property(e => e.CharacterId)
                .HasColumnName("characterId")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.RecipeId)
                .HasColumnName("recipeId")
                .HasColumnType("int(10) unsigned");
        }
    }
}
