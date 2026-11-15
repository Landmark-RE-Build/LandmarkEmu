// ActivityHandler.cs: the Activity 0xA0 requests (rewrite Phase 4 lane L12, the per-family recipe in docs/packets/recipe.md:
// sub 1 on its new-form model; the legacy ActivityRequest of the rest of the family is retired since Phase 5 wave D1, and
// the family class's fallback logs them).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// Activity requests (ActivityBase 0xA0, client → server; layout in <see cref="ActivityClientRequest"/>). The refresh the
    /// client sends after every membership change (Game.Progression.Membership) and after a mini game is answered with the activity
    /// list it gets at login (ZoneIn.ClientIsReady: the live capture's ListOfActivities, sub 1) [I: what live answered isn't
    /// captured; a refresh asks for the list again]. Joining an activity is logged only (Landmark has no activities to join).
    /// The family class: the subs without a model go to <see cref="Other"/>; a packet too short for its sub is dropped by
    /// the dispatcher.
    /// </summary>
    [ZoneFamily(ZoneBase.Activity)]
    public static class ActivityHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>ActivityPacketActivityListRefreshRequest's kind byte.</summary>
        private const byte RefreshKind = 4;

        /// <summary>Sub 1 (the group every client request uses): the list refresh is answered, any other kind logged.</summary>
        [ZoneMessageHandler]
        public static void Request(WorldSession session, ActivityClientRequest request)
        {
            if (request.Kind == RefreshKind)
            {
                session.Send(ActivityListOfActivities.Live());
                return;
            }
            NotHandled(session, 1, request.Kind, request.Body);
        }

        /// <summary>
        /// Any other sub (sub 1 has its model): logged only, with the kind byte after the sub (0 when there is none) and the
        /// rest, as the legacy ActivityRequest read them.
        /// </summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
        {
            ReadOnlySpan<byte> body = message.Body.Span;
            byte kind = body.Length > 0 ? body[0] : (byte)0;
            NotHandled(session, (byte)message.Sub, kind, body.Length > 0 ? body[1..].ToArray() : Array.Empty<byte>());
        }

        private static void NotHandled(WorldSession session, byte group, byte kind, byte[] body)
            => log.Debug($"{session.Player.CharacterName}: activity request {group}/{kind} ({BitConverter.ToString(body)}) not handled.");
    }
}
