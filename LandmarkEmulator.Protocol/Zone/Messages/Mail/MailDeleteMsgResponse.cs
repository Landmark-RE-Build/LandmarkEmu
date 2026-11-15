// MailBase 0xF8 sub 0xC (S→C): MailDeleteMsgResponse (rewrite Phase 4, lane L1b; Game/Social/Mail.cs, RemoteMail.cs and
// SocialServer/MailService.cs wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMailDeleteMsgResponse (cMailPacketIdDeleteMsgResponse), 0xF8 sub 0xC, S→C [P class and number]: the answer to
    /// <see cref="MailDeleteMsgRequest"/>. Layout: <c>{u64 mail, u32 result}</c> (0 deleted, 0x14 message not found, 0x17 mail
    /// service unavailable). Sent by the world (Game/Social/Mail.cs, RemoteMail.cs) and the social service
    /// (SocialServer/MailService.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Mail, MailSub.DeleteMsgResponse, Direction.ToClient)]
    public sealed class MailDeleteMsgResponse : ZoneMessage
    {
        public ulong MailId { get; set; }
        public uint Result { get; set; }

        public override void Read(GamePacketReader reader)
        {
            MailId = reader.ReadU64();
            Result = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(MailId);
            writer.WriteU32(Result);
        }
    }
}
