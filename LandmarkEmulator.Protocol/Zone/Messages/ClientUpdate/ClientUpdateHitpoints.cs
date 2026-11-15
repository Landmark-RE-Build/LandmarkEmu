// ClientUpdate 0x29 sub 1 (S→C): the player's hitpoints (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Health.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Hitpoints, ClientUpdate 0x29 sub 1, S→C (FUN_142c1c7c0; the 0.589 reader FUN_142b83000 drove the health bar) [P].
    /// Layout: <c>{u32 current, u32 max}</c>. On 0.695 the dispatcher only builds a combat-text entry from it; the HUD bar
    /// follows the Life resource (Game/Combat/Health.SendHitpoints sends both).
    /// </summary>
    [ZoneMessage(ZoneBase.ClientUpdate, ClientUpdateSub.Hitpoints, Direction.ToClient)]
    public sealed class ClientUpdateHitpoints : ZoneMessage
    {
        public uint Current { get; set; }
        public uint Max { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Current = reader.ReadU32();
            Max = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Current);
            writer.WriteU32(Max);
        }
    }
}
