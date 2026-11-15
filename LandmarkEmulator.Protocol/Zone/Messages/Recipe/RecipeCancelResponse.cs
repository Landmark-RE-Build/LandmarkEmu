// Recipe 0x42 sub 0x4 (S→C): the answer to a crafting cancel (rewrite Phase 4 lane L5; written by hand in Game/Production/Crafting before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeCancelResponsePacket, Recipe 0x42 sub 4, S→C (the client's Crafting packet handler prints the
    /// message and resets the crafting state again) [P]. Layout: <c>{bool success, str message}</c>. Sent for every cancel
    /// request (Game/Production/Crafting.Cancel): success with "Crafting cancelled." once the components are handed back,
    /// or false with an empty message when nothing was being crafted.
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.CancelResponse, Direction.ToClient)]
    public sealed class RecipeCancelResponse : ZoneMessage
    {
        /// <summary>A craft was cancelled.</summary>
        public bool Success { get; set; }
        /// <summary>The line the client prints (empty when nothing was cancelled).</summary>
        public string Message { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Success = reader.ReadBool();
            Message = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBool(Success);
            writer.WriteStr(Message);
        }
    }
}
