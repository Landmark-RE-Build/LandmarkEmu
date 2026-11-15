// GroupsBase 0x2B sub 0x26 (C→S): "yes, take me along" to the cavern trip (rewrite Phase 4, lane L1a; the world's
// Game/Social/Groups.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketAcceptTeleport, 0x2B sub 0x26, C→S (0.695 sender FUN_142de7a90, and the 0.695 and 0.589
    /// clients' writers) [P]: the Yes of the "join them?" dialog that <see cref="GroupInviteToGroupContent"/> opens (No
    /// sends nothing). Layout: <c>{u32 1, u64 inviter, u64 own guid, bool}</c>; only the inviter was ever read, the rest
    /// is kept as <see cref="Tail"/>. Lenient, as the server always read it: a body shorter than the first two fields
    /// (12 bytes) sets <see cref="ZoneMessage.Truncated"/> and starts no trip.
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.AcceptTeleport, Direction.ToServer)]
    public sealed class GroupAcceptTeleport : ZoneMessage
    {
        public uint Type { get; set; }
        public ulong Inviter { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the 2 fields a short body held (Read's chain stops at the first that does not fit),
        /// kept for <see cref="Write"/> when <see cref="ZoneMessage.Truncated"/>.</summary>
        private int fieldsRead = 2;

        public override void Read(GamePacketReader reader)
        {
            uint type = 0;
            ulong inviter = 0;
            // The old reader's chain (a failed TryRead consumes nothing, so it stops there), counting the fields read.
            fieldsRead = !reader.TryReadU32(out type) ? 0 : !reader.TryReadU64(out inviter) ? 1 : 2;
            Truncated = fieldsRead < 2;
            Type = type;
            Inviter = inviter;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: only the fields Read got before the chain stopped, then the Tail (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            int fields = Truncated ? fieldsRead : 2;
            if (fields > 0)
                writer.WriteU32(Type);
            if (fields > 1)
                writer.WriteU64(Inviter);
            writer.WriteBytes(Tail);
        }
    }
}
