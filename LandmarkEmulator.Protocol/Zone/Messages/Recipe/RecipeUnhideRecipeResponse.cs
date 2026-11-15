// Recipe 0x42 sub 0x20 (S→C): show an unlock recipe again (rewrite Phase 4 lane L5; written by hand in Game/Production/RecipeBook before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeUnhideRecipeResponsePacket, Recipe 0x42 sub 0x20, S→C [P]. Layout: <c>{u32 recipe}</c>
    /// (Game/Production/RecipeBook.RefreshHidden).
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.UnhideRecipeResponse, Direction.ToClient)]
    public sealed class RecipeUnhideRecipeResponse : ZoneMessage
    {
        /// <summary>The recipe to show again.</summary>
        public uint RecipeId { get; set; }

        public override void Read(GamePacketReader reader) => RecipeId = reader.ReadU32();

        public override void Write(GamePacketWriter writer) => writer.WriteU32(RecipeId);
    }
}
