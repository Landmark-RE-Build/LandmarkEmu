// One message of PacketMailInboxListResponse (rewrite Phase 4, lane L1b; Game/Social/Mail.cs and
// SocialServer/MailService.cs wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One inbox row of <see cref="MailInboxListResponse"/>, the client's MailData (0.589 reader FUN_1432c6f60) [P]:
    /// <c>{u64 id, u64 sender, NameBlock sender name, str subject, str body, u64 sent, u32 read, u16 attachments, u32 kind}</c>.
    /// The sent time is Unix seconds (the window shows the days until it expires, client constant Mail.ExpireTimeMinutes);
    /// kind 0 = player mail, 1 / 2 / 4 / 8 / 0xF0 / 0x1000 are system kinds whose sender, subject and body the client
    /// writes itself; the sender's name goes as the first name.
    /// </summary>
    public sealed class MailData : IZoneRecord
    {
        /// <summary>The smallest row: the fixed fields, an empty name block and two empty strings.</summary>
        public const uint MinimumSize = 62;

        public ulong Id { get; set; }
        public ulong SenderGuid { get; set; }
        public NameBlock SenderName { get; set; } = new();
        public string Subject { get; set; } = "";
        public string Body { get; set; } = "";

        /// <summary>Sent, Unix seconds.</summary>
        public ulong SentAt { get; set; }

        /// <summary>1 = read.</summary>
        public uint IsRead { get; set; }

        /// <summary>The attachments still to take.</summary>
        public ushort AttachmentCount { get; set; }

        /// <summary>The kind flags (0 = player mail).</summary>
        public uint Kind { get; set; }

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU64();
            SenderGuid = reader.ReadU64();
            SenderName = reader.ReadRecord<NameBlock>();
            Subject = reader.ReadStr();
            Body = reader.ReadStr();
            SentAt = reader.ReadU64();
            IsRead = reader.ReadU32();
            AttachmentCount = reader.ReadU16();
            Kind = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Id);
            writer.WriteU64(SenderGuid);
            writer.WriteRecord(SenderName);
            writer.WriteStr(Subject);
            writer.WriteStr(Body);
            writer.WriteU64(SentAt);
            writer.WriteU32(IsRead);
            writer.WriteU16(AttachmentCount);
            writer.WriteU32(Kind);
        }
    }
}
