// Command 0x1E sub 0x5B (C→S): /random (rewrite Phase 5, lane L13; Game/Social/RandomRoll.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketRandom, Command 0x1E sub 0x5B, C→S (0.695 command FUN_1433b2xxx) [P]: "/random" = 1-100,
    /// "/random N" = 1-N, "/random A B" = A-B (ordered by the client, refused with "Random.InvalidParams" when the low end
    /// isn't above 0). Layout: <c>{u32 start (+0x20), u32 end (+0x24), tail}</c>; the client's tail is u64 player (+0x28,
    /// its "no guid" value) and u32 result (+0x30, 1), which the server never read. Read leniently, as before: a missing
    /// start is 1 and a missing end 100 (the client's defaults), with <see cref="Truncated"/> set. The answer is
    /// <see cref="CommandRandom"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.Random_0x5B, Direction.ToServer)]
    public sealed class CommandRandomRequest : ZoneMessage
    {
        public uint Start { get; set; } = 1;
        public uint End { get; set; } = 100;
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the two numbers Read found (2 on a full body), so Write gives back what it read.</summary>
        private int fields = 2;

        public override void Read(GamePacketReader reader)
        {
            fields = 0;
            if (reader.TryReadU32(out uint start, 1))
            {
                fields = 1;
                if (reader.TryReadU32(out uint end, 100))
                    fields = 2;
                End = end;
            }
            else
                End = 100;
            Start = start;
            Truncated = fields < 2;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (fields >= 1)
                writer.WriteU32(Start);
            if (fields >= 2)
                writer.WriteU32(End);
            writer.WriteBytes(Tail);
        }
    }
}
