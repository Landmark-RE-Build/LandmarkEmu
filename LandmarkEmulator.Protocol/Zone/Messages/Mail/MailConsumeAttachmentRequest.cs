// MailBase 0xF8 sub 0x10 (C→S): MailConsumeAttachmentRequest (rewrite Phase 4, lane L1b; Game/Social/Mail.cs,
// RemoteMail.cs and SocialServer/MailService.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMailConsumeAttachmentRequest (cMailPacketIdConsumeAttachmentRequest), 0xF8 sub 0x10, C→S [P class and number;
    /// 0.589 writer FUN_14358c180, Lua Mail.RetrieveAttachment / RetrieveAllAttachments / PayCashOnDelivery]: take one
    /// attachment of a message (or all: id 0; paying cash on delivery is taking its entry by id). Layout:
    /// <c>{u64 mail, u64 attachment, u8}</c>; the server reads the two ids, so the client's trailing u8 (meaning open,
    /// OPEN-LEADS) is part of the <see cref="Tail"/> with any other byte that follows. Answered with one
    /// <see cref="MailConsumeAttachmentResponse"/> per attachment. Handled by WorldServer Network/Handlers/Social/MailHandler
    /// (Game/Social/Mail.cs; with a remote social service handed on whole to SocialServer/MailService.cs, which reads the
    /// same model). Strict, as the server always read it (a short body was dropped with a warning).
    /// </summary>
    [ZoneMessage(ZoneBase.Mail, MailSub.ConsumeAttachmentRequest, Direction.ToServer)]
    public sealed class MailConsumeAttachmentRequest : ZoneMessage
    {
        /// <summary>The message.</summary>
        public ulong MailId { get; set; }

        /// <summary>The attachment (its slot + 1), 0 = all of them.</summary>
        public ulong AttachmentId { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            MailId = reader.ReadU64();
            AttachmentId = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(MailId);
            writer.WriteU64(AttachmentId);
            writer.WriteBytes(Tail);
        }
    }
}
