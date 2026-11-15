// MailBase 0xF8 sub 0x16 (S→C): MailAttachItemToComposeResponse (rewrite Phase 4, lane L1b; Game/Social/Mail.Attach
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMailAttachItemToComposeResponse (cMailPacketIdAttachItemToComposeResponse), 0xF8 sub 0x16, S→C [P class and
    /// number; 0.589 reader FUN_1432c70e0, 0.695 FUN_143373f10]: the answer to <see cref="MailAttachItemToComposeRequest"/>.
    /// Layout: <c>{u32 result, the request's body echoed}</c>; result 0 shows the item in the slot (the items leave the bag
    /// only when the mail is sent). The echo is <see cref="Request"/> as it was read (a short request echoes its bytes as they
    /// came). Sent by the world (Game/Social/Mail.Attach).
    /// </summary>
    [ZoneMessage(ZoneBase.Mail, MailSub.AttachItemToComposeResponse, Direction.ToClient)]
    public sealed class MailAttachItemToComposeResponse : ZoneMessage
    {
        public uint Result { get; set; }

        /// <summary>The request, echoed.</summary>
        public MailAttachItemToComposeRequest Request { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Result = reader.ReadU32();
            Request = new MailAttachItemToComposeRequest();
            Request.Read(reader);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Result);
            Request.Write(writer);
        }
    }
}
