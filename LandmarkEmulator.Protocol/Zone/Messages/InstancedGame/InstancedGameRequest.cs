// InstancedGame 0x10D sub 8 (C→S): join, leave, respawn, authorship, team (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameRequestPacket, 0x10D sub 8, C→S [P] (the 0.589 and 0.695 clients' writers, and the
    /// InstancedGameRequestJoinPacket / LeavePacket / JoinTeamPacket forms of it; 0.589 FUN_143427cf0 reads the same
    /// layout). Layout: <c>{i16 type, i16 result, i16 value, i16, i16, u64 game, u32, str}</c>; the server reads the first
    /// six fields and keeps the rest as <see cref="Tail"/>. Types: 1 GainAuthorship (Claims.RequestGainActiveAuthorship-
    /// OfGame), 2 LoseAuthorship, 3 Join (Claims.JoinInstancedGame, the walk-on Join), 6 membership (the queue entry's
    /// Join Now = value 1 / Leave Queue = 0), 7 Leave, 8 Respawn, 9 JoinTeam (0.695 only, value = the team). Strict: a
    /// body shorter than 18 bytes is dropped (the old reader threw on it). Answered with
    /// <see cref="InstancedGameRequestReply"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.Request, Direction.ToServer)]
    public sealed class InstancedGameRequest : ZoneMessage
    {
        public short Type { get; set; }
        public short Result { get; set; }
        public short Value { get; set; }
        public short Value2 { get; set; }
        public short Value3 { get; set; }
        public ulong Game { get; set; }
        /// <summary>Bytes after the fields the server reads (kept, not used).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Type = (short)reader.ReadU16();
            Result = (short)reader.ReadU16();
            Value = (short)reader.ReadU16();
            Value2 = (short)reader.ReadU16();
            Value3 = (short)reader.ReadU16();
            Game = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU16((ushort)Type);
            writer.WriteU16((ushort)Result);
            writer.WriteU16((ushort)Value);
            writer.WriteU16((ushort)Value2);
            writer.WriteU16((ushort)Value3);
            writer.WriteU64(Game);
            writer.WriteBytes(Tail);
        }
    }
}
