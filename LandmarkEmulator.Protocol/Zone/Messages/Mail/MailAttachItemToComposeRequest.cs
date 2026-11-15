// MailBase 0xF8 sub 0x15 (C→S): MailAttachItemToComposeRequest (rewrite Phase 4, lane L1b; Game/Social/Mail.cs read it
// by hand at fixed offsets).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMailAttachItemToComposeRequest (cMailPacketIdAttachItemToComposeRequest), 0xF8 sub 0x15, C→S [P class and
    /// number; 0.589 writer FUN_14358baa0, from Lua Mail.AttachItemToCompose when an item is dragged onto a compose slot]:
    /// may this stack go into the compose window? Layout: <c>{u32 type (1 = bag item), u64, u32 bag slot, u32 count,
    /// u32 container, u8}</c> (25 bytes); the u64 and the last byte (a bool on the client's side) are not used by the
    /// server, meanings open (OPEN-LEADS). Answered with <see cref="MailAttachItemToComposeResponse"/>, which echoes this
    /// body as it came. Handled by WorldServer Network/Handlers/Social/MailHandler (Game/Social/Mail.Attach, in the zone also
    /// with a remote social service).
    /// <para>Lenient, as the server read it: a body shorter than <see cref="Size"/> is <see cref="ZoneMessage.Truncated"/>
    /// (answered "attachment is invalid") and all of it is the <see cref="Tail"/>; bytes after a full body are the Tail
    /// too. The last byte is kept as a byte, so the echo gives back any value the client sent.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Mail, MailSub.AttachItemToComposeRequest, Direction.ToServer)]
    public sealed class MailAttachItemToComposeRequest : ZoneMessage
    {
        /// <summary>The fields' size: a shorter body is not read.</summary>
        public const uint Size = 25;

        /// <summary>1 = an item of the bag (the only kind the server attaches).</summary>
        public uint Type { get; set; }

        /// <summary>Not used by the server; meaning open (OPEN-LEADS).</summary>
        public ulong Unknown0 { get; set; }

        /// <summary>The stack's slot in <see cref="Container"/>.</summary>
        public uint Slot { get; set; }

        /// <summary>How many of the stack.</summary>
        public uint Count { get; set; }

        /// <summary>The container the stack is in.</summary>
        public uint Container { get; set; }

        /// <summary>A bool on the client's side, not used by the server; meaning open (OPEN-LEADS).</summary>
        public byte Unknown1 { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < Size)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Type = reader.ReadU32();
            Unknown0 = reader.ReadU64();
            Slot = reader.ReadU32();
            Count = reader.ReadU32();
            Container = reader.ReadU32();
            Unknown1 = reader.ReadU8();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(Type);
                writer.WriteU64(Unknown0);
                writer.WriteU32(Slot);
                writer.WriteU32(Count);
                writer.WriteU32(Container);
                writer.WriteU8(Unknown1);
            }
            writer.WriteBytes(Tail);
        }
    }
}
