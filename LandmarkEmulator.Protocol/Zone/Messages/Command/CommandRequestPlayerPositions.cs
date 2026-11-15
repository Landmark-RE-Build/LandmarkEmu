// Command 0x1E sub 0x24 (C→S): the players-on-the-map request (rewrite Phase 5, lane L13; Game/Sessions/PlayerPositions.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketRequestPlayerPositions, Command 0x1E sub 0x24, C→S (0.695 writer FUN_1435d3cb0, built only by the Lua
    /// native <c>Ui.RequestPlayerPositions</c> FUN_1435c8060) [P]. Layout: <c>{u64 player (+0x20), u8 (+0x28), u8 (+0x29),
    /// tail}</c>: the local player's guid and two flags the builder always sets to 1 (the pair written as 0x101). No shipped
    /// script calls the native, so the unmodified client never sends it. Read leniently, as before: a body that ends early
    /// keeps the fields it had, the flags default to 1 and <see cref="PlayerMissing"/> says the guid is missing (the server
    /// then echoes the requester's own guid), with <see cref="ZoneMessage.Truncated"/> set. The answer is
    /// <see cref="CommandRequestPlayerPositionsReply"/> (Game/Sessions/PlayerPositions.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.RequestPlayerPositions, Direction.ToServer)]
    public sealed class CommandRequestPlayerPositions : ZoneMessage
    {
        public ulong Player { get; set; }
        public byte First { get; set; } = 1;
        public byte Second { get; set; } = 1;
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the three fields Read found (3 on a full body), so Write gives back what it read.</summary>
        private int fields = 3;

        /// <summary>The body ended before the guid: the server uses the requester's own.</summary>
        public bool PlayerMissing => fields == 0;

        public override void Read(GamePacketReader reader)
        {
            fields = 0;
            if (reader.TryReadU64(out ulong player))
            {
                Player = player;
                fields = 1;
                if (reader.TryReadU8(out byte first, 1))
                {
                    First = first;
                    fields = 2;
                    if (reader.TryReadU8(out byte second, 1))
                    {
                        Second = second;
                        fields = 3;
                    }
                }
            }
            Truncated = fields < 3;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (fields >= 1)
                writer.WriteU64(Player);
            if (fields >= 2)
                writer.WriteU8(First);
            if (fields >= 3)
                writer.WriteU8(Second);
            writer.WriteBytes(Tail);
        }
    }
}
