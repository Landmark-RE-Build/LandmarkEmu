// ZoneCoordinateInfo 0x12 (S→C, no sub): the zone's origin, size and local bounds (rewrite Phase 4 lane L12; written by
// hand as a captured hex body in Game/Sessions/ZoneIn before).

namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketClientZoneCoordinateInfo, family 0x12 without a sub, S→C (the 0.695 client's reader; the zone
    /// dispatcher's case 4 rejects leftover bytes) [P]. Layout, 80 bytes: <c>{f64 × 3 origin, f32 × 3 size, u32 × 3,
    /// vec4 local minimum, vec4 local maximum}</c> (trace/0695/audit-wire-d.md, docs/unknowns.md). The live capture the
    /// server sends (<see cref="Live"/>): the zone origin in global decimetres (25584000, 20000, 25564500), the size
    /// (80000, 40000, 80000), three u32 0 and the local bounds −4000/−2000/−4000 … 4000/2000/4000 (w 1). The server's
    /// own position → cell conversion (TerrainStore.ZoneOrigin) uses the same origin. Sent once by Game/Sessions/ZoneIn at
    /// the first ClientIsReady.
    /// </summary>
    [ZoneMessage(ZoneBase.ZoneCoordinateInfo, Direction.ToClient)]
    public sealed class ZoneCoordinateInfo : ZoneMessage
    {
        public double OriginX { get; set; }
        public double OriginY { get; set; }
        public double OriginZ { get; set; }
        public float SizeX { get; set; }
        public float SizeY { get; set; }
        public float SizeZ { get; set; }

        /// <summary>[?] the three u32 after the size; 0 from the server (OPEN-LEADS).</summary>
        public uint Unknown0 { get; set; }
        /// <summary>[?] see <see cref="Unknown0"/>.</summary>
        public uint Unknown1 { get; set; }
        /// <summary>[?] see <see cref="Unknown0"/>.</summary>
        public uint Unknown2 { get; set; }

        /// <summary>The local minimum corner (w 1).</summary>
        public Vector4 LocalMin { get; set; }
        /// <summary>The local maximum corner (w 1).</summary>
        public Vector4 LocalMax { get; set; }

        /// <summary>The values live sent (the capture's 80 bytes).</summary>
        public static ZoneCoordinateInfo Live() => new()
        {
            OriginX = 25584000, OriginY = 20000, OriginZ = 25564500,
            SizeX = 80000, SizeY = 40000, SizeZ = 80000,
            LocalMin = new Vector4(-4000, -2000, -4000, 1),
            LocalMax = new Vector4(4000, 2000, 4000, 1),
        };

        public override void Read(GamePacketReader reader)
        {
            OriginX = reader.ReadF64();
            OriginY = reader.ReadF64();
            OriginZ = reader.ReadF64();
            SizeX = reader.ReadF32();
            SizeY = reader.ReadF32();
            SizeZ = reader.ReadF32();
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            LocalMin = new Vector4(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            LocalMax = new Vector4(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteF64(OriginX);
            writer.WriteF64(OriginY);
            writer.WriteF64(OriginZ);
            writer.WriteF32(SizeX);
            writer.WriteF32(SizeY);
            writer.WriteF32(SizeZ);
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
            foreach (Vector4 v in new[] { LocalMin, LocalMax })
            {
                writer.WriteF32(v.X);
                writer.WriteF32(v.Y);
                writer.WriteF32(v.Z);
                writer.WriteF32(v.W);
            }
        }
    }
}
