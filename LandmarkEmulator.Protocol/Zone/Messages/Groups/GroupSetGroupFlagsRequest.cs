// GroupsBase 0x2B sub 7 (C→S): the leader's party flags (rewrite Phase 4, lane L1a; the world's Game/Social/Groups.cs
// read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketSetGroupFlags as the client sends it, 0x2B sub 7, C→S (0.695 writer
    /// FUN_142ddbfd0, and the 0.589 client's) [P]: "/party partyautoon|off, lfmon|off, lfmoptions", sent only with a current
    /// group record. Layout: <c>{u32 mode (1 request), u32 code, u8 flags}</c>; anything after it is kept as
    /// <see cref="Tail"/>. Lenient, as the server always read it: a body shorter than the three fields (9 bytes) sets
    /// <see cref="ZoneMessage.Truncated"/> with <see cref="Flags"/> 0. The answer is <see cref="GroupSetGroupFlags"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.SetGroupFlags, Direction.ToServer)]
    public sealed class GroupSetGroupFlagsRequest : ZoneMessage
    {
        public uint Mode { get; set; }
        public uint Code { get; set; }
        public byte Flags { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the 3 fields a short body held (Read's chain stops at the first that does not fit),
        /// kept for <see cref="Write"/> when <see cref="ZoneMessage.Truncated"/>.</summary>
        private int fieldsRead = 3;

        public override void Read(GamePacketReader reader)
        {
            uint mode = 0, code = 0;
            byte flags = 0;
            // The old reader's chain (a failed TryRead consumes nothing, so it stops there), counting the fields read.
            fieldsRead = !reader.TryReadU32(out mode) ? 0 : !reader.TryReadU32(out code) ? 1
                : !reader.TryReadU8(out flags) ? 2 : 3;
            Truncated = fieldsRead < 3;
            Mode = mode;
            Code = code;
            Flags = flags;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: only the fields Read got before the chain stopped, then the Tail (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            int fields = Truncated ? fieldsRead : 3;
            if (fields > 0)
                writer.WriteU32(Mode);
            if (fields > 1)
                writer.WriteU32(Code);
            if (fields > 2)
                writer.WriteU8(Flags);
            writer.WriteBytes(Tail);
        }
    }
}
