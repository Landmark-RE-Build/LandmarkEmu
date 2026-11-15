// MailBase 0xF8 sub 0x14 (S→C): MailEnableWindow (rewrite Phase 4, lane L1b; Game/Social/Mail.OpenFor wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMailEnableWindow (cMailPacketIdEnableWindow), 0xF8 sub 0x14, S→C [P class and number]: makes the client request
    /// its inbox and open the Inbox window (what a mailbox prop sends). Layout: <c>{u64 mailbox}</c>; the server sends the
    /// player's guid. Sent by the world (Game/Social/Mail.OpenFor, from the mailbox interaction).
    /// </summary>
    [ZoneMessage(ZoneBase.Mail, MailSub.EnableWindow, Direction.ToClient)]
    public sealed class MailEnableWindow : ZoneMessage
    {
        public ulong Mailbox { get; set; }

        public override void Read(GamePacketReader reader) => Mailbox = reader.ReadU64();

        public override void Write(GamePacketWriter writer) => writer.WriteU64(Mailbox);
    }
}
