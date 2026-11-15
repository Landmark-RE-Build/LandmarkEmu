// LootPinataBase 0xFB sub 7 (C→S): a player near an ownerless pinata claims it (Phase 4 lane L3; read by hand in
// Game/Npc/LootPinatas.Handle before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RequestClaimOwnerlessLoot, LootPinataBase 0xFB sub 7 (u8), C→S [P]. Layout: <c>{u32 loot id, u64 none}</c>; the
    /// server reads the loot id only (<see cref="Tail"/> keeps the rest). The client's per-pinata update FUN_143127a10
    /// sends it on every update while its player is within DistanceToPickupOwnerlessLoot (5 m) of a pinata without an
    /// owner; the first claim in range is answered with <see cref="LootPinataNotifyOwnerlessLootClaimed"/>.
    /// <para>Lenient: a body shorter than the loot id reads as <see cref="ZoneMessage.Truncated"/> (every byte in
    /// <see cref="Tail"/>) and is ignored without a warning, as the old reader returned; <see cref="Write"/> always writes
    /// the id.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.LootPinata, LootPinataSub.RequestClaimOwnerlessLoot, Direction.ToServer)]
    public sealed class LootPinataRequestClaimOwnerlessLoot : ZoneMessage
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
