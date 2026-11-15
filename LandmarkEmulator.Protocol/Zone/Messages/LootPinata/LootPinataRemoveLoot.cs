// LootPinataBase 0xFB sub 2 (S→C): a pinata nobody collected goes away (Phase 4 lane L3; written by hand in
// Game/Npc/LootPinatas.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RemoveLoot, LootPinataBase 0xFB sub 2 (u8), S→C (FUN_143121e00 → FUN_143126f70 deletes the pinata at once) [P].
    /// Layout: <c>{u32 loot id, u64 player}</c>, the player being the receiver. Sent when a pinata lay uncollected too
    /// long, and to the other viewers of a once-ownerless bag its claimer picked up.
    /// </summary>
    [ZoneMessage(ZoneBase.LootPinata, LootPinataSub.RemoveLoot, Direction.ToClient)]
    public sealed class LootPinataRemoveLoot : ZoneMessage
    {
        public uint LootId { get; set; }
        public ulong Player { get; set; }

        public override void Read(GamePacketReader reader)
        {
            LootId = reader.ReadU32();
            Player = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(LootId);
            writer.WriteU64(Player);
        }
    }
}
