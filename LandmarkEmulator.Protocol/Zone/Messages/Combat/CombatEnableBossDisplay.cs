// CombatBase 0x24 sub 0x0A (S→C): a creature's boss display on or off (rewrite Phase 4 lane L9; written by hand in
// Game/Npc/Creatures.Network.cs before, lane L10's site, which sends this model since wave D).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CombatEnableBossDisplay (CombatPacketEnableBossDisplay), 0x24 sub 0x0A, S→C (reader 0.695 FUN_14331c160, handler
    /// FUN_14331e620) [P]. Layout: <c>{u64 entity, bool on}</c>. On sets the entity's boss flag (+0x1454 bit 0x2) and lists
    /// it in the entity manager's boss list (+0x281e0). The client's entity removal (FUN_142ee4d70) only unlists flag-0x8
    /// entities, so a boss must be switched off before it leaves a player's view and before that player re-zones, or the
    /// list keeps a dangling entity and the client crashes (seen 2026-10-11 at a re-zone). Sent by the creatures
    /// (Game/Npc/Creatures.Network.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Combat, CombatSub.EnableBossDisplay, Direction.ToClient)]
    public sealed class CombatEnableBossDisplay : ZoneMessage
    {
        public ulong Entity { get; set; }
        public bool On { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Entity = reader.ReadU64();
            On = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Entity);
            writer.WriteBool(On);
        }
    }
}
