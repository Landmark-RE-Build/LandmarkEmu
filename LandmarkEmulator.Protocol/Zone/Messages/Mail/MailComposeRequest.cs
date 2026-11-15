// MailBase 0xF8 sub 0x1 (C→S): MailComposeRequest (rewrite Phase 4, lane L1b; Game/Social/Mail.ReadCompose read it by
// hand, interleaved with its checks).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMailComposeRequest (cMailPacketIdComposeRequest), 0xF8 sub 0x1, C→S [P class and number; built by 0.589
    /// FUN_14358c2e0 from the compose window]: send a mail. Layout: <c>{u64 toGuid, u32 n × NameBlock to, u32 m × NameBlock
    /// (unused), str subject, str body, u32 k × attachment}</c> (<see cref="MailComposeAttachment"/>). Answered with
    /// <see cref="MailComposeResponse"/>. Handled by WorldServer Network/Handlers/Social/MailHandler (Game/Social/Mail.cs;
    /// with a remote social service the zone checks it and hands ComposeRequestStage2 on, Game/Social/RemoteMail.cs).
    /// <list type="bullet">
    /// <item><see cref="ToGuid"/>, the data source's "ToGuid" (FUN_14363b170 → packet +0x18): 0 for the mail window, the site
    /// owner's guid for the walk-on window's Feedback button (ClaimFeedback.as sets ToGuid and no "To" names).</item>
    /// <item>The client splits the "To" text on ' ', ';' and ',' (FUN_143638a10) and writes one name block per piece, an
    /// empty "To" as one empty block.</item>
    /// </list>
    /// <para>The read is the server's, kept exactly (the old reader's checks decided how far it read): at most
    /// <see cref="MaxToRead"/> "To" blocks and <see cref="MaxCopiesRead"/> blocks of the second list are read, whatever
    /// the counts say (the bytes after them are read as what follows); the attachment count is read only when four bytes
    /// are left (lenient: fewer, and the body is <see cref="ZoneMessage.Truncated"/>, with no attachments; the bytes left
    /// are the <see cref="Tail"/>); attachments are read only for a count up to <see cref="MaxAttachmentsRead"/> (the
    /// window's slots), and stop after an entry of an unknown type. Everything not read is the Tail. A body that runs out
    /// anywhere else throws (the dispatcher drops it, as the old reader's exception did).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Mail, MailSub.ComposeRequest, Direction.ToServer)]
    public sealed class MailComposeRequest : ZoneMessage
    {
        /// <summary>Most "To" blocks read; most blocks of the second list read; the largest attachment count whose entries are read.</summary>
        public const uint MaxToRead = 64, MaxCopiesRead = 5, MaxAttachmentsRead = 4;

        /// <summary>The recipient by guid (the Feedback button), 0 from the mail window.</summary>
        public ulong ToGuid { get; set; }

        /// <summary>The "To" name blocks read.</summary>
        public List<NameBlock> To { get; set; } = new();

        /// <summary>The second list's name blocks read (not used by the server).</summary>
        public List<NameBlock> Copies { get; set; } = new();

        public string Subject { get; set; } = "";
        public string Body { get; set; } = "";

        /// <summary>The attachments read (the last one may be of a type whose layout is not known).</summary>
        public List<MailComposeAttachment> Attachments { get; set; } = new();
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        // The counts as they came, for Write (a count above the read caps, or an attachment read that stopped early).
        private uint toCount, copyCount, attachmentCount;
        private int toRead = -1, copiesRead = -1, attachmentsRead = -1;

        /// <summary>The attachment count on the wire (0 when the body had none).</summary>
        public uint AttachmentCount => attachmentsRead >= 0 && attachmentsRead == Attachments.Count ? attachmentCount : (uint)Attachments.Count;

        public override void Read(GamePacketReader reader)
        {
            ToGuid = reader.ReadU64();
            To = ReadNames(reader, MaxToRead, out toCount);
            toRead = To.Count;
            Copies = ReadNames(reader, MaxCopiesRead, out copyCount);
            copiesRead = Copies.Count;
            Subject = reader.ReadStr();
            Body = reader.ReadStr();
            Attachments = new List<MailComposeAttachment>();
            attachmentsRead = -1;
            if (!reader.TryReadU32(out attachmentCount))
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            if (attachmentCount <= MaxAttachmentsRead)
                for (uint i = 0; i < attachmentCount; i++)
                {
                    MailComposeAttachment attachment = reader.ReadRecord<MailComposeAttachment>();
                    Attachments.Add(attachment);
                    if (!attachment.IsKnown)
                        break;
                }
            attachmentsRead = Attachments.Count;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(ToGuid);
            WriteNames(writer, To, toRead == To.Count ? toCount : (uint)To.Count);
            WriteNames(writer, Copies, copiesRead == Copies.Count ? copyCount : (uint)Copies.Count);
            writer.WriteStr(Subject);
            writer.WriteStr(Body);
            if (!Truncated)
            {
                writer.WriteU32(AttachmentCount);
                foreach (MailComposeAttachment attachment in Attachments)
                    writer.WriteRecord(attachment);
            }
            writer.WriteBytes(Tail);
        }

        private static List<NameBlock> ReadNames(GamePacketReader reader, uint max, out uint count)
        {
            count = reader.ReadU32();
            var names = new List<NameBlock>();
            for (uint i = 0; i < count && i < max; i++)
                names.Add(reader.ReadRecord<NameBlock>());
            return names;
        }

        private static void WriteNames(GamePacketWriter writer, List<NameBlock> names, uint count)
        {
            writer.WriteU32(count);
            foreach (NameBlock name in names)
                writer.WriteRecord(name);
        }
    }
}
