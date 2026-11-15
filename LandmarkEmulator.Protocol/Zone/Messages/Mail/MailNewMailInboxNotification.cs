// MailBase 0xF8 sub 0xF (S→C): MailNewMailInboxNotification (rewrite Phase 4, lane L1b; Game/Social/Mail.cs and
// SocialServer/MailService.cs wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMailNewMailInboxNotification (cMailPacketIdNewMailInboxNotification), 0xF8 sub 0xF, S→C [P class and number;
    /// 0.695 reader FUN_1433752c0]: new mail arrived. Layout: <c>{u16 count}</c>. The client needs the count (an empty body is
    /// dropped: no prompt, no inbox refresh), shows "You have [count] message(s)" (texts 562631 / 562632) and requests an
    /// open inbox again [P]. The count is the messages just delivered to that recipient [I] (the world sends 1). Sent by the
    /// world (Game/Social/Mail.cs) and the social service (SocialServer/MailService.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Mail, MailSub.NewMailInboxNotification, Direction.ToClient)]
    public sealed class MailNewMailInboxNotification : ZoneMessage
    {
        public ushort Count { get; set; } = 1;

        public override void Read(GamePacketReader reader) => Count = reader.ReadU16();

        public override void Write(GamePacketWriter writer) => writer.WriteU16(Count);
    }
}
