// InstancedGame 0x10D sub 0x13 (S→C): a capture bar over a prop (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGamePropInteractionPacket, 0x10D sub 0x13 (0.589 0x12), S→C [P] (reader FUN_1434d7570, handler
    /// FUN_1434e8d70; trace/0695/agent-leads2-a.md L32). Layout: <c>{u64 player, u64 prop, u32 start, i32 duration ms}</c>.
    /// A positive duration puts a capture bar over the prop (FUN_1434f2c10: (client clock FUN_142cd2690 − start) /
    /// duration, coloured by the player's team); 0 removes it. The start is on the client's own clock (its KeepAlives),
    /// so it is written per client.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.PropInteraction, Direction.ToClient)]
    public sealed class InstancedGamePropInteraction : ZoneMessage
    {
        public ulong Player { get; set; }
        public ulong Prop { get; set; }
        public uint Start { get; set; }
        public int DurationMs { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Player = reader.ReadU64();
            Prop = reader.ReadU64();
            Start = reader.ReadU32();
            DurationMs = reader.ReadI32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Player);
            writer.WriteU64(Prop);
            writer.WriteU32(Start);
            writer.WriteI32(DurationMs);
        }
    }
}
