// MailBase 0xF8 sub 0x11 (S→C): MailConsumeAttachmentResponse (rewrite Phase 4, lane L1b; Game/Social/Mail.cs,
// RemoteMail.cs and SocialServer/MailService.cs wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMailConsumeAttachmentResponse (cMailPacketIdConsumeAttachmentResponse), 0xF8 sub 0x11, S→C [P class and number;
    /// 0.589 reader FUN_1432c73a0, 0.695 FUN_1433741d0]: one per attachment of a <see cref="MailConsumeAttachmentRequest"/>;
    /// the reading window removes the attachment with that id (FUN_14358abb0). Layout: <c>{u64 mail, u64 attachment, u32
    /// result}</c>. Sent by the world (Game/Social/Mail.cs, RemoteMail.cs) and the social service
    /// (SocialServer/MailService.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Mail, MailSub.ConsumeAttachmentResponse, Direction.ToClient)]
    public sealed class MailConsumeAttachmentResponse : ZoneMessage
    {
        public ulong MailId { get; set; }

        /// <summary>The attachment (its slot + 1; the request's id when nothing was found).</summary>
        public ulong AttachmentId { get; set; }
        public uint Result { get; set; }

        public override void Read(GamePacketReader reader)
        {
            MailId = reader.ReadU64();
            AttachmentId = reader.ReadU64();
            Result = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(MailId);
            writer.WriteU64(AttachmentId);
            writer.WriteU32(Result);
        }
    }
}
