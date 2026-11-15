// One prop of the admin /prop request, Command 0x1E sub 0x4EA (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One prop of <see cref="CommandSpawnProp"/> (element writer FUN_143380290) [P]: <c>{u32 prop, f32 x, f32 y, f32 z, vec4
    /// rotation, vec4 scale}</c>, 48 bytes. The rotation is a quaternion from the camera yaw (FUN_1433b88f0); the scale is the
    /// client's unit vector constant.
    /// </summary>
    public sealed class CommandSpawnPropEntry : IZoneRecord
    {
        /// <summary>The record's size, for the list read's count check.</summary>
        public const uint MinimumSize = 48;

        public uint PropId { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float RotationX { get; set; }
        public float RotationY { get; set; }
        public float RotationZ { get; set; }
        public float RotationW { get; set; }
        public float ScaleX { get; set; }
        public float ScaleY { get; set; }
        public float ScaleZ { get; set; }
        public float ScaleW { get; set; }

        public void Read(GamePacketReader reader)
        {
            PropId = reader.ReadU32();
            X = reader.ReadF32();
            Y = reader.ReadF32();
            Z = reader.ReadF32();
            RotationX = reader.ReadF32();
            RotationY = reader.ReadF32();
            RotationZ = reader.ReadF32();
            RotationW = reader.ReadF32();
            ScaleX = reader.ReadF32();
            ScaleY = reader.ReadF32();
            ScaleZ = reader.ReadF32();
            ScaleW = reader.ReadF32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(PropId);
            writer.WriteF32(X);
            writer.WriteF32(Y);
            writer.WriteF32(Z);
            writer.WriteF32(RotationX);
            writer.WriteF32(RotationY);
            writer.WriteF32(RotationZ);
            writer.WriteF32(RotationW);
            writer.WriteF32(ScaleX);
            writer.WriteF32(ScaleY);
            writer.WriteF32(ScaleZ);
            writer.WriteF32(ScaleW);
        }
    }
}
