// Recipe 0x42 sub 0x3 (C→S): cancel the running craft (rewrite Phase 4 lane L5; written by hand in CraftingHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeCancelRequestPacket, Recipe 0x42 sub 3, C→S [P: 2× in play]. No fields the server reads (any body is
    /// accepted, as before). Answered by the cancel response (Recipe sub 4) (Game/Production/Crafting.Cancel).
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.CancelRequest, Direction.ToServer)]
    public sealed class RecipeCancelRequest : ZoneMessage
    {
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
