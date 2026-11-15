// MailBase 0xF8 sub 0x5 (S→C): MailComposeResponse (rewrite Phase 4, lane L1b; Game/Social/Mail.cs and
// SocialServer/MailService.cs wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMailComposeResponse (cMailPacketIdComposeResponse), 0xF8 sub 0x5, S→C [P class and number; 0.589 reader
    /// FUN_1432c8190, 0.695 FUN_143374fc0]: the answer to <see cref="MailComposeRequest"/>. Layout: <c>{u32 result,
    /// NameBlock name}</c>, the name only for results 1 (unable to find user) and 0xD (too much mail in the inbox): which name
    /// failed, sent as the first name. Result codes are the client's (text table at 0x14521a980). Sent by the world
    /// (Game/Social/Mail.cs, RemoteMail.cs) and the social service (SocialServer/MailService.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Mail, MailSub.ComposeResponse, Direction.ToClient)]
    public sealed class MailComposeResponse : ZoneMessage
    {
        /// <summary>The results that carry <see cref="Name"/>: 1 unable to find user, 0xD too much mail in the inbox.</summary>
        public const uint UserNotFound = 1, InboxFull = 0xD;

        public uint Result { get; set; }

        /// <summary>The name that failed (results 1 and 0xD only).</summary>
        public NameBlock Name { get; set; } = new();

        /// <summary>Does this result carry a name?</summary>
        public static bool HasName(uint result) => result is UserNotFound or InboxFull;

        /// <summary>The answer the server sends: the result, and for 1 / 0xD the name (null: empty) as the first name.</summary>
        public static MailComposeResponse Of(uint result, string name = null)
            => new() { Result = result, Name = new NameBlock { First = HasName(result) ? name ?? "" : "" } };

        public override void Read(GamePacketReader reader)
        {
            Result = reader.ReadU32();
            Name = HasName(Result) ? reader.ReadRecord<NameBlock>() : new NameBlock();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Result);
            if (HasName(Result))
                writer.WriteRecord(Name);
        }
    }
}
