// MailHandler.cs: the Mail 0xF8 handlers; split out of MiscHandler in rewrite step H3a (docs/refactor-plan.md
// "Handlers"), the family's handler class with its packet models since rewrite Phase 4, lane L1b (docs/packets/recipe.md).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// MailBase 0xF8 (u32 sub): the inbox, compose and attachments (see <see cref="Game.Social.Mail"/>), through the social
    /// service seam (<see cref="Game.Social.SocialServices"/>: the world's own mailboxes, or the zone's part of the social
    /// service's, Game/Social/RemoteMail).
    /// </summary>
    [ZoneFamily(ZoneBase.Mail)]
    public static class MailHandler
    {
        /// <summary>MailInboxListRequest (0xF8 sub 7): Open Inbox.</summary>
        [ZoneMessageHandler]
        public static void Inbox(WorldSession session, MailInboxListRequest request)
            => Game.Social.SocialServices.Service.MailInbox(session.Player, request);

        /// <summary>MailComposeRequest (0xF8 sub 1): send a mail.</summary>
        [ZoneMessageHandler]
        public static void Compose(WorldSession session, MailComposeRequest request)
            => Game.Social.SocialServices.Service.MailCompose(session.Player, request);

        /// <summary>MailReadMsgRequest (0xF8 sub 9): open a message.</summary>
        [ZoneMessageHandler]
        public static void Read(WorldSession session, MailReadMsgRequest request)
            => Game.Social.SocialServices.Service.MailRead(session.Player, request);

        /// <summary>MailDeleteMsgRequest (0xF8 sub 0xB).</summary>
        [ZoneMessageHandler]
        public static void Delete(WorldSession session, MailDeleteMsgRequest request)
            => Game.Social.SocialServices.Service.MailDelete(session.Player, request);

        /// <summary>MailConsumeAttachmentRequest (0xF8 sub 0x10): take attachments.</summary>
        [ZoneMessageHandler]
        public static void TakeAttachments(WorldSession session, MailConsumeAttachmentRequest request)
            => Game.Social.SocialServices.Service.MailTakeAttachments(session.Player, request);

        /// <summary>MailAttachItemToComposeRequest (0xF8 sub 0x15): a stack dragged onto a compose slot.</summary>
        [ZoneMessageHandler]
        public static void Attach(WorldSession session, MailAttachItemToComposeRequest request)
            => Game.Social.SocialServices.Service.MailAttach(session.Player, request);

        /// <summary>Every other MailBase sub: counted and logged (the old switch's default).</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Game.Social.SocialServices.Service.MailUnanswered(session.Player, message);
    }
}
