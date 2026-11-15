// PlayerUpdateHandler.Combat.cs: part of the partial class PlayerUpdateHandler (main file:
// Characters/PlayerUpdateHandler.cs). The PlayerUpdate 0x26 requests the Combat lane owns
// (tools/refactor/packet-owners.tsv), moved here unchanged from the main file in the pre-Phase-4 fixups so the lane
// converts them in its own folder (docs/refactor-plan.md, "Handlers").

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    public static partial class PlayerUpdateHandler
    {
        /// <summary>
        /// The death window's respawn choice (PlayerUpdate 0x3B {u32 type}); see <see cref="Game.Combat.Health.HandleRespawn"/>.
        /// </summary>
        [ZoneMessageHandler]
        public static void HandleRespawn(WorldSession session, PlayerUpdateRespawn request)
            => Game.Combat.Health.HandleRespawn(session.Player, request.Type);
    }
}
