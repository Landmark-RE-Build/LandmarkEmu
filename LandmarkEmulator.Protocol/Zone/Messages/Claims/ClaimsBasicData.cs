// Claims 0xF9: one site of SendAllClaimBasicInfo (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/Claims.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One ClientClaimBasicData of <see cref="ClaimsSendAllClaimBasicInfo"/> (reader FUN_142d019f0) [P]: <c>{u64 id,
    /// u64 parent group (0 = a root site), u64 owner, u32 × 3, f32 min x/y/z, f32 max x/y/z (local metres), u32, bool,
    /// u32, u32}</c>.
    /// </summary>
    public sealed class ClaimsBasicData : IZoneRecord
    {
        public const uint MinimumSize = 73;

        public ulong Id { get; set; }
        /// <summary>The parent group: 0 = a root site.</summary>
        public ulong ParentGroup { get; set; }
        public ulong Owner { get; set; }
        public uint Unknown0 { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        /// <summary>The box in local metres.</summary>
        public float MinX { get; set; }
        public float MinY { get; set; }
        public float MinZ { get; set; }
        public float MaxX { get; set; }
        public float MaxY { get; set; }
        public float MaxZ { get; set; }
        public uint Unknown3 { get; set; }
        public bool Unknown4 { get; set; }
        public uint Unknown5 { get; set; }
        public uint Unknown6 { get; set; }

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU64();
            ParentGroup = reader.ReadU64();
            Owner = reader.ReadU64();
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            MinX = reader.ReadF32();
            MinY = reader.ReadF32();
            MinZ = reader.ReadF32();
            MaxX = reader.ReadF32();
            MaxY = reader.ReadF32();
            MaxZ = reader.ReadF32();
            Unknown3 = reader.ReadU32();
            Unknown4 = reader.ReadBool();
            Unknown5 = reader.ReadU32();
            Unknown6 = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Id);
            writer.WriteU64(ParentGroup);
            writer.WriteU64(Owner);
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
            writer.WriteF32(MinX);
            writer.WriteF32(MinY);
            writer.WriteF32(MinZ);
            writer.WriteF32(MaxX);
            writer.WriteF32(MaxY);
            writer.WriteF32(MaxZ);
            writer.WriteU32(Unknown3);
            writer.WriteBool(Unknown4);
            writer.WriteU32(Unknown5);
            writer.WriteU32(Unknown6);
        }
    }
}
