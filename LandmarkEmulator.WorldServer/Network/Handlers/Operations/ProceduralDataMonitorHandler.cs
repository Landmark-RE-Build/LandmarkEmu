// ProceduralDataMonitorHandler.cs: the ProceduralDataMonitorUpdateRequest 0x109 handler. A one-line forwarder to the
// game system, which handles the message (rewrite step H2, docs/refactor-plan.md "Handlers"; until H2 the system method
// carried the handler attribute itself). On its new-form model since Phase 4 lane L12 (docs/packets/recipe.md).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// ProceduralDataMonitorUpdateRequest 0x109: the admin monitor's page 28. Handled by
    /// <see cref="AdminMonitor.HandleProceduralRequest"/>.
    /// </summary>
    public static class ProceduralDataMonitorHandler
    {
        [ZoneMessageHandler]
        public static void HandleProceduralRequest(WorldSession session, ProceduralDataMonitorUpdateRequest request)
            => AdminMonitor.HandleProceduralRequest(session.Player);
    }
}
