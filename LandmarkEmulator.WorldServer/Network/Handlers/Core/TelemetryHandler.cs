// TelemetryHandler.cs: the telemetry and external-service reports (rewrite step H4, decision B5 in
// docs/refactor-plan.md "Handlers"): recorded before any model is read, as the session's receive path did inline.

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// Telemetry and external-service reports (Lua metrics, WallOfData, CommerceSessionRequest, social share, item
    /// review: <see cref="Game.Operations.Telemetry.IsTelemetry"/>): recorded, never answered, except the commerce
    /// session request.
    /// </summary>
    public static class TelemetryHandler
    {
        /// <summary>
        /// A telemetry opcode goes to the world channel's telemetry sink with its body; no model is read. CommerceSessionRequest
        /// 0x77 is answered with <see cref="CommerceSessionResponse"/> <c>{false, ""}</c>, so the client fails its payment
        /// request at once instead of waiting forever. Any other opcode is not taken.
        /// </summary>
        [ZonePreDispatch(ZonePreDispatchStage.BeforeModel)]
        public static bool Report(WorldSession session, ZoneMessageOpcode opcode, byte[] body)
        {
            if (!Game.Operations.Telemetry.IsTelemetry(opcode))
                return false;
            Game.WorldChannel.WorldChannelServices.WorldChannel.ClientTelemetry(session.Player, opcode, body);
            if (opcode == ZoneMessageOpcode.CommerceSessionRequest)
                session.EnqueueMessage(new CommerceSessionResponse());
            return true;
        }

        // The telemetry families' client-to-server models (Phase 5 wave D1). Not reached while Report takes their
        // opcodes (Game.Operations.Telemetry.IsTelemetry): each does what Report does for its packet, with the bytes Report
        // is given (the body after the legacy opcode: the sub in front for a family with a sub), so a family that leaves
        // the intercept keeps its record (docs/packets/recipe.md "Telemetry families").

        [ZoneMessageHandler]
        public static void ClientLuaMetrics(WorldSession session, ClientLuaMetrics message)
            => Record(session, ZoneMessageOpcode.ClientLuaMetrics, message);

        [ZoneMessageHandler]
        public static void WallOfDataPlayerKeyboard(WorldSession session, WallOfDataPlayerKeyboard message)
            => Record(session, ZoneMessageOpcode.WallOfDataBase, WallOfDataSub.PlayerKeyboard, message);

        [ZoneMessageHandler]
        public static void WallOfDataUIEvent(WorldSession session, WallOfDataUIEvent message)
            => Record(session, ZoneMessageOpcode.WallOfDataBase, WallOfDataSub.UIEvent, message);

        [ZoneMessageHandler]
        public static void WallOfDataVoiceChatEvent(WorldSession session, WallOfDataVoiceChatEvent message)
            => Record(session, ZoneMessageOpcode.WallOfDataBase, WallOfDataSub.VoiceChatEvent, message);

        [ZoneMessageHandler]
        public static void WallOfDataMarketplaceEvent(WorldSession session, WallOfDataMarketplaceEvent message)
            => Record(session, ZoneMessageOpcode.WallOfDataBase, WallOfDataSub.MarketplaceEvent, message);

        [ZoneMessageHandler]
        public static void SocialShareGetProviderStatusRequest(WorldSession session, SocialShareGetProviderStatusRequest message)
            => Record(session, ZoneMessageOpcode.SocialShareBase, SocialShareSub.GetProviderStatusRequest, message);

        [ZoneMessageHandler]
        public static void SocialSharePublishRequest(WorldSession session, SocialSharePublishRequest message)
            => Record(session, ZoneMessageOpcode.SocialShareBase, SocialShareSub.PublishRequest, message);

        [ZoneMessageHandler]
        public static void ItemReviewOptInAccount(WorldSession session, ItemReviewOptInAccount message)
            => Record(session, ZoneMessageOpcode.ItemReviewBase, message);

        /// <summary>A report of a family without a sub: the body as it came.</summary>
        private static void Record(WorldSession session, ZoneMessageOpcode opcode, ZoneMessage message)
            => Game.WorldChannel.WorldChannelServices.WorldChannel.ClientTelemetry(session.Player, opcode, message.Source.ToArray());

        /// <summary>A report of a family with a u8 sub: the sub, then the body as it came.</summary>
        private static void Record(WorldSession session, ZoneMessageOpcode opcode, uint sub, ZoneMessage message)
        {
            byte[] body = new byte[1 + message.Source.Length];
            body[0] = (byte)sub;
            message.Source.Span.CopyTo(body.AsSpan(1));
            Game.WorldChannel.WorldChannelServices.WorldChannel.ClientTelemetry(session.Player, opcode, body);
        }
    }
}
