// LootPinataBase 0xFB sub 4 (S→C): an ownerless pinata was claimed (Phase 4 lane L3; written by hand in
// Game/Npc/LootPinatas.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// NotifyOwnerlessLootClaimed, LootPinataBase 0xFB sub 4 (u8), S→C (reader FUN_143121c60, case 4 of
    /// LootPinataManager::HandlePacket FUN_143125240) [P]. Layout: <c>{u32 loot id, u64 new owner}</c>. The client writes
    /// the owner to the pinata (+0x200 / +0x70) and sets state 3 (scooping): every viewer's copy flies to the owner.
    /// </summary>
    [ZoneMessage(ZoneBase.LootPinata, LootPinataSub.NotifyOwnerlessLootClaimed, Direction.ToClient)]
    public sealed class LootPinataNotifyOwnerlessLootClaimed : ZoneMessage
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
