// Claims 0xF9: one row of ClaimManagmentData (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/Claims.Upkeep.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One ClientClaimManagmentItem of <see cref="ClaimsClaimManagmentData"/> (FUN_142d02180) [P]: <c>{bool IsGroup,
    /// u64 id, str Name, bool HasOverridingSettings, u64 ParentGroup, str CategoryName, u32 world, u32 zone}</c>. The
    /// window compares world and zone (item +0x50, +0x54) with the player's own (game +0x378cc world, +0x378d0 zone)
    /// and, when they differ, adds "(landscape name)" ("(Zone 0)" with zeros).
    /// </summary>
    public sealed class ClaimsManagementItem : IZoneRecord
    {
        public const uint MinimumSize = 34;

        public bool IsGroup { get; set; }
        public ulong Id { get; set; }
        public string Name { get; set; } = "";
        public bool HasOverridingSettings { get; set; }
        public ulong ParentGroup { get; set; }
        public string CategoryName { get; set; } = "";
        public uint World { get; set; }
        public uint Zone { get; set; }

        public void Read(GamePacketReader reader)
        {
            IsGroup = reader.ReadBool();
            Id = reader.ReadU64();
            Name = reader.ReadStr();
            HasOverridingSettings = reader.ReadBool();
            ParentGroup = reader.ReadU64();
            CategoryName = reader.ReadStr();
            World = reader.ReadU32();
            Zone = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteBool(IsGroup);
            writer.WriteU64(Id);
            writer.WriteStr(Name);
            writer.WriteBool(HasOverridingSettings);
            writer.WriteU64(ParentGroup);
            writer.WriteStr(CategoryName);
            writer.WriteU32(World);
            writer.WriteU32(Zone);
        }
    }
}
