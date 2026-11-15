// MailBase 0xF8 sub 0x8 (S→C): MailInboxListResponse (rewrite Phase 4, lane L1b; Game/Social/Mail.cs, RemoteMail.cs and
// SocialServer/MailService.cs wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMailInboxListResponse (cMailPacketIdInboxListResponse), 0xF8 sub 0x8, S→C [P class and number; 0.589 reader
    /// FUN_1432c75d0, 0.695 FUN_143374400]: the inbox, newest first. Layout: <c>{u32 list type, u64 owner, u16 flags, u32 n ×
    /// MailData}</c> (<see cref="MailData"/>). The list type is 0, or 0x13 "mail service unavailable" (the client's dispatcher
    /// FUN_1432c9770 case 7 tests it; the inbox window ignores it, FUN_14358a7d0); flags bit 0 = the list is complete (the
    /// window opens on it; the server always sends 1). Sent by the world (Game/Social/Mail.cs, RemoteMail.cs) and the social
    /// service (SocialServer/MailService.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Mail, MailSub.InboxListResponse, Direction.ToClient)]
    public sealed class MailInboxListResponse : ZoneMessage
    {
        /// <summary>0, or 0x13 when the mail service is unavailable.</summary>
        public uint ListType { get; set; }

        /// <summary>The inbox's owner (the player).</summary>
        public ulong Owner { get; set; }

        /// <summary>Bit 0: the list is complete.</summary>
        public ushort Flags { get; set; } = 1;

        public List<MailData> Messages { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            ListType = reader.ReadU32();
            Owner = reader.ReadU64();
            Flags = reader.ReadU16();
            Messages = reader.ReadRecords<MailData>(MailData.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(ListType);
            writer.WriteU64(Owner);
            writer.WriteU16(Flags);
            writer.WriteRecords(Messages);
        }
    }
}
