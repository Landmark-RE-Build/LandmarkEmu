// The zone families: every family base with the width of its sub-opcode, its header extras and its OpcodeStats name
// (rewrite decision B4, docs/refactor-plan.md "Packet models": these live here only; handler classes name a family
// with [ZoneFamily(ZoneBase.X)] and nothing else).
namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>How many bytes the sub-opcode takes right after the u16 base (little endian), or none.</summary>
    public enum SubWidth
    {
        None = 0,
        U8 = 1,
        U16 = 2,
        U32 = 4,
    }

    /// <summary>Data a family's header carries besides the base and the sub.</summary>
    public enum HeaderExtra
    {
        None = 0,
        /// <summary>A u32 sequence number between the base and the sub (ResourcesBase 0xC4, docs/protocol.md 1.3).</summary>
        Sequence,
    }

    /// <summary>
    /// One zone family: its base, the sub width, whether the server reads that width today, the name its unanswered
    /// subs are counted under (OpcodeStats, shown by the admin monitor) and its header extras.
    /// </summary>
    /// <param name="Verified">
    /// True where the server reads the width today (its model of the base, its opcode enum, the opcode codec or a fast
    /// path), the family has no sub, or the width was read from the 0.695 client's own reader of the family (the
    /// families outside the sweep table, and Ignore 0x72; Phase 5 Bases step); false where the server reads nothing of
    /// the family yet and the width is the smallest that holds the client's numbers (Tests/Data/client-subs-695.tsv,
    /// "unread" / "body"): check the client's reader before a model relies on it.
    /// </param>
    /// <param name="WidensEnumSub">
    /// True where the legacy opcode enum names each sub of the family by its low byte (0xBBBBss "…Wire", or 0xBBBBss00)
    /// and the opcode codec writes and reads the family's whole header for those values (ZoneOpcodeCodec): PlayerUpdate
    /// 0x26 only, whose sub the 0.695 client reads as a u32 (docs/protocol.md 1.6; rewrite step W3.4 moved it here from
    /// the codec's own PlayerUpdate case). Every other family's enum values are written as the enum holds them.
    /// </param>
    public sealed record ZoneFamily(ZoneBase Base, SubWidth Width, bool Verified, string StatsName, HeaderExtra Extra = HeaderExtra.None,
        bool WidensEnumSub = false)
    {
        /// <summary>The sub's size in bytes (0 without a sub).</summary>
        public int SubBytes => (int)Width;

        /// <summary>The bytes before the body: the u16 base, the extras, the sub.</summary>
        public int HeaderLength => 2 + (Extra == HeaderExtra.Sequence ? 4 : 0) + SubBytes;

        /// <summary>The header for <paramref name="sub"/> (ignored without a sub) and the extras' values.</summary>
        public byte[] Header(uint sub, uint sequence = 0)
        {
            var header = new byte[HeaderLength];
            header[0] = (byte)((ushort)Base & 0xFF);
            header[1] = (byte)((ushort)Base >> 8);
            int at = 2;
            if (Extra == HeaderExtra.Sequence)
            {
                for (int i = 0; i < 4; i++)
                    header[at + i] = (byte)(sequence >> (8 * i));
                at += 4;
            }
            for (int i = 0; i < SubBytes; i++)
                header[at + i] = (byte)(sub >> (8 * i));
            return header;
        }

        /// <summary>
        /// Reads the header of <paramref name="packet"/> (which starts with this family's base): the sub (0 without one)
        /// and the extras. False when the packet is shorter than the header.
        /// </summary>
        public bool TryReadHeader(ReadOnlySpan<byte> packet, out uint sub, out uint sequence)
        {
            sub = 0;
            sequence = 0;
            if (packet.Length < HeaderLength)
                return false;
            int at = 2;
            if (Extra == HeaderExtra.Sequence)
            {
                for (int i = 0; i < 4; i++)
                    sequence |= (uint)packet[at + i] << (8 * i);
                at += 4;
            }
            for (int i = 0; i < SubBytes; i++)
                sub |= (uint)packet[at + i] << (8 * i);
            return true;
        }
    }

    /// <summary>
    /// The family table of the 0.695 client: every base of <see cref="ZoneBase"/>. Widths and names come from the sweep
    /// table (Tests/Data/client-subs-695.tsv, the client's numbers and the server's reading), with three widths the
    /// server's own code shows better than the sweep's columns, which describe what the server reads from the client:
    /// AreaDefinition 0xEA is a u32 sub (the opcode enum holds its low half, AreaDefinitionHeader reads the high half from
    /// the body), Resources 0xC4 carries a u32 sequence before its u8 sub (docs/protocol.md 1.3), and three families the
    /// server only sends or that read their kind as a field (Projectile 0xEE: i16 sub; PreferencePacket 0x03 and
    /// ArtDataTintDefinitionManagerData 0x116: no sub; Phase 4 core step 3). The legacy opcode enum keeps its own widths until the families move to
    /// models; Tests/Packets/ZoneRegistryTests lists the values whose enum width differs from the family's. Thirteen
    /// server-to-client families the sweep table leaves out (tools/refactor/zone_subs.py EXTRA_FAMILIES: the client reads
    /// them inline or not at all, no packet class lists them) take their widths from the 0.695 client's reader of each
    /// (Phase 5 Bases step): no sub for ZoneDoneSendingInitialData 0x11, PointOfInterestDefinitionReply 0x3D,
    /// UpdateEncounterDataCommon 0x41, ClientServerShuttingDown 0x4C, ClientLoginFailed 0x7A, Combo 0xB6, Effects 0xD2
    /// and BusinessEnvironments 0xFA; an i16 sub for AdminGuild 0x84 and AdminSocialProfile 0x9B (the readers of Guild
    /// 0x83 and SocialProfile 0x9C); a u8 sub for Grief 0xC0 and DefinitionFilters 0xCC; a u32 sub for
    /// CombatStateManager 0x10E.
    /// </summary>
    public static class ZoneFamilies
    {
        private static ZoneFamily F(ZoneBase family, SubWidth width, bool verified, string statsName, HeaderExtra extra = HeaderExtra.None,
            bool widensEnumSub = false)
            => new(family, width, verified, statsName, extra, widensEnumSub);

        /// <summary>Every family, by base.</summary>
        public static readonly IReadOnlyDictionary<ZoneBase, ZoneFamily> All = Table(
            F(ZoneBase.Notifications, SubWidth.U32, true, "Notifications 0x1"), // server model
            // PreferencePacket: no sub. Both directions carry {u32 kind = 1, u32 len, xml} (writer FUN_142c13420, reader
            // FUN_142c4e700); the client's dispatcher switches on the u32 kind, which its models read as their first field.
            // The sub table's u8 is only the smallest width that holds its numbers (Phase 4 core step 3: no model reads
            // the family yet, so the 0x0003 sweep golden does not move; ZoneRegistryTests lists the exception).
            F(ZoneBase.PreferencePacket, SubWidth.None, false, "PreferencePacket 0x3"), // body
            F(ZoneBase.ClientFinishedLoading, SubWidth.None, true, "ClientFinishedLoading 0xD"), // no sub
            F(ZoneBase.SendSelfToClient, SubWidth.None, true, "SendSelfToClient 0xF"), // no sub
            F(ZoneBase.ClientIsReady, SubWidth.None, true, "ClientIsReady 0x10"), // no sub
            F(ZoneBase.ZoneDoneSendingInitialData, SubWidth.None, true, "ZoneDoneSendingInitialData 0x11"), // client reader: empty body
            F(ZoneBase.ZoneCoordinateInfo, SubWidth.None, true, "ZoneCoordinateInfo 0x12"), // no sub
            F(ZoneBase.Chat, SubWidth.U16, true, "Chat 0x13"), // server model
            // ClientLogout: no sub (rewrite step W3.8, DECIDED). The client's PacketClientLogout is empty; the sub table's u8
            // is only the smallest width that holds its class number. Its model reads nothing, so any byte after the base
            // stays the dispatcher's trailing-bytes warning, as on the legacy path (the 0x0014 sweep golden did not move).
            F(ZoneBase.ClientLogout, SubWidth.None, false, "ClientLogout 0x14"), // body
            F(ZoneBase.TargetClientNotOnline, SubWidth.None, true, "TargetClientNotOnline 0x1A"), // no sub
            F(ZoneBase.WorldToClientWrapped, SubWidth.U8, false, "WorldToClientWrapped 0x1B"), // unread
            F(ZoneBase.Command, SubWidth.U16, true, "Command"), // server model
            F(ZoneBase.Admin, SubWidth.U16, false, "Admin 0x1F"), // unread
            F(ZoneBase.ClientBeginZoning, SubWidth.None, true, "ClientBeginZoning 0x23"), // no sub
            F(ZoneBase.Combat, SubWidth.U16, true, "Combat 0x24"), // server model
            // PlayerUpdate: the enum names a sub by its low byte; the opcode codec widens it to this u32 sub (WidensEnumSub).
            F(ZoneBase.PlayerUpdate, SubWidth.U32, true, "PlayerUpdate 0x26", widensEnumSub: true), // opcode codec
            F(ZoneBase.Ability, SubWidth.U16, true, "Ability 0x27"), // server enum
            F(ZoneBase.ClientUpdate, SubWidth.U16, true, "ClientUpdate 0x29"), // server enum
            F(ZoneBase.MiniGame, SubWidth.U8, false, "MiniGame 0x2A"), // unread
            F(ZoneBase.Groups, SubWidth.U8, true, "Groups"), // server model
            F(ZoneBase.Encounter, SubWidth.U16, true, "Encounter 0x2C"), // server model
            F(ZoneBase.Inventory, SubWidth.U16, true, "Inventory"), // server model
            F(ZoneBase.SendZoneDetails, SubWidth.None, true, "SendZoneDetails 0x2E"), // no sub
            F(ZoneBase.ReferenceData, SubWidth.U16, true, "ReferenceData 0x2F"), // server enum
            F(ZoneBase.Objective, SubWidth.U8, false, "Objective 0x30"), // unread
            F(ZoneBase.Ui, SubWidth.U8, true, "UI"), // server model
            F(ZoneBase.Quest, SubWidth.U8, false, "Quest 0x34"), // unread
            F(ZoneBase.Reward, SubWidth.U8, false, "Reward 0x35"), // unread
            F(ZoneBase.GameTimeSync, SubWidth.None, true, "GameTimeSync 0x37"), // no sub
            F(ZoneBase.DelayWrappedPacket, SubWidth.None, true, "DelayWrappedPacket 0x38"), // no sub
            F(ZoneBase.PointOfInterestDefinitionReply, SubWidth.None, true, "PointOfInterestDefinitionReply 0x3D"), // client reader: reads none of it
            F(ZoneBase.Trade, SubWidth.U8, true, "Trade 0x3E"), // server model
            F(ZoneBase.UpdateEncounterDataCommon, SubWidth.None, true, "UpdateEncounterDataCommon 0x41"), // client reader: eleven bools
            F(ZoneBase.Recipe, SubWidth.U32, true, "Recipe"), // server model
            F(ZoneBase.InGamePurchase, SubWidth.U16, true, "InGamePurchase 0x45"), // server model
            F(ZoneBase.QuickChat, SubWidth.None, true, "QuickChat 0x46"), // no sub
            F(ZoneBase.Report, SubWidth.U8, false, "Report 0x47"), // unread
            F(ZoneBase.LiveGamer, SubWidth.U8, false, "LiveGamer 0x48"), // unread
            F(ZoneBase.Acquaintance, SubWidth.U8, false, "Acquaintance 0x4B"), // unread
            F(ZoneBase.ClientServerShuttingDown, SubWidth.None, true, "ClientServerShuttingDown 0x4C"), // client reader: empty body
            F(ZoneBase.Friend, SubWidth.U8, true, "Friend 0x4D"), // server model
            F(ZoneBase.Broadcast, SubWidth.None, true, "Broadcast 0x4F"), // no sub
            F(ZoneBase.ClientKickedFromServer, SubWidth.None, true, "ClientKickedFromServer 0x53"), // no sub
            F(ZoneBase.UpdateClientSessionData, SubWidth.None, true, "UpdateClientSessionData 0x54"), // no sub
            F(ZoneBase.BugSubmission, SubWidth.U16, true, "BugSubmission 0x55"), // server model
            F(ZoneBase.ClaimReportSubmission, SubWidth.U16, true, "ClaimReportSubmission 0x56"), // server model
            F(ZoneBase.WorldDisplayInfo, SubWidth.None, true, "WorldDisplayInfo 0x59"), // no sub
            F(ZoneBase.MOTD, SubWidth.None, true, "MOTD 0x5A"), // no sub
            F(ZoneBase.SetLocale, SubWidth.None, true, "SetLocale 0x5B"), // no sub
            F(ZoneBase.SetClientArea, SubWidth.None, true, "SetClientArea 0x5C"), // no sub
            F(ZoneBase.WorldShutdownNotice, SubWidth.None, true, "WorldShutdownNotice 0x5F"), // no sub
            F(ZoneBase.AdminMiniGame, SubWidth.U8, false, "AdminMiniGame 0x62"), // unread
            F(ZoneBase.KeepAlive, SubWidth.None, true, "KeepAlive 0x63"), // no sub
            F(ZoneBase.ClientExitLaunchUri, SubWidth.None, true, "ClientExitLaunchUri 0x64"), // no sub
            F(ZoneBase.ClientPendingKickFromServer, SubWidth.None, true, "ClientPendingKickFromServer 0x65"), // no sub
            F(ZoneBase.ClientMembershipActivation, SubWidth.None, true, "ClientMembershipActivation 0x66"), // no sub
            F(ZoneBase.Lobby, SubWidth.U8, false, "Lobby 0x67"), // unread
            F(ZoneBase.LobbyGameDefinition, SubWidth.None, true, "LobbyGameDefinition 0x68"), // no sub
            F(ZoneBase.ShowSystemMessage, SubWidth.None, true, "ShowSystemMessage 0x69"), // no sub
            F(ZoneBase.POIChangeMessage, SubWidth.None, true, "POIChangeMessage 0x6A"), // no sub
            F(ZoneBase.ClientMetrics, SubWidth.None, true, "ClientMetrics 0x6B"), // no sub
            F(ZoneBase.FirstTimeEvent, SubWidth.U8, true, "FirstTimeEvent 0x6D"), // server model
            F(ZoneBase.Requisition, SubWidth.U8, false, "Requisition 0x6E"), // unread
            F(ZoneBase.ClientLog, SubWidth.None, true, "ClientLog 0x6F"), // no sub
            // Ignore: the u8 sub is the 0.695 client reader's (Phase 5 Bases step), so verified, although the server
            // reads nothing of the family (ZoneRegistryTests.WidthExceptions).
            F(ZoneBase.Ignore, SubWidth.U8, true, "Ignore 0x72"), // client reader
            F(ZoneBase.Promotional, SubWidth.U8, false, "Promotional 0x74"), // unread
            F(ZoneBase.AddClientPortraitCrc, SubWidth.None, true, "AddClientPortraitCrc 0x75"), // no sub
            F(ZoneBase.CommerceSessionRequest, SubWidth.None, true, "CommerceSessionRequest 0x77"), // no sub
            F(ZoneBase.CommerceSessionResponse, SubWidth.None, true, "CommerceSessionResponse 0x78"), // no sub
            F(ZoneBase.ClientLoginFailed, SubWidth.None, true, "ClientLoginFailed 0x7A"), // client reader: reads none of it
            F(ZoneBase.ZoneSafeTeleportRequest, SubWidth.None, true, "ZoneSafeTeleportRequest 0x7C"), // no sub
            F(ZoneBase.PlayerUpdatePosition, SubWidth.None, true, "PlayerUpdatePosition 0x7F"), // no sub
            F(ZoneBase.Guild, SubWidth.U16, true, "Guilds 0x83"), // server model
            F(ZoneBase.AdminGuild, SubWidth.U16, true, "AdminGuild 0x84"), // client reader: the Guild family's i16 sub
            F(ZoneBase.EncounterMatchmaking, SubWidth.U8, false, "EncounterMatchmaking 0x8A"), // unread
            F(ZoneBase.ClientLuaMetrics, SubWidth.None, true, "ClientLuaMetrics 0x8B"), // no sub
            F(ZoneBase.RepeatingActivity, SubWidth.U8, false, "RepeatingActivity 0x8D"), // unread
            F(ZoneBase.ClientGameSettings, SubWidth.None, true, "ClientGameSettings 0x8E"), // no sub
            F(ZoneBase.ActivityManager, SubWidth.U8, false, "ActivityManager 0x8F"), // unread
            F(ZoneBase.Inspect, SubWidth.U8, true, "Inspect"), // server model
            F(ZoneBase.Achievement, SubWidth.U8, true, "Achievement 0x92"), // server model
            F(ZoneBase.PlayerTitle, SubWidth.U8, true, "PlayerTitle 0x94"), // server model
            F(ZoneBase.JobCustimzation, SubWidth.U8, false, "JobCustimzation 0x97"), // unread
            // Fotomat: the client and Game/Characters/Portraits read an i16 sub, but the width stays the sub table's u8
            // (ZoneRegistryTests.FamilyTable_MatchesTheSweepTable): at u16 the sweep feeds 2-byte subs and only the 4
            // listed ones, which changes well-formed rows of the 0x0098 sweep golden too (Phase 4 core step 2). It stays u8
            // (Phase 4 core step 3): each model sits at the sub's low byte and carries the high byte as its first field
            // (docs/packets/recipe.md "Sub widths", the carry-the-byte pattern).
            F(ZoneBase.Fotomat, SubWidth.U8, false, "Fotomat 0x98"), // unread
            F(ZoneBase.ActionManager, SubWidth.U8, true, "ActionBar"), // server model
            F(ZoneBase.AdminSocialProfile, SubWidth.U16, true, "AdminSocialProfile 0x9B"), // client reader: the SocialProfile family's i16 sub
            F(ZoneBase.SocialProfile, SubWidth.U8, false, "SocialProfile 0x9C"), // unread
            F(ZoneBase.CoinStore, SubWidth.U8, false, "CoinStore 0x9E"), // unread
            F(ZoneBase.InitializationParameters, SubWidth.None, true, "InitializationParameters 0x9F"), // no sub
            F(ZoneBase.Activity, SubWidth.U8, true, "Activity 0xA0"), // server model
            F(ZoneBase.Mount, SubWidth.U8, true, "Mount 0xA1"), // server model
            F(ZoneBase.ClientInitializationDetails, SubWidth.None, true, "ClientInitializationDetails 0xA2"), // no sub
            F(ZoneBase.ClientNotifyCoinSpinAvailable, SubWidth.None, true, "ClientNotifyCoinSpinAvailable 0xA4"), // no sub
            F(ZoneBase.ClientAreaTimer, SubWidth.None, true, "ClientAreaTimer 0xA5"), // no sub
            F(ZoneBase.LoyaltyReward, SubWidth.U8, false, "LoyaltyReward 0xA6"), // unread
            F(ZoneBase.Rating, SubWidth.U8, false, "Rating 0xA7"), // unread
            F(ZoneBase.ClientActivityLaunch, SubWidth.U8, false, "ClientActivityLaunch 0xA8"), // unread
            F(ZoneBase.ClientFlashTimer, SubWidth.None, true, "ClientFlashTimer 0xAA"), // no sub
            F(ZoneBase.InviteAndStartMiniGame, SubWidth.U8, false, "InviteAndStartMiniGame 0xAD"), // unread
            F(ZoneBase.PlayerUpdateFlourish, SubWidth.None, true, "PlayerUpdateFlourish 0xAE"), // no sub
            F(ZoneBase.Quiz, SubWidth.U8, false, "Quiz 0xAF"), // unread
            F(ZoneBase.ClientMembershipVipInfo, SubWidth.None, true, "ClientMembershipVipInfo 0xB3"), // no sub
            F(ZoneBase.Target, SubWidth.U16, true, "Target 0xB5"), // server model
            F(ZoneBase.Combo, SubWidth.None, true, "Combo 0xB6"), // client reader: reads none of it
            F(ZoneBase.GuideStone, SubWidth.U8, false, "GuideStone 0xB7"), // unread
            F(ZoneBase.Raids, SubWidth.U8, false, "Raids 0xB8"), // unread
            F(ZoneBase.Voice, SubWidth.U8, true, "Voice 0xB9"), // server model
            F(ZoneBase.Weapon, SubWidth.U8, false, "Weapon 0xBA"), // unread
            F(ZoneBase.PunkBuster, SubWidth.None, true, "PunkBuster 0xBB"), // no sub
            // Skill: a u8 sub, as the sub table has it. The server's one send (the login burst's LoadSkillDefinitionManager,
            // Game/Sessions/WorldEntry.cs) writes BC 00 05 02 ...: sub 5, then the body's first byte 02, which a u16 sub
            // would read as 0x205, no Skill sub. Narrowed from U16 in Phase 4 core step 3 (the Skill* enum values with it);
            // the server reads nothing of the family, so no sweep golden moved.
            F(ZoneBase.Skill, SubWidth.U8, false, "Skill 0xBC"), // unread
            F(ZoneBase.Loadouts, SubWidth.U8, false, "Loadouts 0xBD"), // unread
            F(ZoneBase.Experience, SubWidth.U8, false, "Experience 0xBE"), // unread
            F(ZoneBase.Vehicle, SubWidth.U8, false, "Vehicle 0xBF"), // unread
            F(ZoneBase.Grief, SubWidth.U8, true, "Grief 0xC0"), // client reader: the u8 sub Grief.cs writes
            F(ZoneBase.Factions, SubWidth.U8, false, "Factions 0xC2"), // unread
            F(ZoneBase.Synchronization, SubWidth.None, true, "Synchronization 0xC3"), // no sub
            F(ZoneBase.Resources, SubWidth.U8, true, "Resources 0xC4", HeaderExtra.Sequence), // docs/protocol.md 1.3: u32 sequence, u8 sub
            F(ZoneBase.Collision, SubWidth.U8, false, "Collision 0xC5"), // unread
            F(ZoneBase.Leaderboard, SubWidth.U8, false, "Leaderboard 0xC6"), // unread
            F(ZoneBase.PlayerUpdateManagedPosition, SubWidth.None, true, "PlayerUpdateManagedPosition 0xC7"), // no sub
            F(ZoneBase.PlayerUpdateVehicleWeapon, SubWidth.None, true, "PlayerUpdateVehicleWeapon 0xC9"), // no sub
            F(ZoneBase.ProfileStats, SubWidth.U8, false, "ProfileStats 0xCA"), // unread
            F(ZoneBase.Equipment, SubWidth.U8, false, "Equipment 0xCB"), // unread
            F(ZoneBase.DefinitionFilters, SubWidth.U8, true, "DefinitionFilters 0xCC"), // client reader: u8 sub
            F(ZoneBase.GetRespawnLocations, SubWidth.None, true, "GetRespawnLocations 0xCD"), // no sub
            F(ZoneBase.WallOfData, SubWidth.U8, false, "WallOfData 0xCE"), // unread
            F(ZoneBase.ThrustPad, SubWidth.U8, false, "ThrustPad 0xCF"), // unread
            F(ZoneBase.ClientInGamePurchase, SubWidth.None, true, "ClientInGamePurchase 0xD0"), // no sub
            F(ZoneBase.Missions, SubWidth.U8, false, "Missions 0xD1"), // unread
            F(ZoneBase.Effects, SubWidth.None, true, "Effects 0xD2"), // client reader: reads none of it
            F(ZoneBase.RewardBuffs, SubWidth.U8, false, "RewardBuffs 0xD3"), // unread
            F(ZoneBase.Deployable, SubWidth.U8, false, "Deployable 0xD5"), // unread
            F(ZoneBase.Security, SubWidth.None, true, "Security 0xD6"), // no sub
            F(ZoneBase.HudManager, SubWidth.U8, true, "HudManager 0xDC"), // server model
            F(ZoneBase.ClientPcData, SubWidth.U8, true, "ClientPcData 0xDD"), // server model
            F(ZoneBase.AcquireTimers, SubWidth.None, true, "AcquireTimers 0xDE"), // no sub
            F(ZoneBase.UpdateGuildTag, SubWidth.None, true, "UpdateGuildTag 0xDF"), // no sub
            F(ZoneBase.LoginQueueStatus, SubWidth.None, true, "LoginQueueStatus 0xE0"), // no sub
            F(ZoneBase.ServerPopulationInfo, SubWidth.None, true, "ServerPopulationInfo 0xE1"), // no sub
            F(ZoneBase.PlayerUpdateVehicleCollision, SubWidth.None, true, "PlayerUpdateVehicleCollision 0xE3"), // no sub
            F(ZoneBase.PlayerStop, SubWidth.None, true, "PlayerStop 0xE4"), // no sub
            F(ZoneBase.Currency, SubWidth.U8, false, "Currency 0xE5"), // unread
            F(ZoneBase.Items, SubWidth.U8, false, "Items 0xE6"), // unread
            F(ZoneBase.PlayerUpdateAttachObject, SubWidth.None, true, "PlayerUpdateAttachObject 0xE7"), // no sub
            F(ZoneBase.PlayerUpdateDetachObject, SubWidth.None, true, "PlayerUpdateDetachObject 0xE8"), // no sub
            F(ZoneBase.ClientSettings, SubWidth.None, true, "ClientSettings 0xE9"), // no sub
            F(ZoneBase.AreaDefinition, SubWidth.U32, true, "AreaDefinition 0xEA"), // server: enum low half + AreaDefinitionHeader high half
            F(ZoneBase.TerrainCell, SubWidth.U32, true, "TerrainCell 0xEC"), // server enum
            F(ZoneBase.Prop, SubWidth.U8, true, "Prop 0xED"), // server model
            // Projectile: server-to-client only, with an i16 sub (docs/protocol.md "Projectiles 0xEE"; Game/Combat/Projectiles.cs
            // writes it). Widened from U8 in Phase 4 core step 3: the client never sends the family, so no sweep row reads
            // it (the sub table keeps u8, the width of what the server reads from the client; ZoneRegistryTests lists the
            // exception).
            F(ZoneBase.Projectile, SubWidth.U16, false, "Projectile 0xEE"), // server writes an i16 sub
            F(ZoneBase.PlacedEffect, SubWidth.U8, false, "PlacedEffect 0xEF"), // unread
            F(ZoneBase.Template, SubWidth.U8, true, "Template 0xF0"), // server model
            F(ZoneBase.ClientFacialAnim, SubWidth.None, true, "ClientFacialAnim 0xF1"), // no sub
            F(ZoneBase.ZoneProximityFacialAnim, SubWidth.None, true, "ZoneProximityFacialAnim 0xF2"), // no sub
            F(ZoneBase.ClientFacialAnimSettings, SubWidth.None, true, "ClientFacialAnimSettings 0xF3"), // no sub
            F(ZoneBase.VoxelConstruction, SubWidth.U8, true, "VoxelConstruction 0xF4"), // server model
            F(ZoneBase.Palette, SubWidth.U16, true, "Palette 0xF5"), // server model
            // CharacterSelectSessionRequest: no sub in the header (rewrite step W3.8). The client writes a u32 0xFFFFFFFE
            // after the base, which the server never read: its model reads nothing, so those four bytes stay the
            // trailing-bytes warning of the real client's packet, as on the legacy path (the 0x00F6 sweep golden did not
            // move; reading them would change that well-formed row: OPEN-LEADS).
            F(ZoneBase.CharacterSelectSessionRequest, SubWidth.None, false, "CharacterSelectSessionRequest 0xF6"), // body
            F(ZoneBase.CharacterSelectSessionResponse, SubWidth.None, true, "CharacterSelectSessionResponse 0xF7"), // no sub
            F(ZoneBase.Mail, SubWidth.U32, true, "Mail"), // server model
            F(ZoneBase.Claims, SubWidth.U8, true, "Claims 0xF9"), // server model
            F(ZoneBase.BusinessEnvironments, SubWidth.None, true, "BusinessEnvironments 0xFA"), // client reader: a u32 count first
            F(ZoneBase.LootPinata, SubWidth.U8, true, "LootPinata 0xFB"), // server model
            F(ZoneBase.Teleport, SubWidth.U8, true, "Teleport 0xFC"), // server model
            F(ZoneBase.UpdatePropInteractionState, SubWidth.None, true, "UpdatePropInteractionState 0xFD"), // no sub
            F(ZoneBase.PlayerStudioRegistered, SubWidth.None, true, "PlayerStudioRegistered 0xFE"), // no sub
            F(ZoneBase.Chest, SubWidth.U32, true, "Chest 0xFF"), // server model
            F(ZoneBase.DebugDraw, SubWidth.U8, false, "DebugDraw 0x100"), // unread
            F(ZoneBase.FogOfWarZoneDataRequest, SubWidth.None, true, "FogOfWarZoneDataRequest 0x102"), // no sub
            F(ZoneBase.FogOfWarZoneDataReply, SubWidth.U32, false, "FogOfWarZoneDataReply 0x103"), // unread
            F(ZoneBase.SocialShare, SubWidth.U8, false, "SocialShare 0x104"), // unread
            F(ZoneBase.HeroicMovement, SubWidth.U8, true, "HeroicMovement 0x105"), // server model
            F(ZoneBase.MarketplaceImage, SubWidth.U16, true, "MarketplaceImage 0x107"), // server model
            F(ZoneBase.ProceduralDataMonitorUpdateRequest, SubWidth.None, true, "ProceduralDataMonitor"), // no sub
            F(ZoneBase.ProceduralDataMonitorUpdateResponse, SubWidth.None, true, "ProceduralDataMonitorUpdateResponse 0x10A"), // no sub
            F(ZoneBase.ItemReview, SubWidth.None, true, "ItemReview 0x10B"), // no sub
            F(ZoneBase.WorldEditing, SubWidth.U32, true, "WorldEditing 0x10C"), // server fast path
            F(ZoneBase.InstancedGame, SubWidth.U32, true, "InstancedGame 0x10D"), // server model
            F(ZoneBase.CombatStateManager, SubWidth.U32, true, "CombatStateManager 0x10E"), // client reader: u32 sub
            F(ZoneBase.GameScripting, SubWidth.U8, true, "GameScripting 0x111"), // server model
            F(ZoneBase.ClaimVendor, SubWidth.U32, true, "ClaimVendor 0x112"), // server model
            F(ZoneBase.WarpNetwork, SubWidth.U32, true, "WarpNetwork 0x113"), // server model
            F(ZoneBase.CorrectNpcHeights, SubWidth.None, true, "CorrectNpcHeights 0x114"), // no sub
            F(ZoneBase.KnownProp, SubWidth.U8, false, "KnownProp 0x115"), // unread
            // ArtDataTintDefinitionManagerData: no sub. The server's one send (Game/Sessions/ZoneIn.cs, ArtTints.Packet: the
            // ArtDataTintDefinitionManagerData model since W3.2) is 16 01 then the first list's u32 count (reader
            // FUN_142bae270); server-to-client only, so no sweep row reads it.
            // Phase 4 core step 3 (was U8; ZoneRegistryTests lists the exception).
            F(ZoneBase.ArtDataTintDefinitionManagerData, SubWidth.None, false, "ArtDataTintDefinitionManagerData 0x116"), // no sub
            F(ZoneBase.Tool, SubWidth.U8, true, "Tool 0x117"), // server model
            F(ZoneBase.Content, SubWidth.U8, false, "Content 0x118"), // unread
            F(ZoneBase.DebugAnimation, SubWidth.U8, false, "DebugAnimation 0x119"), // unread
            F(ZoneBase.DesignBasedStateMachine, SubWidth.U8, false, "DesignBasedStateMachine 0x11A"), // unread
            F(ZoneBase.Interaction, SubWidth.U8, false, "Interaction 0x11B"), // unread
            F(ZoneBase.CharacterCustomization, SubWidth.U8, true, "CharacterCustomization 0x11C") // server model
        );

        /// <summary>The family of <paramref name="family"/>, if the table has it.</summary>
        public static bool TryGet(ZoneBase family, out ZoneFamily entry) => All.TryGetValue(family, out entry);

        /// <summary>A family table of the given entries (one per base; a repeated base throws).</summary>
        public static IReadOnlyDictionary<ZoneBase, ZoneFamily> Table(params ZoneFamily[] families)
        {
            var table = new Dictionary<ZoneBase, ZoneFamily>();
            foreach (ZoneFamily family in families)
                if (!table.TryAdd(family.Base, family))
                    throw new InvalidOperationException($"zone family 0x{(ushort)family.Base:X} is listed twice");
            return table;
        }
    }
}
