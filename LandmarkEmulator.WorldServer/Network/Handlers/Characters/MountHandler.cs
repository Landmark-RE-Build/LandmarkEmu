// MountHandler.cs: the Mount 0xA1 handlers (rewrite Phase 4 lane L10, the per-family recipe in docs/packets/recipe.md;
// split out of MiscHandler in step H3a).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// MountBase 0xA1 (u8 sub): mounts (none in Landmark). The family class: the client's DismountRequest has its model;
    /// every other sub goes to <see cref="Other"/>. Neither is answered; both log the debug line the old handler logged.
    /// </summary>
    [ZoneFamily(ZoneBase.Mount)]
    public static class MountHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>DismountRequest (sub 3), sent at an encounter's start: no mounts in Landmark, no reply.</summary>
        [ZoneMessageHandler]
        public static void DismountRequest(WorldSession session, MountDismountRequest request)
            => Ignored(session, MountSub.DismountRequest);

        /// <summary>Every other sub: no mounts in Landmark, no reply.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Ignored(session, message.Sub);

        private static void Ignored(WorldSession session, uint sub)
            => log.Debug($"{session.Player.CharacterName}: mount packet sub {sub} ignored (no mounts).");
    }
}
