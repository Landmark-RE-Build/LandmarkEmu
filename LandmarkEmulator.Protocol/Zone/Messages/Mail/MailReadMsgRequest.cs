// MailBase 0xF8 sub 0x9 (C→S): MailReadMsgRequest (rewrite Phase 4, lane L1b; Game/Social/Mail.cs, RemoteMail.cs and
// SocialServer/MailService.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMailReadMsgRequest (cMailPacketIdReadMsgRequest), 0xF8 sub 0x9, C→S [P class and number]: the player opened a
    /// message in the inbox. Layout: <c>{u64 mail}</c>. Answered with <see cref="MailReadMsgResponse"/>. Handled by WorldServer
    /// Network/Handlers/Social/MailHandler (Game/Social/Mail.cs; with a remote social service handed on whole to
    /// SocialServer/MailService.cs, which reads the same model). Strict, as the server always read it (a short body was
    /// dropped with a warning); bytes after the field were never read and are the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Mail, MailSub.ReadMsgRequest, Direction.ToServer)]
    public sealed class MailReadMsgRequest : ZoneMessage
    {
        /// <summary>The message.</summary>
        public ulong MailId { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            MailId = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(MailId);
            writer.WriteBytes(Tail);
        }
    }
}
