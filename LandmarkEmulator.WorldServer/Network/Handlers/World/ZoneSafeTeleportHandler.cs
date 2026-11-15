// ZoneSafeTeleportHandler.cs: the ZoneSafeTeleportRequest 0x7C handler (rewrite Phase 4 lane L11, the per-family recipe
// in docs/packets/recipe.md; split out of MiscHandler unchanged in step H3a).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>ZoneSafeTeleportRequest 0x7C: a move to the zone's safe point.</summary>
    public static class ZoneSafeTeleportHandler
    {
        /// <summary>The player asked to be moved to the zone's safe point (see <see cref="Game.Combat.Health.EvacuateToSafePoint"/>).</summary>
        [ZoneMessageHandler]
        public static void ZoneSafeTeleport(WorldSession session, ZoneSafeTeleportRequest request)
            => Game.Combat.Health.EvacuateToSafePoint(session.Player);
    }
}
