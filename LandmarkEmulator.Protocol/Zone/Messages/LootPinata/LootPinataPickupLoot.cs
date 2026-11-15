// LootPinataBase 0xFB sub 5 (C→S): a pinata reached its owner (Phase 4 lane L3; read by hand in
// Game/Npc/LootPinatas.Handle before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PickupLoot, LootPinataBase 0xFB sub 5 (u8), C→S (FUN_14307d0f0: auto-scoop in range) [P]. Layout: <c>{u32 loot id,
    /// u64 player}</c>; the server reads the loot id only (<see cref="Tail"/> keeps the rest). Answered with
    /// <see cref="LootPinataPickupLootResponse"/>.
    /// <para>Lenient: a body shorter than the loot id reads as <see cref="ZoneMessage.Truncated"/> (every byte in
    /// <see cref="Tail"/>) and is ignored without a warning, as the old reader returned; <see cref="Write"/> always writes
    /// the id.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.LootPinata, LootPinataSub.PickupLoot, Direction.ToServer)]
    public sealed class LootPinataPickupLoot : ZoneMessage
    {
        public uint LootId { get; set; }
        /// <summary>The bytes after the loot id: the u64 player the client sends (never read by the server) and anything
        /// after it.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 4)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            LootId = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU32(LootId);
            }
            writer.WriteBytes(Tail);
        }
    }
}
