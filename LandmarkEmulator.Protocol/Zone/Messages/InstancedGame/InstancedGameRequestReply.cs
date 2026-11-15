// InstancedGame 0x10D sub 8 (S→C): a game request answer (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameRequestPacket, 0x10D sub 8, S→C [P] (HandleGameRequestPacket 0.589 FUN_143438d00 / 0.695
    /// FUN_1434e93e0). Layout: <c>{i16 type, i16 result, i16 value, i16, i16, u64 game, u32 name text id, str name}</c>.
    /// Types the server sends: 4 left the queue, 5 queue position (value = the queue size, then the position and the wait
    /// in seconds), 6 membership (result 1 with value 1 = in the game, manager +0x38 = the game; 0 = out of it,
    /// FUN_143432090 clears the game). Type 5 of a game on another world is taken like any other (the client keeps the
    /// guid in its own set and builds the queue entry from the packet alone; L31). The client's request of the same
    /// sub is <see cref="InstancedGameRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.Request, Direction.ToClient)]
    public sealed class InstancedGameRequestReply : ZoneMessage
    {
        public short Type { get; set; }
        public ushort Result { get; set; }
        public ushort Value { get; set; }
        /// <summary>Type 5: the queue position (0 = your turn).</summary>
        public ushort Value2 { get; set; }
        /// <summary>Type 5: the wait in seconds.</summary>
        public ushort Value3 { get; set; }
        public ulong Game { get; set; }
        public uint NameId { get; set; }
        public string Name { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Type = (short)reader.ReadU16();
            Result = reader.ReadU16();
            Value = reader.ReadU16();
            Value2 = reader.ReadU16();
            Value3 = reader.ReadU16();
            Game = reader.ReadU64();
            NameId = reader.ReadU32();
            Name = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU16((ushort)Type);
            writer.WriteU16(Result);
            writer.WriteU16(Value);
            writer.WriteU16(Value2);
            writer.WriteU16(Value3);
            writer.WriteU64(Game);
            writer.WriteU32(NameId);
            writer.WriteStr(Name ?? "");
        }
    }
}
