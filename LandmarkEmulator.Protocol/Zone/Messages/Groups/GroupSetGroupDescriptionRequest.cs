// GroupsBase 0x2B sub 9 (C→S): the leader's party description (rewrite Phase 4, lane L1a; the world's
// Game/Social/Groups.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketSetGroupDescription as the client sends it, 0x2B sub 9, C→S (the 0.695 and 0.589
    /// clients' writers) [P]: "/party lfmoptions". Layout: <c>{u32 mode (1 request), u32 code, string description}</c>;
    /// anything after it is kept as <see cref="Tail"/>. Lenient, as the server always read it: a body the three reads
    /// fail on sets <see cref="ZoneMessage.Truncated"/> with an empty <see cref="Description"/> (every byte after the last
    /// field read whole goes to <see cref="Tail"/>). The reads run inside a try / catch exactly as the old hand-written
    /// reader did (the reader throws on a short body or a string length past the end), so the same exceptions are
    /// thrown and caught. The answer is <see cref="GroupSetGroupDescription"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.SetGroupDescription, Direction.ToServer)]
    public sealed class GroupSetGroupDescriptionRequest : ZoneMessage
    {
        public uint Mode { get; set; }
        public uint Code { get; set; }
        public string Description { get; set; } = "";
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the three fields Read got before a read failed (the description counts only when it was
        /// read whole), kept for <see cref="Write"/> when <see cref="ZoneMessage.Truncated"/>.</summary>
        private int fieldsRead = 3;

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            fieldsRead = 0;
            try
            {
                Mode = reader.ReadU32();
                fieldsRead = 1;
                Code = reader.ReadU32();
                fieldsRead = 2;
                Description = reader.ReadStr();
                fieldsRead = 3;
            }
            catch (Exception)
            {
                Truncated = true;
                Description = "";
                // A failed string read may have taken its length prefix: step back to the end of the last field read,
                // so the Tail holds every byte that is not a field.
                reader.ReverseBytePosition((int)(start - reader.BytesRemaining) - 4 * fieldsRead);
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: only the fields Read got before the failure, then the Tail (the mirror of Read on a short body,
            // docs/packets/recipe.md "Strict or lenient").
            int fields = Truncated ? fieldsRead : 3;
            if (fields > 0)
                writer.WriteU32(Mode);
            if (fields > 1)
                writer.WriteU32(Code);
            if (fields > 2)
                writer.WriteStr(Description);
            writer.WriteBytes(Tail);
        }
    }
}
