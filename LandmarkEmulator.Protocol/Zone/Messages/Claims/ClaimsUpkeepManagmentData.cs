// Claims 0xF9 sub 0xA (S→C): the Site Management window's upkeep and slots (rewrite Phase 4 lane L2; written by hand
// in Game/Sites/Claims.Upkeep.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UpkeepManagmentData, ClaimsBase 0xF9 sub 0xA (u8), S→C [P] (reader FUN_142d014e0, shown by FUN_142d1b1a0):
    /// <c>{u64 expiry (Unix seconds), u32 RootClaimsOwned, AttachedClaimsOwned, PlayerMaxRootClaims,
    /// PlayerMaxAttachedClaims, MaxRootClaimsAllowed, MaxAttachedClaimsAllowed, u32 warning (1 →
    /// GameEvents:OnUpkeepWarning), MaxDaysUpkeep, then three u32 the client keeps (+0x48, +0x40, +0x44)}</c>. The
    /// window shows MaxDaysUpkeep as the days left, "Your Max Possible Build Sites" (PlayerMaxRootClaims) and "Build
    /// Site Unlocks Available" (MaxRootClaimsAllowed minus that), with a Buy button for "Site Expansion" products.
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.UpkeepManagmentData, Direction.ToClient)]
    public sealed class ClaimsUpkeepManagmentData : ZoneMessage
    {
        /// <summary>Unix seconds.</summary>
        public ulong Expiry { get; set; }
        public uint RootClaimsOwned { get; set; }
        public uint AttachedClaimsOwned { get; set; }
        /// <summary>This player's slots.</summary>
        public uint PlayerMaxRootClaims { get; set; }
        public uint PlayerMaxAttachedClaims { get; set; }
        /// <summary>The most anyone can have.</summary>
        public uint MaxRootClaimsAllowed { get; set; }
        public uint MaxAttachedClaimsAllowed { get; set; }
        /// <summary>1 → GameEvents:OnUpkeepWarning.</summary>
        public uint Warning { get; set; }
        public uint MaxDaysUpkeep { get; set; }
        public uint Unknown0 { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Expiry = reader.ReadU64();
            RootClaimsOwned = reader.ReadU32();
            AttachedClaimsOwned = reader.ReadU32();
            PlayerMaxRootClaims = reader.ReadU32();
            PlayerMaxAttachedClaims = reader.ReadU32();
            MaxRootClaimsAllowed = reader.ReadU32();
            MaxAttachedClaimsAllowed = reader.ReadU32();
            Warning = reader.ReadU32();
            MaxDaysUpkeep = reader.ReadU32();
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Expiry);
            writer.WriteU32(RootClaimsOwned);
            writer.WriteU32(AttachedClaimsOwned);
            writer.WriteU32(PlayerMaxRootClaims);
            writer.WriteU32(PlayerMaxAttachedClaims);
            writer.WriteU32(MaxRootClaimsAllowed);
            writer.WriteU32(MaxAttachedClaimsAllowed);
            writer.WriteU32(Warning);
            writer.WriteU32(MaxDaysUpkeep);
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
        }
    }
}
