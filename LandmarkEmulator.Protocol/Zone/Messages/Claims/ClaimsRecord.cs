// Claims 0xF9: the claim record AOIUpdate (4), PlaceClaimComplete (7) and EditClaimItemData (9) carry (rewrite Phase
// 4 lane L2; written by hand in Game/Sites/Claims.Network.cs WriteRecord before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The claim record (client reader 0.589 FUN_142d01c40; 0.695 FUN_142da1a50 adds a u32 to the site-game block and
    /// the trailing u64) [P]. The server fills id, owner, name, bounds, access, the admin template and banner texts,
    /// the site game, the time block, the mode and the Play Mode Rules flags; the rest goes out empty or zero. Layout:
    /// <c>{u64 id, u64 parent group, u64 owner, str name, u64, str display name, str description, str, u32, f64 min
    /// x/y/z, f64 max x/y/z, u32 × 3 Default Access, list player access, list guild access, list named access, u32
    /// (list), u64 admin template, bool, u32, u32, u32 (list), str × 5 supplemental, u64 feedback recipient, site game,
    /// u64, str, u32 (list), i32 hour, f32 rate, i32 visitor hour, f32 visitor rate, u32, u32 mode, u32 (list), u64
    /// Play Mode Rules}</c>. The <c>UnknownList*</c> fields are the counts of lists whose element layout is not traced;
    /// the server always sends 0.
    /// </summary>
    public sealed class ClaimsRecord : IZoneRecord
    {
        public const uint MinimumSize = 216;

        public ulong Id { get; set; }
        /// <summary>Non-zero files the site under that group (FUN_142d16cf0 → FUN_143b5b220) instead of treating it as a
        /// root site (which also gets the buffer); the server sends 0.</summary>
        public ulong ParentGroup { get; set; }
        public ulong Owner { get; set; }
        public string Name { get; set; } = "";
        public ulong Unknown0 { get; set; }
        /// <summary>Record +0x38: the name the site's Info tab shows (FUN_142d19b90); the server sends the name
        /// again.</summary>
        public string DisplayName { get; set; } = "";
        /// <summary>Record +0x50: the Info tab's welcome message.</summary>
        public string Description { get; set; } = "";
        public string Unknown1 { get; set; } = "";
        public uint Unknown2 { get; set; }
        /// <summary>The box in global decimetres.</summary>
        public double MinX { get; set; }
        public double MinY { get; set; }
        public double MinZ { get; set; }
        public double MaxX { get; set; }
        public double MaxY { get; set; }
        public double MaxZ { get; set; }
        /// <summary>Default Access, public (record +0xb8 → 0.695 claim entry +0x2d8 by FUN_142d9bad0; 0.589 +0x2d0); Site
        /// Management names the three PermissionsPublic, PermissionsGroup and PermissionsGuild (FUN_142db8ab0).</summary>
        public uint DefaultPermissions { get; set; }
        /// <summary>Default Access, group (record +0xbc → entry +0x2dc).</summary>
        public uint GroupPermissions { get; set; }
        /// <summary>Default Access, guild (record +0xc0 → entry +0x2e0).</summary>
        public uint GuildPermissions { get; set; }
        /// <summary>Special Access of players (FUN_142d044a0: the client's permission checks).</summary>
        public List<ClaimsAccessEntry> PlayerAccess { get; set; } = new();
        /// <summary>Special Access of guilds (FUN_142d04a20); the server sends none.</summary>
        public List<ClaimsAccessEntry> GuildAccess { get; set; } = new();
        /// <summary>The named list Site Management shows (record +0x130; FUN_142d19b90 →
        /// ClaimEditDialog.ClaimItemAdvPermissions rows, "Unknown" without a name).</summary>
        public List<ClaimsNamedAccess> NamedAccess { get; set; } = new();
        public uint UnknownList0 { get; set; }
        /// <summary>Record +0x158 → claim entry +0x138 (0.695 FUN_142db5ca0): the "admin template"
        /// (ClaimsPacketSetAsAdminClaim). Non-zero makes the walk-on window show the contest-winner banner (WalkOnText
        /// AdminTemplateGuid, AS3 getIsAdminClaim).</summary>
        public ulong AdminTemplate { get; set; }
        public bool Unknown3 { get; set; }
        public uint Unknown4 { get; set; }
        public uint Unknown5 { get; set; }
        public uint UnknownList1 { get; set; }
        /// <summary>The five "supplemental" strings → claim entry +0x48 / +0x60 / +0x78 / +0x90 / +0xa8, which an admin
        /// site's banner shows (FUN_142dc7540, ClaimDialogs.WinnerWalkOnText).</summary>
        public string WinnerCompetitionName { get; set; } = "";
        public string WinnerClaimName { get; set; } = "";
        public string WinnerCompetitionDescription { get; set; } = "";
        public string WinnerCompetitionDate { get; set; } = "";
        /// <summary>The contributors list.</summary>
        public string WinnerContributors { get; set; } = "";
        /// <summary>The feedback recipient (+0x1e0 → entry +0xc0).</summary>
        public ulong FeedbackRecipient { get; set; }
        /// <summary>The site's game (FUN_142cffe50 → claim entry +0x140, shown by the walk-on window).</summary>
        public ClaimsGameInfo Game { get; set; } = new();
        public ulong Unknown6 { get; set; }
        public string Unknown7 { get; set; } = "";
        public uint UnknownList2 { get; set; }
        /// <summary>Time of day inside the site (FUN_142d01940 → client claim +0xc8..+0xd4, applied on walking in by
        /// FUN_142d29390): the owner's hour (-1 = the world clock) and rate, then the visitors'. Zeros would force midnight
        /// with the clock stopped.</summary>
        public int TimeHour { get; set; }
        public float TimeRate { get; set; }
        public int VisitorTimeHour { get; set; }
        public float VisitorTimeRate { get; set; }
        public uint Unknown8 { get; set; }
        /// <summary>Record +0x348 → claim entry +0x370 (1 Edit Mode, 2 Play Mode).</summary>
        public uint Mode { get; set; }
        public uint UnknownList3 { get; set; }
        /// <summary>0.695 (FUN_142da1a50): the Play Mode Rules flags (record +0x3e0 → claim entry +0x380).</summary>
        public ulong AdventureFlags { get; set; }

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU64();
            ParentGroup = reader.ReadU64();
            Owner = reader.ReadU64();
            Name = reader.ReadStr();
            Unknown0 = reader.ReadU64();
            DisplayName = reader.ReadStr();
            Description = reader.ReadStr();
            Unknown1 = reader.ReadStr();
            Unknown2 = reader.ReadU32();
            MinX = reader.ReadF64();
            MinY = reader.ReadF64();
            MinZ = reader.ReadF64();
            MaxX = reader.ReadF64();
            MaxY = reader.ReadF64();
            MaxZ = reader.ReadF64();
            DefaultPermissions = reader.ReadU32();
            GroupPermissions = reader.ReadU32();
            GuildPermissions = reader.ReadU32();
            PlayerAccess = reader.ReadRecords<ClaimsAccessEntry>(ClaimsAccessEntry.MinimumSize);
            GuildAccess = reader.ReadRecords<ClaimsAccessEntry>(ClaimsAccessEntry.MinimumSize);
            NamedAccess = reader.ReadRecords<ClaimsNamedAccess>(ClaimsNamedAccess.MinimumSize);
            UnknownList0 = reader.ReadU32();
            AdminTemplate = reader.ReadU64();
            Unknown3 = reader.ReadBool();
            Unknown4 = reader.ReadU32();
            Unknown5 = reader.ReadU32();
            UnknownList1 = reader.ReadU32();
            WinnerCompetitionName = reader.ReadStr();
            WinnerClaimName = reader.ReadStr();
            WinnerCompetitionDescription = reader.ReadStr();
            WinnerCompetitionDate = reader.ReadStr();
            WinnerContributors = reader.ReadStr();
            FeedbackRecipient = reader.ReadU64();
            Game = reader.ReadRecord<ClaimsGameInfo>();
            Unknown6 = reader.ReadU64();
            Unknown7 = reader.ReadStr();
            UnknownList2 = reader.ReadU32();
            TimeHour = reader.ReadI32();
            TimeRate = reader.ReadF32();
            VisitorTimeHour = reader.ReadI32();
            VisitorTimeRate = reader.ReadF32();
            Unknown8 = reader.ReadU32();
            Mode = reader.ReadU32();
            UnknownList3 = reader.ReadU32();
            AdventureFlags = reader.ReadU64();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Id);
            writer.WriteU64(ParentGroup);
            writer.WriteU64(Owner);
            writer.WriteStr(Name);
            writer.WriteU64(Unknown0);
            writer.WriteStr(DisplayName);
            writer.WriteStr(Description);
            writer.WriteStr(Unknown1);
            writer.WriteU32(Unknown2);
            writer.WriteF64(MinX);
            writer.WriteF64(MinY);
            writer.WriteF64(MinZ);
            writer.WriteF64(MaxX);
            writer.WriteF64(MaxY);
            writer.WriteF64(MaxZ);
            writer.WriteU32(DefaultPermissions);
            writer.WriteU32(GroupPermissions);
            writer.WriteU32(GuildPermissions);
            writer.WriteRecords(PlayerAccess);
            writer.WriteRecords(GuildAccess);
            writer.WriteRecords(NamedAccess);
            writer.WriteU32(UnknownList0);
            writer.WriteU64(AdminTemplate);
            writer.WriteBool(Unknown3);
            writer.WriteU32(Unknown4);
            writer.WriteU32(Unknown5);
            writer.WriteU32(UnknownList1);
            writer.WriteStr(WinnerCompetitionName);
            writer.WriteStr(WinnerClaimName);
            writer.WriteStr(WinnerCompetitionDescription);
            writer.WriteStr(WinnerCompetitionDate);
            writer.WriteStr(WinnerContributors);
            writer.WriteU64(FeedbackRecipient);
            writer.WriteRecord(Game);
            writer.WriteU64(Unknown6);
            writer.WriteStr(Unknown7);
            writer.WriteU32(UnknownList2);
            writer.WriteI32(TimeHour);
            writer.WriteF32(TimeRate);
            writer.WriteI32(VisitorTimeHour);
            writer.WriteF32(VisitorTimeRate);
            writer.WriteU32(Unknown8);
            writer.WriteU32(Mode);
            writer.WriteU32(UnknownList3);
            writer.WriteU64(AdventureFlags);
        }
    }
}
