// PlayerUpdateHandler.Fixtures.cs: part of the partial class PlayerUpdateHandler (main file:
// Characters/PlayerUpdateHandler.cs). The PlayerUpdate 0x26 requests the Fixtures lane owns
// (tools/refactor/packet-owners.tsv), moved here unchanged from the main file in the pre-Phase-4 fixups so the lane
// converts them in its own folder (docs/refactor-plan.md, "Handlers").

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    public static partial class PlayerUpdateHandler
    {
        /// <summary>
        /// SetEnabled (0x26/0x73) from the client: informational; the whole body is logged (the bytes the client sent,
        /// whatever their length, as the legacy raw request's handler logged them).
        /// </summary>
        [ZoneMessageHandler]
        public static void SetEnabledFromClient(WorldSession session, PlayerUpdateSetEnabledFromClient m)
            => log.Info($"{session.Player.CharacterName} SetEnabled {System.BitConverter.ToString(m.Source.ToArray())}");
    }
}
