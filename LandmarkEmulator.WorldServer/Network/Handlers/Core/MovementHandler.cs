// MovementHandler.cs: the PositionUpdate channel (rewrite step H4, decisions B10 / B5 in docs/refactor-plan.md
// "Handlers"): the movement frames the session used to apply inline in its receive path, now a registered pre-dispatch
// handler that hands them to the player.

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>Movement: every packet on the PositionUpdate channel (<see cref="Player.ApplyMovement"/>).</summary>
    public static class MovementHandler
    {
        /// <summary>
        /// A movement frame from the client (the PositionUpdate channel, not a zone packet): the player applies it and
        /// relays it (<see cref="Player.ApplyMovement"/>), as a <see cref="MovementFrame"/> over the received array (no
        /// copy; rewrite step W3.3). Always taken.
        /// </summary>
        [ZonePreDispatch(ZonePreDispatchStage.PositionUpdateChannel)]
        public static bool Position(WorldSession session, byte[] movement)
        {
            session.Player.ApplyMovement(new MovementFrame(movement));
            return true;
        }
    }
}
