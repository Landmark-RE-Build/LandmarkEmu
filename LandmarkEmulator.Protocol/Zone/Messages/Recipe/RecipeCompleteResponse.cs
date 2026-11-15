// Recipe 0x42 sub 0x5 (S→C): a craft finished (rewrite Phase 4 lane L5; written by hand in Game/Production/Crafting before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeCompleteResponsePacket, Recipe 0x42 sub 5, S→C (the client's Crafting packet handler) [P]. Layout:
    /// <c>{bool success, u32, str message}</c>. Sent when a queued craft or salvage comes due and its output is in the
    /// inventory (Game/Production/Crafting.Update): success, the recipe and an empty message.
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.CompleteResponse, Direction.ToClient)]
    public sealed class RecipeCompleteResponse : ZoneMessage
    {
        /// <summary>The craft completed.</summary>
        public bool Success { get; set; }
        /// <summary>
        /// The server sends the recipe that completed; the client keeps the value at its recipe manager +0xac [?: what it
        /// uses it for is not traced yet].
        /// </summary>
        public uint RecipeId { get; set; }
        /// <summary>A line for the client (always empty from the server).</summary>
        public string Message { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Success = reader.ReadBool();
            RecipeId = reader.ReadU32();
            Message = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBool(Success);
            writer.WriteU32(RecipeId);
            writer.WriteStr(Message);
        }
    }
}
