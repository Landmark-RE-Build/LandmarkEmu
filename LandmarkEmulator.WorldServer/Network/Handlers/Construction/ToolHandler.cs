// ToolHandler.cs: the ToolBase 0x117 handlers, one per client message (rewrite Phase 4 lane L7, the per-family recipe
// in docs/packets/recipe.md; a one-line forwarder since step H2).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// ToolBase 0x117 (u8 sub): the build tool the player switched to (<see cref="Building.ActivateTool"/>). The family
    /// class: the subs without a model go to <see cref="Other"/>, which counts and logs them as the old handler did
    /// (nothing is answered). An Activate too short for its fields reads as <see cref="ZoneMessage.Truncated"/> and is
    /// logged the same way as before.
    /// </summary>
    [ZoneFamily(ZoneBase.Tool)]
    public static class ToolHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>Activate (sub 1): remember the tool for the edit effects; nothing is sent back.</summary>
        [ZoneMessageHandler]
        public static void Activate(WorldSession session, ToolActivate request)
        {
            if (request.Truncated)
                Building.ShortToolActivate(session.Player, request.Source);
            else
                Building.ActivateTool(session.Player, request.ByItem, request.Item, request.Tool);
        }

        /// <summary>Every other sub: counted as unanswered and logged.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
        {
            OpcodeStats.Unanswered("Tool 0x117", message.Sub);
            log.Debug($"Tool packet 0x{message.Sub:X2} from {session.Player.CharacterName}: {BitConverter.ToString(message.Body.ToArray())}");
        }
    }
}
