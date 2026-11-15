// LootPinataBase 0xFB sub 3 (S→C): the answer to a pickup (Phase 4 lane L3; written by hand in Game/Npc/LootPinatas.cs
// before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PickupLootResponse, LootPinataBase 0xFB sub 3 (u8), S→C (FUN_143121d20 → FUN_143126f70 removes the pinata) [P].
    /// Layout: <c>{u32 loot id, u64 player, bool unknown}</c>; the server sends the picker and true. Every
    /// <see cref="LootPinataPickupLoot"/> is answered with it, so the client removes the pinata.
    /// </summary>
    [ZoneMessage(ZoneBase.LootPinata, LootPinataSub.PickupLootResponse, Direction.ToClient)]
    public sealed class LootPinataPickupLootResponse : ZoneMessage
    {
        public uint LootId { get; set; }
        public ulong Player { get; set; }
        public bool Unknown0 { get; set; } = true;

        public override void Read(GamePacketReader reader)
        {
            LootId = reader.ReadU32();
            Player = reader.ReadU64();
            Unknown0 = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(LootId);
            writer.WriteU64(Player);
            writer.WriteBool(Unknown0);
        }
    }
}
