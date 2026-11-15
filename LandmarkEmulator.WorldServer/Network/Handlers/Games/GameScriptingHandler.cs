// GameScriptingHandler.cs: the GameScripting 0x111 handlers, one per client message (rewrite Phase 4 lane L6, the
// per-family recipe in docs/packets/recipe.md; until then one forwarder to StoryTools.Handle, rewrite step H2).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// GameScriptingBase 0x111 (u8 sub): the ObjectScripting requests of the story tools' Links (<see cref="StoryTools"/>).
    /// The family class: the subs without a model (the replies 1-11 a client might send, unknown subs) go to
    /// <see cref="Other"/>, which logs them as the old switch's default did; a packet without a sub byte is dropped by the
    /// dispatcher.
    /// </summary>
    [ZoneFamily(ZoneBase.GameScripting)]
    public static class GameScriptingHandler
    {
        [ZoneMessageHandler]
        public static void SupportedObjects(WorldSession session, ObjectScriptingSupportedObjectsRequest request)
            => StoryTools.SupportedObjects(session.Player);

        [ZoneMessageHandler]
        public static void SupportedEvents(WorldSession session, ObjectScriptingSupportedEventsRequest request)
            => StoryTools.SupportedEvents(session.Player, request.Prop);

        [ZoneMessageHandler]
        public static void SupportedActions(WorldSession session, ObjectScriptingSupportedActionsRequest request)
            => StoryTools.SupportedActions(session.Player, request.Prop);

        [ZoneMessageHandler]
        public static void SupportedActionsEventsAndDefaults(WorldSession session, ObjectScriptingSupportedActionsEventsAndDefaultsRequest request)
            => StoryTools.SupportedActionsEventsAndDefaults(session.Player, request.Prop);

        [ZoneMessageHandler]
        public static void AddBinding(WorldSession session, ObjectScriptingAddBindingRequest request)
            => StoryTools.AddBinding(session.Player, request.SourceProp, request.TargetProp, request.EventId, request.ActionId);

        [ZoneMessageHandler]
        public static void ListBindings(WorldSession session, ObjectScriptingListBindingsRequest request)
            => StoryTools.ListBindings(session.Player, request.Prop);

        [ZoneMessageHandler]
        public static void RemoveBinding(WorldSession session, ObjectScriptingRemoveBindingRequest request)
            => StoryTools.RemoveBinding(session.Player, request.LinkId);

        [ZoneMessageHandler]
        public static void RemoveAllBindings(WorldSession session, ObjectScriptingRemoveAllBindingsRequest request)
            => StoryTools.RemoveAllBindings(session.Player, request.Prop);

        [ZoneMessageHandler]
        public static void RestoreDefaults(WorldSession session, ObjectScriptingRestoreDefaultsRequest request)
            => StoryTools.RestoreDefaults(session.Player, request.Prop);

        [ZoneMessageHandler]
        public static void PotentialLink(WorldSession session, ObjectScriptingPotentialLinkRequest request)
            => StoryTools.PotentialLink(session.Player, request.Prop);

        [ZoneMessageHandler]
        public static void RemoveAddBinding(WorldSession session, ObjectScriptingRemoveAddBindingRequest request)
            => StoryTools.RemoveAddBinding(session.Player, request.LinkId, request.SourceProp, request.TargetProp, request.EventId, request.ActionId);

        /// <summary>Every other sub: logged, not answered.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => StoryTools.Unhandled(session.Player, $"sub 0x{message.Sub:X}: {BitConverter.ToString(message.Body.ToArray())}");
    }
}
