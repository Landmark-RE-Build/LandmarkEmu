// GroupsBase 0x2B sub 2 (C→S): the invitee's answer (rewrite Phase 4, lane L1a; the world's Game/Social/Groups.cs and the
// social service read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketJoin as the client sends it, 0x2B sub 2, C→S: the invite popup's Accept / Decline (Game Action
    /// Queue GaqItemGroupInvite → FUN_143350700 → FUN_142d535a0, writer 0.589 FUN_142d3d9c0, and the 0.695 client's) [P].
    /// Layout: <c>{u32 1, u32 0, u32 response (1 accept, 2 decline), then the invite as received}</c>; only the response
    /// was ever read, the rest is kept as <see cref="Tail"/>. Lenient, as the server always read it: a body too short for
    /// the three u32 reads with <see cref="Response"/> 0 (a decline) and <see cref="ZoneMessage.Truncated"/> set.
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.Join, Direction.ToServer)]
    public sealed class GroupJoinRequest : ZoneMessage
    {
        public uint Type { get; set; }
        public uint Code { get; set; }
        public uint Response { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the three fields a short body held (Read's chain stops at the first that does not fit),
        /// kept for <see cref="Write"/> when <see cref="ZoneMessage.Truncated"/>.</summary>
        private int fieldsRead = 3;

        public override void Read(GamePacketReader reader)
        {
            uint type = 0, code = 0, response = 0;
            // The chain the old reader had (a failed TryRead consumes nothing, so it stops there), counting the fields read.
            fieldsRead = 0;
            if (reader.TryReadU32(out type))
            {
                fieldsRead = 1;
                if (reader.TryReadU32(out code))
                {
                    fieldsRead = 2;
                    if (reader.TryReadU32(out response))
                        fieldsRead = 3;
                }
            }
            Truncated = fieldsRead < 3;
            Type = type;
            Code = code;
            Response = response;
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
                writer.WriteU32(Response);
            writer.WriteBytes(Tail);
        }
    }
}
