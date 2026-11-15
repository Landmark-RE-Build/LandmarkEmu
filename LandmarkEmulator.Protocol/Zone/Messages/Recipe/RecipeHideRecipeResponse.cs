// Recipe 0x42 sub 0x1F (S→C): hide an unlock recipe (rewrite Phase 4 lane L5; written by hand in Game/Production/RecipeBook before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeHideRecipeResponsePacket, Recipe 0x42 sub 0x1F, S→C (reader 0.695 FUN_142f30050) [P: 7× in play].
    /// Layout: <c>{u32 recipe}</c> (Game/Production/RecipeBook.RefreshHidden).
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.HideRecipeResponse, Direction.ToClient)]
    public sealed class RecipeHideRecipeResponse : ZoneMessage
    {
        /// <summary>The recipe to hide.</summary>
        public uint RecipeId { get; set; }

        public override void Read(GamePacketReader reader) => RecipeId = reader.ReadU32();

        public override void Write(GamePacketWriter writer) => writer.WriteU32(RecipeId);
    }
}
