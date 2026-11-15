// TargetRequestSetTargetHandler.cs: the Target 0xB5 sub 2 RequestSetTarget handler, the one Target sub the Characters
// lane owns (rewrite Phase 5 wave D2, lane L10, docs/packets/recipe.md "Wave D"; until then the sub 2 case of the legacy
// Target switch, Game/Combat/Targeting.cs Handle). The rest of the family is in Combat/TargetHandler.cs.

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>TargetBase 0xB5 sub 2: the client asks for a target slot (<see cref="Game.Combat.Targeting.RequestSetTarget"/>).</summary>
    public static class TargetRequestSetTargetHandler
    {
        /// <summary>
        /// RequestSetTarget (sub 2 {u64 target, u32 slot}): answered with SetTarget 6 by
        /// <see cref="Game.Combat.Targeting.RequestSetTarget"/>; a body shorter than 12 bytes is only logged
        /// (<see cref="Game.Combat.Targeting.RequestSetTargetShort"/>, the body as the client sent it).
        /// </summary>
        [ZoneMessageHandler]
        public static void RequestSetTarget(WorldSession session, TargetRequestSetTarget request)
        {
            if (request.Truncated)
                Game.Combat.Targeting.RequestSetTargetShort(session.Player, request.Source);
            else
                Game.Combat.Targeting.RequestSetTarget(session.Player, request.Target, request.Slot);
        }
    }
}
