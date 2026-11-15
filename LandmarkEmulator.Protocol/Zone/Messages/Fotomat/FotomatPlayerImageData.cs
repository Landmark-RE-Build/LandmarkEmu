// Fotomat 0x98 sub 3 (S→C): a character's portrait or headshot (rewrite Phase 5 wave D1, lane L8; before, written by hand
// in Game/Characters/Portraits.cs and the commerce service's ClientPackets.PlayerImageData).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerImageData, FotomatBase 0x98 sub 3 (the i16 sub's low byte), S→C [P] (reader FUN_142ebab00: u16 opcode, i16
    /// sub, ...; handler FUN_142ebd850): <c>{u8 sub high byte (0), u64 character, str kind, bool, appearance block
    /// (<see cref="FotomatAppearance"/>), u32 n + the image (FUN_142b9ab00)}</c>. A non-empty image goes into the client's
    /// portrait / headshot cache for that character. Sent by Game/Characters/Portraits (in process) and the commerce
    /// service's PortraitService, both through <see cref="Of"/>, with an empty appearance block.
    /// <para>The sub was once written as four bytes: a <c>short</c> passed to GamePacketWriter.Write picks the <c>int</c>
    /// overload, which shifted every field after it (fixed 2026-10-16); the high byte is its own field here.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Fotomat, FotomatSub.PlayerImageData, Direction.ToClient)]
    public sealed class FotomatPlayerImageData : ZoneMessage
    {
        /// <summary>The i16 sub's high byte (0); the header holds the low byte.</summary>
        public byte SubHigh { get; set; }

        /// <summary>The character the image is of.</summary>
        public ulong Character { get; set; }

        /// <summary>"Portrait" or "Headshot".</summary>
        public string Kind { get; set; } = "";

        /// <summary>[?] The bool after the kind (the server always sends true).</summary>
        public bool Unknown0 { get; set; } = true;

        /// <summary>The character's appearance (the server sends the empty block).</summary>
        public FotomatAppearance Appearance { get; set; } = new();

        /// <summary>The image file (PNG).</summary>
        public byte[] Image { get; set; } = Array.Empty<byte>();

        /// <summary>The packet both senders build: the image of <paramref name="character"/>, an empty appearance block.</summary>
        public static FotomatPlayerImageData Of(ulong character, string kind, byte[] image)
            => new() { Character = character, Kind = kind, Image = image };

        public override void Read(GamePacketReader reader)
        {
            SubHigh = reader.ReadU8();
            Character = reader.ReadU64();
            Kind = reader.ReadStr();
            Unknown0 = reader.ReadBool();
            Appearance = reader.ReadRecord<FotomatAppearance>();
            Image = reader.ReadBytes(reader.ReadU32());
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU8(SubHigh);
            writer.WriteU64(Character);
            writer.WriteStr(Kind);
            writer.WriteBool(Unknown0);
            writer.WriteRecord(Appearance);
            writer.WriteU32((uint)Image.Length);
            writer.WriteBytes(Image);
        }
    }
}
