// MailBase 0xF8 sub 0x7 (C→S): MailInboxListRequest (rewrite Phase 4, lane L1b; Game/Social/Mail.cs and RemoteMail.cs
// took it by its sub alone).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMailInboxListRequest (cMailPacketIdInboxListRequest), 0xF8 sub 0x7, C→S [P class and number; 0.589 sub 6]:
    /// Notifications → Open Inbox, or the client's answer to <see cref="MailEnableWindow"/>. The server never read a body:
    /// whatever follows the sub is the <see cref="Tail"/>. Answered with <see cref="MailInboxListResponse"/>. Handled by
    /// WorldServer Network/Handlers/Social/MailHandler (Game/Social/Mail.cs; with a remote social service handed on whole
    /// to SocialServer/MailService.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Mail, MailSub.InboxListRequest, Direction.ToServer)]
    public sealed class MailInboxListRequest : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
