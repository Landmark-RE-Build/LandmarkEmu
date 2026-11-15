// Claims 0xF9 sub 0x61 (S→C): a build site's prop category limits (Phase 4 lane L3; written by hand in
// Game/Fixtures/PropLimits.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UpdatePropLimits (UpdatePropCategoryCount), ClaimsBase 0xF9 sub 0x61 (u8), S→C (0.695 number [P]: id table
    /// cClaimsPacketIdUpdatePropLimits 0x61; the 0.695 S→C dispatcher FUN_142dbecb0's last case 0x60 = sub - 1; 0.589
    /// 0x5F, reader FUN_142d08c00, handler case in FUN_142d1ff50). Layout: <c>{u64 site, u32 n, n × {u32 category name
    /// text, u32 current, u32 max}}</c>. The client keeps them per site (claim record +0x388, filled by FUN_142d1f070 for
    /// the site the player is on) and the Build Mode widget shows them ("12/50 Chests", BuildModeWidget.as reads data
    /// source ClaimDialogs.PropLimits: CurrentCount / MaxCount / Name).
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.UpdatePropLimits, Direction.ToClient)]
    public sealed class ClaimsUpdatePropLimits : ZoneMessage
    {
        public ulong Site { get; set; }
        public List<ClaimsPropCategoryLimit> Categories { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Site = reader.ReadU64();
            Categories = reader.ReadRecords<ClaimsPropCategoryLimit>(ClaimsPropCategoryLimit.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Site);
            writer.WriteRecords(Categories);
        }
    }

    /// <summary>One prop category of <see cref="ClaimsUpdatePropLimits"/>: <c>{u32 name text id, u32 current, u32 max}</c>.</summary>
    public sealed class ClaimsPropCategoryLimit : IZoneRecord
    {
        public const uint MinimumSize = 12;

        /// <summary>The category's name text (573121 "Chests", the creature spawners' category name).</summary>
        public uint NameId { get; set; }
        public uint Current { get; set; }
        public uint Max { get; set; }

        public void Read(GamePacketReader reader)
        {
            NameId = reader.ReadU32();
            Current = reader.ReadU32();
            Max = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(NameId);
            writer.WriteU32(Current);
            writer.WriteU32(Max);
        }
    }
}
