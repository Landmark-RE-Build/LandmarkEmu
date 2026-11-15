// MailBase 0xF8 sub 0xA (S→C): MailReadMsgResponse (rewrite Phase 4, lane L1b; Game/Social/Mail.SendRead wrote it by
// hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMailReadMsgResponse (cMailPacketIdReadMsgResponse), 0xF8 sub 0xA, S→C [P class and number; 0.589 reader
    /// FUN_1432c77e0, 0.695 FUN_143374610]: opens the reading window (Lua ReadEmailMessage). Layout: <c>{u64 id, u32 result,
    /// u32 kind}</c>, and only on success (result 0) <c>{u64 sender, NameBlock sender name, str subject, str body, u64 sent,
    /// u32, u32 n × attachment, u32 n + n bytes}</c> (<see cref="MailReadAttachment"/>). A failure (0x14 message not found,
    /// 0x15 mail service unavailable) ends after the kind, which the server sends as 0 then. The u32 after the sent time is
    /// always 1 from the server (meaning open, OPEN-LEADS); the counted bytes at the end are HTML (always empty). Written by
    /// the zone for the local and the remote mailboxes alike (the item records need the game's item tables:
    /// Game/Social/Mail.SendRead).
    /// </summary>
    [ZoneMessage(ZoneBase.Mail, MailSub.ReadMsgResponse, Direction.ToClient)]
    public sealed class MailReadMsgResponse : ZoneMessage
    {
        public ulong MailId { get; set; }

        /// <summary>0 = success; anything else ends the packet after <see cref="Kind"/>.</summary>
        public uint Result { get; set; }

        /// <summary>The kind flags (0 = player mail).</summary>
        public uint Kind { get; set; }

        public ulong SenderGuid { get; set; }
        public NameBlock SenderName { get; set; } = new();
        public string Subject { get; set; } = "";
        public string Body { get; set; } = "";

        /// <summary>Sent, Unix seconds.</summary>
        public ulong SentAt { get; set; }

        /// <summary>Always 1 from the server; meaning open (OPEN-LEADS).</summary>
        public uint Unknown0 { get; set; } = 1;

        public List<MailReadAttachment> Attachments { get; set; } = new();

        /// <summary>The counted HTML bytes at the end (always empty from the server).</summary>
        public byte[] Html { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            MailId = reader.ReadU64();
            Result = reader.ReadU32();
            Kind = reader.ReadU32();
            if (Result != 0)
                return;
            SenderGuid = reader.ReadU64();
            SenderName = reader.ReadRecord<NameBlock>();
            Subject = reader.ReadStr();
            Body = reader.ReadStr();
            SentAt = reader.ReadU64();
            Unknown0 = reader.ReadU32();
            Attachments = reader.ReadRecords<MailReadAttachment>(12);
            Html = reader.ReadBytes(reader.ReadU32());
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(MailId);
            writer.WriteU32(Result);
            writer.WriteU32(Kind);
            if (Result != 0)
                return;
            writer.WriteU64(SenderGuid);
            writer.WriteRecord(SenderName);
            writer.WriteStr(Subject);
            writer.WriteStr(Body);
            writer.WriteU64(SentAt);
            writer.WriteU32(Unknown0);
            writer.WriteRecords(Attachments);
            writer.WriteU32((uint)Html.Length);
            writer.WriteBytes(Html);
        }
    }
}
