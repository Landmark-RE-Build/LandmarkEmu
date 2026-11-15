// GroupsBase 0x2B sub 8 (C→S): the leader passes the lead on (rewrite Phase 4, lane L1a; the world's Game/Social/Groups.cs
// and the social service read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketSetGroupOwner as the client sends it, 0x2B sub 8, C→S (the 0.695 and 0.589
    /// clients' writers) [P]: "/party promote Name" and the party frame's Promote. Layout: <c>{u32 state (1 request), u32
    /// reason, u64 new leader, u32}</c>; the last u32 and anything after it are kept as <see cref="Tail"/>. Lenient, as
    /// the server always read it: a body shorter than the first three fields (16 bytes) sets
    /// <see cref="ZoneMessage.Truncated"/> and changes nothing. The answer is <see cref="GroupSetGroupOwner"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.SetGroupOwner, Direction.ToServer)]
    public sealed class GroupSetGroupOwnerRequest : ZoneMessage
    {
        public uint State { get; set; }
        public uint Reason { get; set; }
        public ulong NewLeader { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the 3 fields a short body held (Read's chain stops at the first that does not fit),
        /// kept for <see cref="Write"/> when <see cref="ZoneMessage.Truncated"/>.</summary>
        private int fieldsRead = 3;

        public override void Read(GamePacketReader reader)
        {
            uint state = 0, reason = 0;
            ulong newLeader = 0;
            // The old reader's chain (a failed TryRead consumes nothing, so it stops there), counting the fields read.
            fieldsRead = !reader.TryReadU32(out state) ? 0 : !reader.TryReadU32(out reason) ? 1
                : !reader.TryReadU64(out newLeader) ? 2 : 3;
            Truncated = fieldsRead < 3;
            State = state;
            Reason = reason;
            NewLeader = newLeader;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: only the fields Read got before the chain stopped, then the Tail (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            int fields = Truncated ? fieldsRead : 3;
            if (fields > 0)
                writer.WriteU32(State);
            if (fields > 1)
                writer.WriteU32(Reason);
            if (fields > 2)
                writer.WriteU64(NewLeader);
            writer.WriteBytes(Tail);
        }
    }
}
