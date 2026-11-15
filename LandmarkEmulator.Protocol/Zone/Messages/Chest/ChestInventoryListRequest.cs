// ChestBase 0xFF sub 3 (C→S): the client asks for a chest's contents (Phase 4 lane L3; read by hand in
// Game/Fixtures/Chests.Handle before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryListRequest, ChestBase 0xFF sub 3 (u32), C→S [P]. Layout: <c>{u64 chest, tail}</c>. Sent after
    /// <see cref="ChestEnableWindow"/>; answered with <see cref="ChestInventoryListResponse"/>. Bytes after the chest were
    /// never read (<see cref="Tail"/>).
    /// <para>Lenient: a body shorter than the chest guid reads as <see cref="ZoneMessage.Truncated"/> with every byte in
    /// <see cref="Tail"/>; the server only logs it at debug level, as the old reader's default case did.
    /// <see cref="Write"/> always writes the guid.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Chest, ChestSub.InventoryListRequest, Direction.ToServer)]
    public sealed class ChestInventoryListRequest : ZoneMessage
    {
        public ulong Chest { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 8)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Chest = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Chest);
            }
            writer.WriteBytes(Tail);
        }
    }
}
