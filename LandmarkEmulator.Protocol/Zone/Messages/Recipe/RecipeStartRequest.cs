// Recipe 0x42 sub 0x1 (C→S): start crafting (rewrite Phase 4 lane L5; written by hand in CraftingHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeStartRequestPacket, Recipe 0x42 sub 1, C→S (built by the 0.695 client) [P: 4× in play].
    /// Layout: <c>{u32 recipe, u32 count, Array&lt;item guid&gt;}</c>; the server reads the recipe and the count only (the rest
    /// is <see cref="Tail"/>). A body too short for them does not read (the dispatcher drops it; the old handler threw on it).
    /// Answered by the start response (Recipe sub 2) (Game/Production/Crafting.HandleStart).
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.StartRequest, Direction.ToServer)]
    public sealed class RecipeStartRequest : ZoneMessage
    {
        /// <summary>The recipe (Recipes.txt).</summary>
        public uint RecipeId { get; set; }
        /// <summary>How many to make.</summary>
        public uint Count { get; set; }
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            RecipeId = reader.ReadU32();
            Count = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(RecipeId);
            writer.WriteU32(Count);
            writer.WriteBytes(Tail);
        }
    }
}
