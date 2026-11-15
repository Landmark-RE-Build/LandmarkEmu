// One player of the players-on-the-map answer (CommandRequestPlayerPositionsReply, Command 0x1E sub 0x25; rewrite Phase 5, lane L13).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerPosition (0.695 element reader FUN_143385790, ctor FUN_1433c05b0) [P]: <c>{u64 guid (+0x00), str name (+0x08),
    /// bool (+0x30), bool (+0x32), bool (+0x31), 4 × u32 (+0x20, +0x24, +0x28, +0x2C)}</c>, in that wire order. The three
    /// bools have no meaning found in the client and are sent as false [I]; the server writes the four u32 as f32 x, y, z
    /// and 1 (a vec4 position; the ctor zeroes all four) [I].
    /// </summary>
    public sealed class CommandPlayerPosition : IZoneRecord
    {
        public const uint MinimumSize = 31;

        public ulong Guid { get; set; }
        public string Name { get; set; } = "";
        public bool Unknown30 { get; set; }
        public bool Unknown32 { get; set; }
        public bool Unknown31 { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float W { get; set; } = 1f;

        public void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Name = reader.ReadStr();
            Unknown30 = reader.ReadBool();
            Unknown32 = reader.ReadBool();
            Unknown31 = reader.ReadBool();
            X = reader.ReadF32();
            Y = reader.ReadF32();
            Z = reader.ReadF32();
            W = reader.ReadF32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteStr(Name);
            writer.WriteBool(Unknown30);
            writer.WriteBool(Unknown32);
            writer.WriteBool(Unknown31);
            writer.WriteF32(X);
            writer.WriteF32(Y);
            writer.WriteF32(Z);
            writer.WriteF32(W);
        }
    }
}
