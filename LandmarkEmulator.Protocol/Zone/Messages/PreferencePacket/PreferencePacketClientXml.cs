// PreferencePacket 0x03 (C→S): the client's preference document (rewrite Phase 5 wave D, lane L10, the per-family recipe
// in docs/packets/recipe.md; a legacy raw-body model before, read by hand in Game/Characters/Preferences.cs).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PreferencePacketClientXml, zone opcode 0x03 (no sub: the kind is the first field), C→S. Writer FUN_142c13420
    /// (0.695): u16 opcode 3 (+0x08), u32 kind (+0x10, always 1), then the IString at +0x18 as u32 length + that many
    /// characters, no terminator (FUN_142d4b510) [P]. Layout: <c>{u32 kind, u32 length, char[length] xml}</c>, the same as
    /// the server's <see cref="BasePreference"/>.
    /// <para>Lenient, as the server always read it: a body shorter than the kind and the length (8 bytes) reads with
    /// <see cref="ZoneMessage.Truncated"/> set and is kept whole in <see cref="Xml"/>, so Game.Characters.Preferences
    /// logs its "Short preference packet" debug line with those bytes after its <c>characterId == 0</c> check, as the
    /// byte reader did. Otherwise everything after the length is <see cref="Xml"/>, whatever the length field says, and
    /// Preferences checks the kind, the length against those bytes and the document's start, as before.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.PreferencePacket, Direction.ToServer)]
    public sealed class PreferencePacketClientXml : ZoneMessage
    {
        /// <summary>The document's kind (1 from the client).</summary>
        public uint Kind { get; set; }

        /// <summary>The length field: the number of characters the client says follow (checked against <see cref="Xml"/>).</summary>
        public uint Length { get; set; }

        /// <summary>Every byte after the length field: the document's characters in a well-formed packet. A
        /// <see cref="ZoneMessage.Truncated"/> body (under 8 bytes) is all here, as sent.</summary>
        public byte[] Xml { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            // Lenient (see the summary): a body without the kind and the length is kept whole for the handler's debug line.
            if (reader.BytesRemaining < 8)
            {
                Truncated = true;
                Xml = reader.ReadToEnd();
                return;
            }
            Kind = reader.ReadU32();
            Length = reader.ReadU32();
            Xml = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed only the short body, kept in Xml, so Write gives back only that (the mirror of Read
            // on a short body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU32(Kind);
                writer.WriteU32(Length);
            }
            writer.WriteBytes(Xml);
        }
    }
}
