// PlayerUpdate 0x26 sub 0x03 (S→C): UpdateHitpoints, a creature's health (rewrite Phase 4 lane L10, the per-family recipe
// in docs/packets/recipe.md; written by hand in Game/Npc/Creatures.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UpdateHitpoints, PlayerUpdate 0x26 sub 0x03, S→C: <c>{u64 guid, u32 current, u32 max, u32 damage}</c>. Sent to a
    /// creature's viewers when it is hit or healed (Game.Npc.Creatures; damage 0 for a heal or a regeneration step).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.UpdateHitpoints, Direction.ToClient)]
    public sealed class PlayerUpdateUpdateHitpoints : ZoneMessage
    {
        public ulong Guid { get; set; }
        public uint Current { get; set; }
        public uint Max { get; set; }
        public uint Damage { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Current = reader.ReadU32();
            Max = reader.ReadU32();
            Damage = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteU32(Current);
            writer.WriteU32(Max);
            writer.WriteU32(Damage);
        }
    }
}
