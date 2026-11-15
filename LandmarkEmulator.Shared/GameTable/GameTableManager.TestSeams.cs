// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of GameTableManager
// that the Phase 1 goldens read or replace. The test assembly sees internal members (InternalsVisibleTo in the
// project file).
//
// Why they exist: the golden harnesses used to reach this state by reflection, with the member name as a string. The
// server rework moves and renames such members, and a string lookup then fails only when the test runs. With these
// accessors the tests name the member at compile time: a step that moves the field re-points the accessor (one line
// here), or the tests stop compiling; never a silent run-time break.
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its member, or calls it); game code
// never calls them. Adding them changed no existing method (checked with tools/refactor/IlCompare).
// The tables' setters are private (Initialise loads them); these replace a table for a test. They are internal and
// carry no [GameData], so Initialise's walk over the public [GameData] properties does not see them.
using LandmarkEmulator.Shared.GameTable.Model;

namespace LandmarkEmulator.Shared.GameTable
{
    public sealed partial class GameTableManager
    {
        /// <summary><see cref="ProfileDefinitions"/> (private setter).</summary>
        internal GameTable<ProfileDefinitionEntry> ProfileDefinitionsForTests { get => ProfileDefinitions; set => ProfileDefinitions = value; }

        /// <summary><see cref="ActionSlotDefinitions"/> (private setter).</summary>
        internal GameTable<ActionSlotDefinitionEntry> ActionSlotDefinitionsForTests { get => ActionSlotDefinitions; set => ActionSlotDefinitions = value; }

        /// <summary><see cref="Recipes"/> (private setter).</summary>
        internal GameTable<RecipeEntry> RecipesForTests { get => Recipes; set => Recipes = value; }

        /// <summary><see cref="RecipeComponents"/> (private setter).</summary>
        internal GameTable<RecipeComponentEntry> RecipeComponentsForTests { get => RecipeComponents; set => RecipeComponents = value; }

        /// <summary><see cref="RecipeRecipeComponentMaps"/> (private setter).</summary>
        internal GameTable<RecipeRecipeComponentMapEntry> RecipeRecipeComponentMapsForTests { get => RecipeRecipeComponentMaps; set => RecipeRecipeComponentMaps = value; }

        /// <summary><see cref="CraftingStationRecipeMappings"/> (private setter).</summary>
        internal GameTable<CraftingStationRecipeMappingEntry> CraftingStationRecipeMappingsForTests { get => CraftingStationRecipeMappings; set => CraftingStationRecipeMappings = value; }
    }
}
