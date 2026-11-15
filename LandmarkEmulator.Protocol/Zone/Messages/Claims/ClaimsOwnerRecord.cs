// Claims 0xF9: one site of SendClaimsByOwner (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/Claims.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One site of <see cref="ClaimsSendClaimsByOwner"/> (records FUN_142cffaa0) [P]: <c>{u64 owner, str name, u64 id,
    /// str × 3, f64 min x/y/z, f64 max x/y/z, u32, u32 landscape (compared with ZoneDetails' world id), u32 landscape,
    /// f32, u32, u32, u32 (list), u64, str × 5, u64, u32 (list), u32 (list)}</c>. The <c>UnknownList*</c> fields are
    /// the counts of lists whose element layout is not traced; the server always sends 0.
    /// </summary>
    public sealed class ClaimsOwnerRecord : IZoneRecord
    {
        public const uint MinimumSize = 125;

        public ulong Owner { get; set; }
        public string Name { get; set; } = "";
        public ulong Id { get; set; }
        public string Unknown0 { get; set; } = "";
        public string Unknown1 { get; set; } = "";
        public string Unknown2 { get; set; } = "";
        /// <summary>The box in global decimetres.</summary>
        public double MinX { get; set; }
        public double MinY { get; set; }
        public double MinZ { get; set; }
        public double MaxX { get; set; }
        public double MaxY { get; set; }
        public double MaxZ { get; set; }
        public uint Unknown3 { get; set; }
        /// <summary>Compared with ZoneDetails' world id.</summary>
        public uint Landscape { get; set; }
        public uint Landscape2 { get; set; }
        public float Unknown4 { get; set; }
        public uint Unknown5 { get; set; }
        public uint Unknown6 { get; set; }
        public uint UnknownList0 { get; set; }
        public ulong Unknown7 { get; set; }
        public string Unknown8 { get; set; } = "";
        public string Unknown9 { get; set; } = "";
        public string Unknown10 { get; set; } = "";
        public string Unknown11 { get; set; } = "";
        public string Unknown12 { get; set; } = "";
        public ulong Unknown13 { get; set; }
        public uint UnknownList1 { get; set; }
        public uint UnknownList2 { get; set; }

        public void Read(GamePacketReader reader)
        {
            Owner = reader.ReadU64();
            Name = reader.ReadStr();
            Id = reader.ReadU64();
            Unknown0 = reader.ReadStr();
            Unknown1 = reader.ReadStr();
            Unknown2 = reader.ReadStr();
            MinX = reader.ReadF64();
            MinY = reader.ReadF64();
            MinZ = reader.ReadF64();
            MaxX = reader.ReadF64();
            MaxY = reader.ReadF64();
            MaxZ = reader.ReadF64();
            Unknown3 = reader.ReadU32();
            Landscape = reader.ReadU32();
            Landscape2 = reader.ReadU32();
            Unknown4 = reader.ReadF32();
            Unknown5 = reader.ReadU32();
            Unknown6 = reader.ReadU32();
            UnknownList0 = reader.ReadU32();
            Unknown7 = reader.ReadU64();
            Unknown8 = reader.ReadStr();
            Unknown9 = reader.ReadStr();
            Unknown10 = reader.ReadStr();
            Unknown11 = reader.ReadStr();
            Unknown12 = reader.ReadStr();
            Unknown13 = reader.ReadU64();
            UnknownList1 = reader.ReadU32();
            UnknownList2 = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Owner);
            writer.WriteStr(Name);
            writer.WriteU64(Id);
            writer.WriteStr(Unknown0);
            writer.WriteStr(Unknown1);
            writer.WriteStr(Unknown2);
            writer.WriteF64(MinX);
            writer.WriteF64(MinY);
            writer.WriteF64(MinZ);
            writer.WriteF64(MaxX);
            writer.WriteF64(MaxY);
            writer.WriteF64(MaxZ);
            writer.WriteU32(Unknown3);
            writer.WriteU32(Landscape);
            writer.WriteU32(Landscape2);
            writer.WriteF32(Unknown4);
            writer.WriteU32(Unknown5);
            writer.WriteU32(Unknown6);
            writer.WriteU32(UnknownList0);
            writer.WriteU64(Unknown7);
            writer.WriteStr(Unknown8);
            writer.WriteStr(Unknown9);
            writer.WriteStr(Unknown10);
            writer.WriteStr(Unknown11);
            writer.WriteStr(Unknown12);
            writer.WriteU64(Unknown13);
            writer.WriteU32(UnknownList1);
            writer.WriteU32(UnknownList2);
        }
    }
}
