// Claims 0xF9 sub 5 (S→C): one site's info of one kind (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/Claims.Network.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClaimInfoUpdate (UpdateClaimInfo), ClaimsBase 0xF9 sub 5 (u8), S→C [P] (reader FUN_142d029f0): <c>{u64 claim,
    /// u32 kind, then one fixed record the client reads fields from by kind: str, u32, u32 × 3 Default Access, u64
    /// guid, u32 value, u32 × 3, u64, str × 5, u64, site game, u64, str, u32 (list), i32 hour, f32 rate, i32 visitor
    /// hour, f32 visitor rate, u32 music, u32 mode, u64 Play Mode Rules}</c>. Kinds (0.695 FUN_142dbecb0): 4 the tags
    /// (the first string), 5 the three Default Access masks (FUN_142d9bad0), 6 one player's Special Access (guid +
    /// value: FUN_143c17b00, 0x80000000 removes it), 0x11 the site game (FUN_1434868f0), 0x13 the mode, 0x14 the site
    /// was deleted (also from the owner's own list, FUN_142d18090 mode 2), 0x15 the time block, 0x16 the site music
    /// (+0x280; 0.589 +0x278), 0x17 (0.695 only) the Play Mode Rules mask (+0x288 → claim entry +0x380). After kinds
    /// 5-7 and 0x11 the client recomputes the access of the site it stands in (FUN_143c17590, FUN_142dd2e10).
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.UpdateClaimInfo, Direction.ToClient)]
    public sealed class ClaimsUpdateClaimInfo : ZoneMessage
    {
        public ulong Claim { get; set; }
        /// <summary>Which field the client applies (see above).</summary>
        public uint Kind { get; set; }
        /// <summary>The site's name, or its tags for kind 4.</summary>
        public string Text { get; set; } = "";
        public uint Unknown0 { get; set; }
        /// <summary>+0x2c: the Default Access masks (read for kind 5).</summary>
        public uint DefaultPermissions { get; set; }
        public uint GroupPermissions { get; set; }
        public uint GuildPermissions { get; set; }
        /// <summary>+0x38: the player (kind 6) or guild (kind 7) of a Special Access change.</summary>
        public ulong Guid { get; set; }
        /// <summary>+0x40: its mask.</summary>
        public uint Value { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        public ulong Unknown4 { get; set; }
        public string Unknown5 { get; set; } = "";
        public string Unknown6 { get; set; } = "";
        public string Unknown7 { get; set; } = "";
        public string Unknown8 { get; set; } = "";
        public string Unknown9 { get; set; } = "";
        public ulong Unknown10 { get; set; }
        /// <summary>The site's game (kind 0x11 applies it).</summary>
        public ClaimsGameInfo Game { get; set; } = new();
        public ulong Unknown11 { get; set; }
        public string Unknown12 { get; set; } = "";
        /// <summary>The count of a list whose element is not traced; always 0.</summary>
        public uint UnknownList0 { get; set; }
        public int TimeHour { get; set; }
        public float TimeRate { get; set; }
        public int VisitorTimeHour { get; set; }
        public float VisitorTimeRate { get; set; }
        /// <summary>+0x280 (0.589 +0x278): kind 0x16 applies it to the site (client +0xf4).</summary>
        public uint Music { get; set; }
        /// <summary>Kind 0x13 applies it (2 = Play Mode).</summary>
        public uint Mode { get; set; }
        /// <summary>0.695 (FUN_142da2840): the Play Mode Rules flags (+0x288).</summary>
        public ulong AdventureFlags { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Claim = reader.ReadU64();
            Kind = reader.ReadU32();
            Text = reader.ReadStr();
            Unknown0 = reader.ReadU32();
            DefaultPermissions = reader.ReadU32();
            GroupPermissions = reader.ReadU32();
            GuildPermissions = reader.ReadU32();
            Guid = reader.ReadU64();
            Value = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            Unknown3 = reader.ReadU32();
            Unknown4 = reader.ReadU64();
            Unknown5 = reader.ReadStr();
            Unknown6 = reader.ReadStr();
            Unknown7 = reader.ReadStr();
            Unknown8 = reader.ReadStr();
            Unknown9 = reader.ReadStr();
            Unknown10 = reader.ReadU64();
            Game = reader.ReadRecord<ClaimsGameInfo>();
            Unknown11 = reader.ReadU64();
            Unknown12 = reader.ReadStr();
            UnknownList0 = reader.ReadU32();
            TimeHour = reader.ReadI32();
            TimeRate = reader.ReadF32();
            VisitorTimeHour = reader.ReadI32();
            VisitorTimeRate = reader.ReadF32();
            Music = reader.ReadU32();
            Mode = reader.ReadU32();
            AdventureFlags = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Claim);
            writer.WriteU32(Kind);
            writer.WriteStr(Text);
            writer.WriteU32(Unknown0);
            writer.WriteU32(DefaultPermissions);
            writer.WriteU32(GroupPermissions);
            writer.WriteU32(GuildPermissions);
            writer.WriteU64(Guid);
            writer.WriteU32(Value);
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
            writer.WriteU32(Unknown3);
            writer.WriteU64(Unknown4);
            writer.WriteStr(Unknown5);
            writer.WriteStr(Unknown6);
            writer.WriteStr(Unknown7);
            writer.WriteStr(Unknown8);
            writer.WriteStr(Unknown9);
            writer.WriteU64(Unknown10);
            writer.WriteRecord(Game);
            writer.WriteU64(Unknown11);
            writer.WriteStr(Unknown12);
            writer.WriteU32(UnknownList0);
            writer.WriteI32(TimeHour);
            writer.WriteF32(TimeRate);
            writer.WriteI32(VisitorTimeHour);
            writer.WriteF32(VisitorTimeRate);
            writer.WriteU32(Music);
            writer.WriteU32(Mode);
            writer.WriteU64(AdventureFlags);
        }
    }
}
