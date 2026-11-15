// GroupsBase 0x2B sub 5 (C→S): the leader removes a member (rewrite Phase 4, lane L1a; the world's
// Game/Social/Groups.cs and the social service read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketKick, 0x2B sub 5, C→S (the 0.695 and 0.589 clients' writers) [P]: "/party kick
    /// Name" and the party frame's Kick. Layout: <c>{u32 1, u32 0, u64 kicker, u64 kicked, u8}</c>; only the kicked
    /// member was ever read, the u8 and anything after it are kept as <see cref="Tail"/>. Lenient, as the server always
    /// read it: a body shorter than the four fields (24 bytes) sets <see cref="ZoneMessage.Truncated"/> and kicks
    /// nobody. With the social service the world hands the bytes the client sent on (<see cref="ZoneMessage.Source"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.Kick, Direction.ToServer)]
    public sealed class GroupKick : ZoneMessage
    {
        public uint Type { get; set; }
        public uint Code { get; set; }
        public ulong Kicker { get; set; }
        public ulong Kicked { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the 4 fields a short body held (Read's chain stops at the first that does not fit),
        /// kept for <see cref="Write"/> when <see cref="ZoneMessage.Truncated"/>.</summary>
        private int fieldsRead = 4;

        public override void Read(GamePacketReader reader)
        {
            uint type = 0, code = 0;
            ulong kicker = 0, kicked = 0;
            // The old reader's chain (a failed TryRead consumes nothing, so it stops there), counting the fields read.
            fieldsRead = !reader.TryReadU32(out type) ? 0 : !reader.TryReadU32(out code) ? 1
                : !reader.TryReadU64(out kicker) ? 2 : !reader.TryReadU64(out kicked) ? 3 : 4;
            Truncated = fieldsRead < 4;
            Type = type;
            Code = code;
            Kicker = kicker;
            Kicked = kicked;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: only the fields Read got before the chain stopped, then the Tail (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            int fields = Truncated ? fieldsRead : 4;
            if (fields > 0)
                writer.WriteU32(Type);
            if (fields > 1)
                writer.WriteU32(Code);
            if (fields > 2)
                writer.WriteU64(Kicker);
            if (fields > 3)
                writer.WriteU64(Kicked);
            writer.WriteBytes(Tail);
        }
    }
}
