// Command 0x1E sub 0x5B (S→C): a /random roll (rewrite Phase 5, lane L13; the layout Game/Social/RandomRoll.cs built by
// hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketRandom, Command 0x1E sub 0x5B, S→C (reader 0.695 FUN_1433830a0, handler FUN_1433bf480 = Command case
    /// 0x5B) [P]. Layout: <c>{u32 start, u32 end, u64 player, u32 result}</c>, the request's with the roller's guid and the
    /// result. The client prints "Random.SelfDisplayString" for its own roll and "Random.OtherDisplayString" for someone
    /// else's, filled with Player / StartNum / EndNum / Result.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.Random_0x5B, Direction.ToClient)]
    public sealed class CommandRandom : ZoneMessage
    {
        public uint Start { get; set; }
        public uint End { get; set; }
        public ulong Player { get; set; }
        public uint Result { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Start = reader.ReadU32();
            End = reader.ReadU32();
            Player = reader.ReadU64();
            Result = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Start);
            writer.WriteU32(End);
            writer.WriteU64(Player);
            writer.WriteU32(Result);
        }
    }
}
