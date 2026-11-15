// InstancedGame 0x10D sub 0x19 (C→S, 0.695 only): the Game Finder's search start or stop (rewrite Phase 4 lane L6; read
// by hand in Game/Games/InstancedGames.Finder.cs until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameMatchmakingRequest, 0x10D sub 0x19 (0.695 only), C→S [P] (packets-695.md §5a). Layout: <c>{u64 Game
    /// Finder flag mask (start only; the stop leaves it unset), u64, u8 searching}</c>. Answered with
    /// <see cref="InstancedGameMatchmakingUpdate"/>. Lenient, as the old code was: a body shorter than 17 bytes is ignored
    /// (<see cref="ZoneMessage.Truncated"/>, the whole body in <see cref="Tail"/>); bytes after the 17 are
    /// <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.MatchmakingRequest, Direction.ToServer)]
    public sealed class InstancedGameMatchmakingRequest : ZoneMessage
    {
        public ulong Flags { get; set; }
        /// <summary>Not read by the server.</summary>
        public ulong Unknown8 { get; set; }
        /// <summary>The u8 as sent: not 0 = start searching, 0 = stop.</summary>
        public byte SearchingFlag { get; set; }
        public bool Searching => SearchingFlag != 0;
        /// <summary>Bytes after the fields, or the whole body when it is shorter than 17 (kept, not used).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 17)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Flags = reader.ReadU64();
            Unknown8 = reader.ReadU64();
            SearchingFlag = reader.ReadU8();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(Flags);
                writer.WriteU64(Unknown8);
                writer.WriteU8(SearchingFlag);
            }
            writer.WriteBytes(Tail);
        }
    }
}
