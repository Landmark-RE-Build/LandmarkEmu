// CommerceSessionHandler.cs: the CommerceSessionRequest 0x77 handler (rewrite Phase 5 wave D1, lane L8; a telemetry
// family, docs/packets/recipe.md "Telemetry families": not reached while the telemetry intercept takes the family).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// CommerceSessionRequest 0x77. The telemetry intercept (<see cref="TelemetryHandler.Report"/>, before the dispatcher)
    /// takes the family today, so this handler is not reached; it does the intercept's work for the family (the body to
    /// the world channel's telemetry sink, the answer {false, ""}), for the commit that takes the family out of
    /// <see cref="Game.Operations.Telemetry.IsTelemetry"/>.
    /// </summary>
    public static class CommerceSessionHandler
    {
        /// <summary>CommerceSessionRequest: recorded, and answered with <see cref="CommerceSessionResponse"/> {false, ""}.</summary>
        [ZoneMessageHandler]
        public static void Request(WorldSession session, CommerceSessionRequest request)
        {
            Game.WorldChannel.WorldChannelServices.WorldChannel.ClientTelemetry(session.Player, ZoneMessageOpcode.CommerceSessionRequest, request.Source.ToArray());
            session.Send(new CommerceSessionResponse());
        }
    }
}
