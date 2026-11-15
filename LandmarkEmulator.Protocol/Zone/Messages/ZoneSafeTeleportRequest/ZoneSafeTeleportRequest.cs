// ZoneSafeTeleportRequest 0x7C (C->S, no sub, no body): a move to the zone's safe point (rewrite Phase 4 lane L11; a
// legacy-form model on the ZoneSafeTeleportRequest opcode before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ZoneSafeTeleportRequest (0x7C, C→S, no body; FUN_142c709d0). Sent by Lua EvacLocalPlayerToSafepoint
    /// (FUN_14354b210) when the player is outside the zone's bounds (fell out of the world) and by TeleportToSafePoint
    /// (FUN_143518170). Handled by Game/Combat/Health.EvacuateToSafePoint. Bytes after the opcode are not read, so the
    /// dispatcher warns about them, as the legacy reader's path did.
    /// </summary>
    [ZoneMessage(ZoneBase.ZoneSafeTeleportRequest, Direction.ToServer)]
    public sealed class ZoneSafeTeleportRequest : ZoneMessage
    {
        public override void Read(GamePacketReader reader)
        {
        }

        public override void Write(GamePacketWriter writer)
        {
        }
    }
}
