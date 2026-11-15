// FriendHandler.cs: the Friend 0x4D handlers; split out of InteractionHandler in rewrite step H3a, on the family's packet
// models since rewrite Phase 4, lane L1a (docs/refactor-plan.md "Handlers", docs/packets/recipe.md).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// FriendBase 0x4D (u8 sub): the friends window. The client sends only the window-settings report
    /// (<see cref="FriendUpdateExtraInfos"/>, sub 0x0B, on world entry); it is logged and answered with nothing. Friend
    /// changes come as Command subs (their handler methods in <see cref="CommandHandler"/>'s part file
    /// Social/CommandHandler.Social.cs). Any other sub reaches the family's
    /// fallback and is logged the same way, as the family's one legacy handler logged every sub.
    /// </summary>
    [ZoneFamily(ZoneBase.Friend)]
    public static class FriendHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>FriendUpdateExtraInfos (0x4D sub 0x0B): logged.</summary>
        [ZoneMessageHandler]
        public static void UpdateExtraInfos(WorldSession session, FriendUpdateExtraInfos report)
            => Logged(session, FriendSub.UpdateExtraInfos, report.Tail);

        /// <summary>Any other FriendBase sub from the client: logged.</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message) => Logged(session, message.Sub, message.Body.ToArray());

        private static void Logged(WorldSession session, uint sub, byte[] body)
            => log.Debug($"Friend packet 0x{sub:X2} from {session.Player.CharacterName}: {BitConverter.ToString(body)}");
    }
}
