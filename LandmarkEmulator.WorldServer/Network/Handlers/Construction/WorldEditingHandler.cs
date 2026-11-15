// WorldEditingHandler.cs: WorldEditingBase 0x10C, the build cursor (rewrite step H4, decision B5 in
// docs/refactor-plan.md "Handlers"): the raw fast path and its fallback the session's receive path tested inline, now
// registered pre-dispatch handlers.

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// WorldEditingBase 0x10C (build cursor box / shape / selection / preview updates, several a second while building):
    /// relayed to the players nearby by <see cref="Game.Construction.WorldEditing.Received"/>, which throttles it itself
    /// (100 ms per builder). The packet goes there raw, opcode bytes included.
    /// </summary>
    public static class WorldEditingHandler
    {
        /// <summary>A packet that starts with the WorldEditing bytes 0C 01.</summary>
        private static bool IsWorldEditing(byte[] packet) => packet.Length >= 2 && packet[0] == 0x0C && packet[1] == 0x01;

        /// <summary>
        /// The fast path: sent every frame while building (the gateway lets it past its flood limiter), so it is taken
        /// before anything reads an opcode.
        /// </summary>
        [ZonePreDispatch(ZonePreDispatchStage.BeforeOpcode)]
        public static bool Cursor(WorldSession session, byte[] packet)
        {
            if (!IsWorldEditing(packet))
                return false;
            Game.Construction.WorldEditing.Received(session.Player, packet);
            return true;
        }

        /// <summary>The same test once more for a packet whose opcode the codec does not know (as the receive path had it).</summary>
        [ZonePreDispatch(ZonePreDispatchStage.UnknownOpcode)]
        public static bool UnknownOpcode(WorldSession session, byte[] packet)
        {
            if (!IsWorldEditing(packet))
                return false;
            Game.Construction.WorldEditing.Received(session.Player, packet);
            return true;
        }
    }
}
