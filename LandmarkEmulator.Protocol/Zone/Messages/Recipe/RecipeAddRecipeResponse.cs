// Recipe 0x42 sub 0x8 (S→C): a recipe learned (rewrite Phase 4 lane L5; written by hand in Game/Production/RecipeBook before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeAddRecipeResponsePacket, Recipe 0x42 sub 8, S→C (the 0.695 client's reader) [P: 28× in play].
    /// Layout: <c>{u32 recipe, u32 name text}</c>; the client shows "Learned recipe" with the name (the first taught recipe's
    /// output item's name, Game/Production/RecipeBook.AddRecipes).
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.AddRecipeResponse, Direction.ToClient)]
    public sealed class RecipeAddRecipeResponse : ZoneMessage
    {
        /// <summary>The recipe added to the book.</summary>
        public uint RecipeId { get; set; }
        /// <summary>The name text shown.</summary>
        public uint NameId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            RecipeId = reader.ReadU32();
            NameId = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(RecipeId);
            writer.WriteU32(NameId);
        }
    }
}
