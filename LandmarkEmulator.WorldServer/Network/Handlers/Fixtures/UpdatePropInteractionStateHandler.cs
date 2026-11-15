// UpdatePropInteractionStateHandler.cs: the UpdatePropInteractionState 0xFD handler, bound by its model
// (UpdatePropInteractionStateRequest, Phase 4 lane L3; docs/refactor-plan.md "Handlers").

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// UpdatePropInteractionState 0xFD: a prop's settings changed. Handled by <see cref="PropSettings.Change"/>; a body
    /// too short for the four fields is ignored, as before.
    /// </summary>
    public static class UpdatePropInteractionStateHandler
    {
        [ZoneMessageHandler]
        public static void Change(WorldSession session, UpdatePropInteractionStateRequest m)
        {
            if (!m.Truncated)
                PropSettings.Change(session.Player, m);
        }
    }
}
