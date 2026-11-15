// GroupsBase 0x2B sub 0x10 (C→S): joining a party that looks for more (rewrite Phase 4, lane L1a; the world's
// Game/Social/Groups.cs never read its body).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketJoinLookingForMore as the client sends it, 0x2B sub 0x10, C→S (the 0.695 and
    /// 0.589 clients' writers) [P]: "/party lfmjoin N". Layout: <c>{u32 1, u32 0, u32 group id}</c>; anything after it is
    /// kept as <see cref="Tail"/>. Lenient: a body shorter than the three fields (12 bytes) sets
    /// <see cref="ZoneMessage.Truncated"/>. The server never matches anyone, so the group id is not used; the answer is
    /// <see cref="GroupJoinLookingForMore"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.JoinLookingForMore, Direction.ToServer)]
    public sealed class GroupJoinLookingForMoreRequest : ZoneMessage
    {
        public uint Type { get; set; }
        public uint Code { get; set; }
        public uint GroupId { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the 3 fields a short body held (Read's chain stops at the first that does not fit),
        /// kept for <see cref="Write"/> when <see cref="ZoneMessage.Truncated"/>.</summary>
        private int fieldsRead = 3;

        public override void Read(GamePacketReader reader)
        {
            uint type = 0, code = 0, groupId = 0;
            // The old reader's chain (a failed TryRead consumes nothing, so it stops there), counting the fields read.
            fieldsRead = !reader.TryReadU32(out type) ? 0 : !reader.TryReadU32(out code) ? 1
                : !reader.TryReadU32(out groupId) ? 2 : 3;
            Truncated = fieldsRead < 3;
            Type = type;
            Code = code;
            GroupId = groupId;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: only the fields Read got before the chain stopped, then the Tail (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            int fields = Truncated ? fieldsRead : 3;
            if (fields > 0)
                writer.WriteU32(Type);
            if (fields > 1)
                writer.WriteU32(Code);
            if (fields > 2)
                writer.WriteU32(GroupId);
            writer.WriteBytes(Tail);
        }
    }
}
