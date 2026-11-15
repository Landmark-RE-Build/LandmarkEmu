// AreaDefinition 0xEA: one shape of an area, a record of the area records (rewrite Phase 4 lane L6; it was part of
// AreaDefinitionMessages.cs, the family's first models).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One shape of an area (AreaShapeDefinition, 0x68 bytes in the client; reader FUN_1432f7e40, writer FUN_14319e570).
    /// The client's data-table loader of the same struct (FUN_143db7970, GlobalAreaShapes.txt) names its columns: ID
    /// +0x08, AREA_DEFINITION +0x0c, SHAPE_TYPE +0x18, SHAPE_PARAM_1-6 +0x20..+0x48, X/Y/Z_ROTATION +0x50/+0x54/+0x58 [P].
    /// Layout (<see cref="WireSize"/> bytes): <c>{u32 definition, u32 area definition, u64 guid, u32 type, f64 min x / y / z,
    /// f64 max x / y / z, f32 pitch / yaw / roll, bool, u32 frame}</c>. Read strictly, as the server always read it.
    /// </summary>
    public sealed class AreaShapeRecord : IZoneRecord
    {
        /// <summary>Shape type of AreaShapeDataBox (FUN_143de1100).</summary>
        public const uint TypeBox = 2;
        /// <summary>Shape type of AreaShapeDataSphere (FUN_143de1110).</summary>
        public const uint TypeSphere = 1;

        /// <summary>+0x08 the shape's static definition id (GlobalAreaShapes.txt ID) [P]; 0 for shapes made in play.</summary>
        public uint DefinitionId { get; set; }
        /// <summary>
        /// +0x0C the static area definition the shape belongs to (GlobalAreaShapes.txt AREA_DEFINITION) [P]; 0 for shapes
        /// made in play (the tool's own, and the server's).
        /// </summary>
        public uint AreaDefinitionId { get; set; }
        /// <summary>+0x10 the shape's own guid: TransferShape (Group / Ungroup) and Area.Remove name a shape by it.</summary>
        public ulong Guid { get; set; }
        /// <summary>+0x18 <see cref="TypeBox"/> or <see cref="TypeSphere"/>.</summary>
        public uint Type { get; set; } = TypeBox;
        /// <summary>+0x20 minimum corner (landscape-local metres when <see cref="Frame"/> is 0).</summary>
        public double MinX { get; set; }
        public double MinY { get; set; }
        public double MinZ { get; set; }
        /// <summary>+0x38 maximum corner.</summary>
        public double MaxX { get; set; }
        public double MaxY { get; set; }
        public double MaxZ { get; set; }
        /// <summary>
        /// +0x50 rotation in radians: X_ROTATION (pitch), +0x54 Y_ROTATION (yaw), +0x58 Z_ROTATION (roll), the column
        /// names of the shape loader FUN_143db7970 [P]; the tool fills them with the Euler split of its widget matrix
        /// (FUN_142e550d0). The client's own box test ignores them (FUN_143de11f0).
        /// </summary>
        public float Pitch { get; set; }
        public float Yaw { get; set; }
        public float Roll { get; set; }
        /// <summary>
        /// +0x5C a flag the constructor sets to 1 (FUN_143db5d10). Client stores at +0x5c, never read [P within the area
        /// code: only the reader, the writer, the constructor and the copies (FUN_143db5d70, FUN_143db7bd0, FUN_143db8320,
        /// FUN_143db8e20) touch it; the scan covered FUN_1431a8000-1431b2000, FUN_1432f7000-1432fb000 and
        /// FUN_143db0000-143de2000]. Sent as the constructor's 1.
        /// </summary>
        public bool Slot5C { get; set; } = true;
        /// <summary>+0x60 coordinate frame: 0 = min / max are landscape-local floats (all the tool sends).</summary>
        public uint Frame { get; set; }

        /// <summary>Bytes on the wire: 4 + 4 + 8 + 4 + 6 × 8 + 3 × 4 + 1 + 4.</summary>
        public const int WireSize = 85;

        public void Read(GamePacketReader reader)
        {
            DefinitionId = reader.ReadU32();
            AreaDefinitionId = reader.ReadU32();
            Guid = reader.ReadU64();
            Type = reader.ReadU32();
            MinX = reader.ReadF64();
            MinY = reader.ReadF64();
            MinZ = reader.ReadF64();
            MaxX = reader.ReadF64();
            MaxY = reader.ReadF64();
            MaxZ = reader.ReadF64();
            Pitch = reader.ReadF32();
            Yaw = reader.ReadF32();
            Roll = reader.ReadF32();
            Slot5C = reader.ReadBool();
            Frame = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(DefinitionId);
            writer.WriteU32(AreaDefinitionId);
            writer.WriteU64(Guid);
            writer.WriteU32(Type);
            writer.WriteF64(MinX);
            writer.WriteF64(MinY);
            writer.WriteF64(MinZ);
            writer.WriteF64(MaxX);
            writer.WriteF64(MaxY);
            writer.WriteF64(MaxZ);
            writer.WriteF32(Pitch);
            writer.WriteF32(Yaw);
            writer.WriteF32(Roll);
            writer.WriteBool(Slot5C);
            writer.WriteU32(Frame);
        }

        /// <summary>
        /// A usable shape: a known type, finite corners, max − min &gt; 0 on every axis (the client's own validity test,
        /// AreaShapeDataBox FUN_143de1150) and no side longer than <paramref name="maxSide"/> metres.
        /// </summary>
        public bool IsValid(double maxSide)
        {
            if (Type != TypeBox && Type != TypeSphere)
                return false;
            double[] all = { MinX, MinY, MinZ, MaxX, MaxY, MaxZ, Pitch, Yaw, Roll };
            foreach (double v in all)
                if (double.IsNaN(v) || double.IsInfinity(v))
                    return false;
            double dx = MaxX - MinX, dy = MaxY - MinY, dz = MaxZ - MinZ;
            return dx > 0 && dy > 0 && dz > 0 && dx <= maxSide && dy <= maxSide && dz <= maxSide;
        }

        public AreaShapeRecord Clone() => (AreaShapeRecord)MemberwiseClone();
    }
}
