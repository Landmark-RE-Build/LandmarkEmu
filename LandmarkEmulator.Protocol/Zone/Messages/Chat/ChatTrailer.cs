// The fixed trailing block of PacketChat (rewrite Phase 4, lane L1b; Game/Social/Chat.cs built it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The fixed part of <see cref="PacketChat.Trailing"/> (client writer FUN_1433562c0, reader FUN_143356a90; the same in
    /// 0.589 FUN_1432a93e0) [P]: <c>{vec4 position (+0x460), u64 (+0x478), u32 (+0x484), u32 (+0x480), u32 (+0x470), u8
    /// (+0x238), u8 (+0x488)}</c>, 38 bytes. The meaning of the fields after the position is open (kept as UnknownNN, by
    /// their offset in the block). Client lines are passed through as bytes; the server writes this block for the lines it
    /// makes itself (<see cref="ServerLine"/>).
    /// </summary>
    public sealed class ChatTrailer : IZoneRecord
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float W { get; set; }
        public ulong Unknown16 { get; set; }
        public uint Unknown24 { get; set; }
        public uint Unknown28 { get; set; }
        public uint Unknown32 { get; set; }
        public byte Unknown36 { get; set; }
        public byte Unknown37 { get; set; }

        /// <summary>The block of a line the server makes: the position (w 1), the u32 at +32 all ones, the rest 0.</summary>
        public static ChatTrailer ServerLine(float x = 0, float y = 0, float z = 0)
            => new() { X = x, Y = y, Z = z, W = 1f, Unknown32 = uint.MaxValue };

        /// <summary>The block as the bytes of <see cref="PacketChat.Trailing"/>.</summary>
        public byte[] ToBytes() => GamePacketWriter.Build(Write);

        public void Read(GamePacketReader reader)
        {
            X = reader.ReadF32();
            Y = reader.ReadF32();
            Z = reader.ReadF32();
            W = reader.ReadF32();
            Unknown16 = reader.ReadU64();
            Unknown24 = reader.ReadU32();
            Unknown28 = reader.ReadU32();
            Unknown32 = reader.ReadU32();
            Unknown36 = reader.ReadU8();
            Unknown37 = reader.ReadU8();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteF32(X);
            writer.WriteF32(Y);
            writer.WriteF32(Z);
            writer.WriteF32(W);
            writer.WriteU64(Unknown16);
            writer.WriteU32(Unknown24);
            writer.WriteU32(Unknown28);
            writer.WriteU32(Unknown32);
            writer.WriteU8(Unknown36);
            writer.WriteU8(Unknown37);
        }
    }
}
