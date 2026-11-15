namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The family table, the generated sub constants and the message registry of LandmarkEmulator.Protocol (rewrite
    /// step W0.4, docs/refactor-plan.md "Packet models"): every legacy opcode value gives the same header through the
    /// family table as through the legacy codec, except the listed families whose enum holds fewer sub bytes than the
    /// client writes; the generated constants are the client's id table; the registry refuses duplicates.
    /// </summary>
    public sealed class ZoneRegistryTests
    {
        private static readonly string[] SweepTable = { "LandmarkEmulator.Tests", "Data", "client-subs-695.tsv" };
        private static readonly string[] IdTable = { "LandmarkEmulator.Tests", "Data", "packet_ids_695.tsv" };

        /// <summary>
        /// Families whose legacy enum values hold fewer sub bytes than the family's width: the rest of the client's sub is
        /// the first bytes of the legacy model's body. When such a family moves to new-form models, its header is the
        /// family table's (whole sub) and the model's body starts after it.
        /// </summary>
        private static readonly Dictionary<ZoneBase, string> EnumNarrowerThanFamily = new()
        {
            // EC 00 ss 00: two of the u32's bytes; the other two are the first body bytes today.
            [ZoneBase.TerrainCell] = "enum holds 2 of 4 sub bytes",
            // EA 00 ss 00: the low half; AreaDefinitionHeader reads the high half from the body.
            [ZoneBase.AreaDefinition] = "enum holds 2 of 4 sub bytes",
        };

        private static ZoneMessageRegistry Protocol() => ZoneMessageRegistry.ForProtocol();

        private const string NotAClientFamily = "server-to-server, or a value the 0.695 client's zone dispatcher and id tables do not have";

        /// <summary>
        /// The bases of legacy opcode values that have no family table entry (so no header to compare), with the legacy
        /// value's name and why. Exact: a value whose base loses or gains an entry fails the sweep below until this list
        /// says so. None of them is a family of the 0.695 client: a client-facing base gets a ZoneFamilies entry
        /// (tools/refactor/zone_subs.py EXTRA_FAMILIES when neither client table lists it; the Phase 5 Bases step gave
        /// the last eleven theirs).
        /// </summary>
        private static readonly Dictionary<ushort, (string Reason, string Value)> NotInTheFamilyTable = new()
        {
            [0x2] = (NotAClientFamily, "ReviveRequest"),
            [0x4] = (NotAClientFamily, "ZoneLoginRequest"),
            [0x5] = (NotAClientFamily, "ZoneLoginReply"),
            [0x6] = (NotAClientFamily, "ZoneLogout"),
            [0x7] = (NotAClientFamily, "ZoneIsReady"),
            [0x8] = (NotAClientFamily, "ZoneStats"),
            [0x9] = (NotAClientFamily, "TransferPlayerToServer"),
            [0xA] = (NotAClientFamily, "SavePlayer"),
            [0xB] = (NotAClientFamily, "PlayerTransferServerRequest"),
            [0xC] = (NotAClientFamily, "PlayerTransferServerReply"),
            [0xE] = (NotAClientFamily, "EncounterStatus"),
            [0x15] = (NotAClientFamily, "ProxiedPlayerBase"),
            [0x16] = (NotAClientFamily, "WorldInitiatedPlayerTransferServer"),
            [0x17] = (NotAClientFamily, "ZoneToWorldForPlayer"),
            [0x18] = (NotAClientFamily, "ZoneToZonePacket"),
            [0x19] = (NotAClientFamily, "ClientToTargetClientsZoneWrapped"),
            [0x1C] = (NotAClientFamily, "WorldToZoneForPlayer"),
            [0x1D] = (NotAClientFamily, "PcProfileActivated"),
            [0x20] = (NotAClientFamily, "LogoutPlayer"),
            [0x21] = (NotAClientFamily, "ShutdownZone"),
            [0x22] = (NotAClientFamily, "ZoneReportingClientIsReady"),
            [0x25] = (NotAClientFamily, "VehicleDemolitionDerbyBase"),
            [0x28] = (NotAClientFamily, "SavePlayerTrackedStats"),
            [0x31] = (NotAClientFamily, "DebugBase"),
            [0x33] = (NotAClientFamily, "ImmediatelyDeletePlayerFromZone"),
            [0x36] = (NotAClientFamily, "EncounterInfo"),
            [0x39] = (NotAClientFamily, "PetBase"),
            [0x3A] = (NotAClientFamily, "ZoneQuestStatus"),
            [0x3B] = (NotAClientFamily, "PlayerLocation"),
            [0x3C] = (NotAClientFamily, "PointOfInterestDefinitionRequest"),
            [0x3F] = (NotAClientFamily, "EscrowGivePackage"),
            [0x40] = (NotAClientFamily, "EscrowGotPackage"),
            [0x43] = (NotAClientFamily, "ZoneWorldMiniGameStatus"),
            [0x44] = (NotAClientFamily, "ZoneWorldNpcKnockout"),
            [0x49] = (NotAClientFamily, "WorldZoneRenamePlayerRequest"),
            [0x4A] = (NotAClientFamily, "WorldZoneRenamePlayerReply"),
            [0x4E] = (NotAClientFamily, "WorldZoneSyncTime"),
            [0x50] = (NotAClientFamily, "NpcTransferServerRequest"),
            [0x51] = (NotAClientFamily, "NpcTransferServerReply"),
            [0x52] = (NotAClientFamily, "NpcTransferServer"),
            [0x57] = (NotAClientFamily, "EncounterPlayerLeft"),
            [0x58] = (NotAClientFamily, "EncounterKickPlayer"),
            [0x5D] = (NotAClientFamily, "ZoneTeleportRequest"),
            [0x5E] = (NotAClientFamily, "TradingCardBase"),
            [0x60] = (NotAClientFamily, "LoadWelcomeScreen"),
            [0x61] = (NotAClientFamily, "ShipCombatBase"),
            [0x6C] = (NotAClientFamily, "ZoneWorldPlayerCompletedTutorial"),
            [0x70] = (NotAClientFamily, "LockZoningInRequest"),
            [0x71] = (NotAClientFamily, "LockZoningInReply"),
            [0x73] = (NotAClientFamily, "SnoopedPlayerBase"),
            [0x76] = (NotAClientFamily, "ObjectiveTargetBase"),
            [0x79] = (NotAClientFamily, "TrackedEvent"),
            [0x7B] = (NotAClientFamily, "LoginToUChat"),
            [0x7D] = (NotAClientFamily, "RemoteInteractionRequest"),
            [0x7E] = (NotAClientFamily, "PlayerOutsideZoneBounds"),
            [0x80] = (NotAClientFamily, "PlayerUpdateCamera"),
            [0x81] = (NotAClientFamily, "HousingBase"),
            [0x82] = (NotAClientFamily, "StaticZoneDisconnected"),
            [0x85] = (NotAClientFamily, "BattleMagesBase"),
            [0x86] = (NotAClientFamily, "ValidateDataForZoneOwnedTiles"),
            [0x87] = (NotAClientFamily, "ValidateSpawnLocations"),
            [0x88] = (NotAClientFamily, "WorldToWorldBase"),
            [0x89] = (NotAClientFamily, "PerformAction"),
            [0x8C] = (NotAClientFamily, "UpdateClientCountry"),
            [0x90] = (NotAClientFamily, "RequestSendItemDefinitionsToClient"),
            [0x93] = (NotAClientFamily, "ExternalVendorFulfillmentRequest"),
            [0x95] = (NotAClientFamily, "UpdatePlayerSession"),
            [0x96] = (NotAClientFamily, "UpdateStationAccountProperties"),
            [0x99] = (NotAClientFamily, "LootBase"),
            [0x9D] = (NotAClientFamily, "PlayerUpdateJump"),
            [0xA3] = (NotAClientFamily, "UpdateStartingWalletBalance"),
            [0xA9] = (NotAClientFamily, "ServerActivityLaunchBase"),
            [0xAB] = (NotAClientFamily, "UpdatePlayerFriendStatus"),
            [0xAC] = (NotAClientFamily, "MiniGameChallengeResult"),
            [0xB0] = (NotAClientFamily, "ReplyGuidBank"),
            [0xB1] = (NotAClientFamily, "RequestGuidBank"),
            [0xB2] = (NotAClientFamily, "PlayerUpdatePositionOnPlatform"),
            [0xB4] = (NotAClientFamily, "ZoneMembershipVipInfo"),
            [0xC1] = (NotAClientFamily, "SpotPlayer"),
            [0xC8] = (NotAClientFamily, "UpdatePlayerUnderage"),
            [0xD4] = (NotAClientFamily, "AbilitiesBase"),
            [0xD7] = (NotAClientFamily, "MapRegionBase"),
            [0xD8] = (NotAClientFamily, "SelectiveBroadcast"),
            [0xD9] = (NotAClientFamily, "UniversalSetZoneVars"),
            [0xDA] = (NotAClientFamily, "JoinChannel"),
            [0xDB] = (NotAClientFamily, "LeaveChannel"),
            [0xE2] = (NotAClientFamily, "GetServerPopulationInfo"),
            [0xEB] = (NotAClientFamily, "EnvironmentBase"),
            [0x106] = (NotAClientFamily, "UpdatePlayerRedeemedPromoBundle"),
            [0x108] = (NotAClientFamily, "ZoneToWorldToClientWrappedForCharacterNameLookups"),
            [0x10F] = (NotAClientFamily, "RequestAllInstancedGames"),
            [0x110] = (NotAClientFamily, "RequestZoneData"),
        };

        /// <summary>
        /// Families the sweep table leaves out (tools/refactor/zone_subs.py EXTRA_FAMILIES): client-facing and
        /// server-to-client, read inline by the client's zone dispatcher (or not read at all), so no packet class puts them
        /// into the research trace's table. Each with the sub width the 0.695 client's reader of the family takes and what
        /// that reader does (Phase 5 Bases step; numbers only).
        /// </summary>
        private static readonly Dictionary<ZoneBase, (SubWidth Width, string Reader)> NotInTheSweepTable = new()
        {
            [ZoneBase.ZoneDoneSendingInitialData] = (SubWidth.None, "no sub; reads nothing (marks the initial data done)"),
            [ZoneBase.PointOfInterestDefinitionReply] = (SubWidth.None, "takes the packet and reads none of it"),
            [ZoneBase.UpdateEncounterDataCommon] = (SubWidth.None, "no sub; eleven bools, the whole body"),
            [ZoneBase.ClientServerShuttingDown] = (SubWidth.None, "no sub; reads the base only, then shows the shutdown message"),
            [ZoneBase.ClientLoginFailed] = (SubWidth.None, "takes the packet and reads none of it (the login failed)"),
            [ZoneBase.AdminGuild] = (SubWidth.U16, "i16 sub: the reader of Guild 0x83"),
            [ZoneBase.AdminSocialProfile] = (SubWidth.U16, "i16 sub: the reader of SocialProfile 0x9C"),
            [ZoneBase.Combo] = (SubWidth.None, "takes the packet and reads none of it"),
            [ZoneBase.Grief] = (SubWidth.U8, "u8 sub: 1 grief points, 2 grief level, 3 reset"),
            [ZoneBase.DefinitionFilters] = (SubWidth.U8, "u8 sub: 1, 2 and 3"),
            [ZoneBase.Effects] = (SubWidth.None, "takes the packet and reads none of it"),
            [ZoneBase.BusinessEnvironments] = (SubWidth.None, "no sub; the body starts with a u32 count"),
            [ZoneBase.CombatStateManager] = (SubWidth.U32, "u32 sub: 1 (then a u32 state)"),
        };

        [Fact]
        public void LegacyEnum_GivesTheSameHeader_ThroughTheFamilyTable()
        {
            ZoneMessageRegistry registry = Protocol();
            var different = new List<string>();
            var narrower = new Dictionary<ZoneBase, string>();
            var skipped = new SortedDictionary<ushort, string>();
            int compared = 0;
            foreach (ZoneMessageOpcode opcode in Enum.GetValues<ZoneMessageOpcode>().Distinct())
            {
                byte[] codec = ZoneOpcodeCodec.GetOpcodeBytes(opcode);
                if (registry.LegacyPlace(opcode) is not { } place)
                {
                    // No family table entry: listed in NotInTheFamilyTable (one value per base).
                    ushort skippedBase = (ushort)(codec[0] | codec[1] << 8);
                    skipped[skippedBase] = skipped.TryGetValue(skippedBase, out string other) ? $"{other} + {opcode}" : $"{opcode}";
                    continue;
                }
                (ZoneBase family, uint sub, int subBytes) = place;
                ZoneFamily entry = ZoneFamilies.All[family];
                if (subBytes == 0)
                {
                    // A bare base: the legacy model reads the sub (if any) itself.
                    Assert.Equal(2, codec.Length, $"{opcode}");
                    compared++;
                    continue;
                }
                if (subBytes < entry.SubBytes)
                {
                    narrower[family] = $"enum holds {subBytes} of {entry.SubBytes} sub bytes";
                    byte[] whole = entry.Header(sub);
                    Assert.Equal(codec, whole[..codec.Length], $"{opcode}: the enum's bytes are the start of the family header");
                    continue;
                }
                compared++;
                byte[] header = entry.Header(sub);
                if (!header.SequenceEqual(codec))
                    different.Add($"{opcode} (0x{(uint)opcode:X}): codec {Wire.Show(codec)}, family table {Wire.Show(header)}");
            }
            Assert.Empty(different, "legacy opcodes whose header differs through the family table");
            Assert.Equal(string.Join(", ", EnumNarrowerThanFamily.OrderBy(p => p.Key).Select(p => $"{p.Key}: {p.Value}")),
                string.Join(", ", narrower.OrderBy(p => p.Key).Select(p => $"{p.Key}: {p.Value}")),
                "families whose enum holds fewer sub bytes than the family table");
            Assert.Equal(string.Join("\n", NotInTheFamilyTable.OrderBy(p => p.Key).Select(p => $"0x{p.Key:X} {p.Value.Value}")),
                string.Join("\n", skipped.Select(p => $"0x{p.Key:X} {p.Value}")),
                "legacy values without a family table entry (NotInTheFamilyTable)");
            Assert.True(compared > 400, $"only {compared} values compared");
        }

        /// <summary>
        /// The families outside the sweep table: ZoneDoneSendingInitialData 0x11 and Grief 0xC0 (the server sends both)
        /// have the legacy codec's bytes as their family header, and for Grief the u8 sub the server's writer puts after
        /// them (Game/Combat/Grief.cs Send); every one has the width the 0.695 client's reader takes, so it is verified.
        /// </summary>
        [Fact]
        public void FamiliesOutsideTheSweepTable_HeaderIsTheLegacyCodecs()
        {
            ZoneMessageRegistry registry = Protocol();
            ZoneFamily done = ZoneFamilies.All[ZoneBase.ZoneDoneSendingInitialData];
            Assert.Equal(Wire.Hex("11 00"), ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.ZoneDoneSendingInitialData));
            Assert.Equal(ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.ZoneDoneSendingInitialData), done.Header(0));
            Assert.Equal(SubWidth.None, done.Width);
            Assert.Equal((ZoneBase.ZoneDoneSendingInitialData, 0u, 0), registry.LegacyPlace(ZoneMessageOpcode.ZoneDoneSendingInitialData)!.Value);

            ZoneFamily grief = ZoneFamilies.All[ZoneBase.Grief];
            Assert.Equal(SubWidth.U8, grief.Width);
            Assert.Equal((ZoneBase.Grief, 0u, 0), registry.LegacyPlace(ZoneMessageOpcode.GriefBase)!.Value);
            foreach (byte sub in new byte[] { 1, 2, 3 })   // SetGriefPoints, SetGriefLevel, Reset
            {
                byte[] legacy = ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.GriefBase).Append(sub).ToArray();
                Assert.Equal(legacy, grief.Header(sub), $"Grief sub {sub}");
                Assert.True(grief.TryReadHeader(legacy, out uint read, out _));
                Assert.Equal((uint)sub, read);
            }
            foreach ((ZoneBase family, (SubWidth width, string reader)) in NotInTheSweepTable)
            {
                Assert.Equal(width, ZoneFamilies.All[family].Width, $"{family}: the 0.695 client's reader ({reader})");
                Assert.True(ZoneFamilies.All[family].Verified, $"{family}: its width is the client reader's");
            }
        }

        /// <summary>PlayerUpdate: both enum forms of a sub (0x2600ss "Wire" and 0x2600ss00) are the u32-sub family header.</summary>
        [Fact]
        public void PlayerUpdate_BothEnumForms_AreTheU32FamilyHeader()
        {
            ZoneMessageRegistry registry = Protocol();
            Assert.Equal(Wire.Hex("26 00 58 00 00 00"), ZoneFamilies.All[ZoneBase.PlayerUpdate].Header(0x58));
            Assert.Equal((ZoneBase.PlayerUpdate, 0x58u, 4), registry.LegacyPlace(ZoneMessageOpcode.PlayerUpdateAddLightweightPcWire)!.Value);
            Assert.Equal((ZoneBase.PlayerUpdate, 0x6Cu, 4), registry.LegacyPlace(ZoneMessageOpcode.PlayerUpdateLoading)!.Value);
            Assert.Equal(SubWidth.U32, ZoneFamilies.All[ZoneBase.PlayerUpdate].Width);
        }

        /// <summary>
        /// The opcode codec widens an enum value's sub to the family's header for PlayerUpdate only (rewrite step W3.4:
        /// the family table says so, the codec has no PlayerUpdate case of its own); every other family's values are
        /// written as the enum holds them, TerrainCell's and AreaDefinition's two sub bytes included.
        /// </summary>
        [Fact]
        public void OnlyPlayerUpdate_WidensTheEnumSub()
        {
            Assert.Equal(new[] { ZoneBase.PlayerUpdate }, ZoneFamilies.All.Values.Where(f => f.WidensEnumSub).Select(f => f.Base).ToArray());
            Assert.Equal(Wire.Hex("26 00 49 00 00 00"), ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.PlayerUpdateCurrencyChangeWire));
            Assert.Equal(((ZoneMessageOpcode?)ZoneMessageOpcode.PlayerUpdateCurrencyChangeWire, 6),
                ZoneOpcodeCodec.GetOpcode(Wire.Hex("26 00 49 00 00 00 01")));
        }

        /// <summary>Resources 0xC4: a u32 sequence between the base and the u8 sub (docs/protocol.md 1.3).</summary>
        [Fact]
        public void Resources_HeaderCarriesTheSequence()
        {
            ZoneFamily resources = ZoneFamilies.All[ZoneBase.Resources];
            Assert.Equal(HeaderExtra.Sequence, resources.Extra);
            Assert.Equal(Wire.Hex("C4 00 78 56 34 12 05"), resources.Header(5, 0x12345678));
            Assert.True(resources.TryReadHeader(Wire.Hex("C4 00 78 56 34 12 05 AA"), out uint sub, out uint sequence));
            Assert.Equal(5u, sub);
            Assert.Equal(0x12345678u, sequence);
            Assert.False(resources.TryReadHeader(Wire.Hex("C4 00 78 56 34 12"), out _, out _));
        }

        /// <summary>
        /// Families whose width (or verified flag) in the family table differs from the sweep table, whose width column is
        /// what the server reads from the client, with why. A declared width changes only when the sweep golden changes
        /// in malformed rows alone (docs/packets/recipe.md "Sub widths"); these differ without moving it.
        /// </summary>
        private static readonly Dictionary<ushort, string> WidthExceptions = new()
        {
            [0xEA] = "AreaDefinition: a u32 sub; the enum holds the low half, AreaDefinitionHeader reads the high half",
            [0xC4] = "Resources: a u32 sequence before the u8 sub (verified by the server's writer)",
            [0xEE] = "Projectile: server-to-client only, an i16 sub (core step 3); the client never sends it",
            [0x3] = "PreferencePacket: no sub, the u32 kind is the models' first field (core step 3; BasePreference and PreferencePacketClientXml read it)",
            [0x116] = "ArtDataTintDefinitionManagerData: server-to-client only, no sub (core step 3)",
            [0x14] = "ClientLogout: no sub (W3.8, decided); the client's packet is empty, its model reads nothing",
            [0xF6] = "CharacterSelectSessionRequest: no sub in the header (W3.8); the client's u32 0xFFFFFFFE stays unread, "
                + "the trailing-bytes warning of the legacy path",
            [0x72] = "Ignore: verified by the 0.695 client's reader (a u8 sub, Phase 5 Bases step); the server reads nothing of it",
        };

        /// <summary>The family table has every family of the sweep table, and where the server reads the width today the
        /// two agree (the noted exceptions, <see cref="WidthExceptions"/>).</summary>
        [Fact]
        public void FamilyTable_MatchesTheSweepTable()
        {
            var problems = new List<string>();
            var families = new Dictionary<ushort, (string Width, string Source)>();
            foreach (string[] f in Rows(SweepTable).Skip(1))
                families.TryAdd(Convert.ToUInt16(f[0], 16), (f[2], f[3]));
            foreach ((ushort family, (string width, string source)) in families)
            {
                if (!ZoneFamilies.TryGet((ZoneBase)family, out ZoneFamily entry))
                {
                    problems.Add($"0x{family:X} is not in ZoneFamilies");
                    continue;
                }
                string ours = entry.Width switch { SubWidth.None => "none", SubWidth.U8 => "u8", SubWidth.U16 => "u16", _ => "u32" };
                bool exception = WidthExceptions.ContainsKey(family);
                if (!exception && ours != width)
                    problems.Add($"0x{family:X}: table {width}, ZoneFamilies {ours}");
                bool serverReads = source is "model" or "enum" or "codec" or "raw" or "nosub";
                if (!exception && entry.Verified != serverReads)
                    problems.Add($"0x{family:X}: verified {entry.Verified}, the table's source is {source}");
            }
            foreach (ZoneBase extra in NotInTheSweepTable.Keys)
                if (families.ContainsKey((ushort)extra) || !ZoneFamilies.TryGet(extra, out _))
                    problems.Add($"0x{(ushort)extra:X}: listed as outside the sweep table, but it is in the table or not in ZoneFamilies");
            Assert.Equal(families.Count + NotInTheSweepTable.Count, ZoneFamilies.All.Count,
                "one family table entry per family of the sweep table, plus the families outside it");
            Assert.Equal(Enum.GetValues<ZoneBase>().Length, ZoneFamilies.All.Count, "one entry per ZoneBase member");
            Assert.Empty(problems);
        }

        /// <summary>The generated constants are the client's id table, no more and no less (tools/refactor/zone_subs.py).</summary>
        [Fact]
        public void GeneratedSubs_AreTheClientsIdTable()
        {
            var expected = new HashSet<(ushort, uint)>();
            foreach (string[] f in Rows(IdTable).Skip(1))
            {
                ushort family = Convert.ToUInt16(f[0], 16);
                if (family is not (0x4E7 or 0x4E8))
                    expected.Add((family, Convert.ToUInt32(f[1], 16)));
            }
            var generated = new HashSet<(ushort, uint)>();
            foreach (Type type in ProtocolAssembly.Assembly.GetTypes().Where(t => t.Namespace == "LandmarkEmulator.Protocol.Zone"
                && t.IsAbstract && t.IsSealed && t.Name.EndsWith("Sub", StringComparison.Ordinal)))
            {
                var family = Enum.Parse<ZoneBase>(type.Name[..^"Sub".Length]);
                // One sub may have two names (two client packet groups share ActivityManager 0x8F's numbers).
                foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral))
                    generated.Add(((ushort)family, (uint)field.GetValue(null)!));
            }
            Assert.Empty(expected.Except(generated).Select(p => $"0x{p.Item1:X} sub 0x{p.Item2:X}"), "id table subs without a constant");
            Assert.Empty(generated.Except(expected).Select(p => $"0x{p.Item1:X} sub 0x{p.Item2:X}"), "constants not in the id table");
            Assert.True(generated.Count > 1000, $"{generated.Count} constants");
        }

        /// <summary>The protocol registry builds; its legacy tables are the models' attributes; every new-form model
        /// sits at a sub the client knows (or in a family the client's id table does not list): a sub of the client's id
        /// table (packet_ids_695.tsv), a row of the 0.695 sub table (client-subs-695.tsv, any direction; Phase 4 core
        /// step 2), or a lane's allow-list row of a real sub neither table names (Data/server-subs/&lt;lane&gt;.tsv, its
        /// direction; <see cref="ServerSubs"/>).</summary>
        [Fact]
        public void ProtocolRegistry_Builds_AndItsTablesAreTheAttributes()
        {
            ZoneMessageRegistry registry = Protocol();
            var attributed = ProtocolAssembly.Assembly.GetTypes()
                .Select(t => (Type: t, Attribute: t.GetCustomAttribute<ZoneMessageAttribute>())).Where(x => x.Attribute != null).ToList();
            var legacy = attributed.Where(x => x.Attribute.IsLegacy()).ToList();
            Assert.Equal(legacy.Count, registry.LegacyOpcodes.Count);
            Assert.Equal(legacy.Count(x => typeof(IReadable).IsAssignableFrom(x.Type)), registry.LegacyFactories.Count);
            foreach ((Type type, ZoneMessageAttribute attribute) in legacy)
            {
                Assert.Equal(attribute.Opcode, registry.LegacyOpcodes[type]);
                if (typeof(IReadable).IsAssignableFrom(type))
                {
                    Assert.Equal(type, registry.LegacyFactories[attribute.Opcode].Factory().GetType());
                    Assert.Equal(attribute.PrependSize, registry.LegacyFactories[attribute.Opcode].PrependSize);
                }
            }
            var idTable = Rows(IdTable).Skip(1).Select(f => (Convert.ToUInt16(f[0], 16), Convert.ToUInt32(f[1], 16))).ToHashSet();
            var listedFamilies = idTable.Select(k => k.Item1).ToHashSet();
            HashSet<(ushort, uint)> known = ClientSubs();
            known.UnionWith(idTable);
            var allowed = ServerSubs.All.Select(r => (r.Base, r.Sub, r.Direction)).ToHashSet();
            foreach (ZoneMessageKey key in registry.Places)
                if (key.Sub is uint sub && listedFamilies.Contains((ushort)key.Family))
                    Assert.True(known.Contains(((ushort)key.Family, sub)) || allowed.Contains(((ushort)key.Family, sub, key.Direction)),
                        $"{key}: not in the client's id table or its sub table, and no lane lists it in {ServerSubs.Folder}");
        }

        /// <summary>(family, sub) of every row of the 0.695 sub table with a sub number (the coverage, id-table and server
        /// rows, whatever their direction).</summary>
        private static HashSet<(ushort, uint)> ClientSubs()
            => Rows(SweepTable).Skip(1).Where(f => f[4] != "-").Select(f => (Convert.ToUInt16(f[0], 16), Convert.ToUInt32(f[4], 16))).ToHashSet();

        /// <summary>
        /// The lanes' allow-lists of real subs (Data/server-subs/&lt;lane&gt;.tsv, Phase 4 core step 2): every file is a
        /// work lane's and every row well formed (<see cref="ServerSubs.Parse"/>), listed once, at a family the
        /// client's id table lists (elsewhere no list is needed), not already known to either client table (then the row
        /// is not needed), and of a base its lane owns a row of in the packet-owner tables (tools/refactor/lane_check.py
        /// checks the same on a lane branch).
        /// </summary>
        [Fact]
        public void ServerSubs_AreRealSubsOnlyTheirLaneAdds()
        {
            var idTable = Rows(IdTable).Skip(1).Select(f => (Convert.ToUInt16(f[0], 16), Convert.ToUInt32(f[1], 16))).ToHashSet();
            var listedFamilies = idTable.Select(k => k.Item1).ToHashSet();
            HashSet<(ushort, uint)> known = ClientSubs();
            known.UnionWith(idTable);
            var lanes = new[] { "L1a", "L1b", "L2", "L3", "L4", "L5", "L6", "L7", "L8", "L9", "L10", "L11", "L12", "L13", "TrackD" };
            foreach (string file in ServerSubs.Files())
                Assert.Contains(Path.GetFileNameWithoutExtension(file), lanes);
            var seen = new HashSet<(ushort, uint, Direction)>();
            foreach (ServerSubs.Row row in ServerSubs.All)
            {
                string where = $"{row.File} line {row.Line}";
                Assert.True(seen.Add((row.Base, row.Sub, row.Direction)), $"{where}: listed twice");
                Assert.True(listedFamilies.Contains(row.Base), $"{where}: 0x{row.Base:X} is no family of the client's id table (no list needed)");
                Assert.False(known.Contains((row.Base, row.Sub)), $"{where}: 0x{row.Base:X} sub 0x{row.Sub:X} is in a client table already");
                Assert.True(Architecture.PacketOwners.All.Any(o => o.Owner == row.Lane && Convert.ToUInt16(o.Base, 16) == row.Base),
                    $"{where}: {row.Lane} owns no row of 0x{row.Base:X}");
            }

            // The format, on rows made here.
            IReadOnlyList<ServerSubs.Row> parsed = ServerSubs.Parse("L2", ServerSubs.Header + "\n# note\n\n0xF9\t0x7E\tS>C\tGame/Sites/X.cs Send\n", "x.tsv");
            Assert.Equal(new ServerSubs.Row("L2", 0xF9, 0x7E, Direction.ToClient, "Game/Sites/X.cs Send", "x.tsv", 4), Assert.Single(parsed));
            foreach (string bad in new[] { "0xF9\t0x7E\tboth\tx", "0xF9\t0x7E\tS>C\t", "F9\t0x7E\tS>C\tx", "0xf9\t0x7E\tS>C\tx", "0xF9\t0x7E\tS>C" })
                Assert.Throws<FormatException>(() => ServerSubs.Parse("L2", bad, "x.tsv"));
        }

        // ---- the registry's own rules, on test-only models ------------------------------------------------------------

        private static readonly IReadOnlyDictionary<ZoneBase, ZoneFamily> TestTable = ZoneFamilies.Table(
            new ZoneFamily((ZoneBase)0x7F01, SubWidth.U8, true, "Test U8"),
            new ZoneFamily((ZoneBase)0x7F04, SubWidth.None, true, "Test none"));

        private static class Duplicates
        {
            [ZoneMessage((ZoneBase)0x7F01, 1, Direction.ToServer)]
            public sealed class A : IReadable { public void Read(GamePacketReader reader) { } }

            [ZoneMessage((ZoneBase)0x7F01, 1, Direction.Both)]
            public sealed class B : IReadable { public void Read(GamePacketReader reader) { } }

            [ZoneMessage((ZoneBase)0x7F01, 1, Direction.ToClient)]
            public sealed class C : IWritable { public void Write(GamePacketWriter writer) { } }

            [ZoneMessage((ZoneBase)0x7F04, 1, Direction.ToServer)]
            public sealed class SubOnAFamilyWithout : IReadable { public void Read(GamePacketReader reader) { } }

            [ZoneMessage((ZoneBase)0x7F01, Direction.ToServer)]
            public sealed class NoSubOnAFamilyWithOne : IReadable { public void Read(GamePacketReader reader) { } }

            [ZoneMessage((ZoneBase)0x7F01, 0x100, Direction.ToServer)]
            public sealed class SubTooWide : IReadable { public void Read(GamePacketReader reader) { } }

            [ZoneMessage((ZoneBase)0x7F09, 1, Direction.ToServer)]
            public sealed class UnknownFamily : IReadable { public void Read(GamePacketReader reader) { } }

            [ZoneMessage(ZoneMessageOpcode.KeepAlive)]
            public sealed class LegacyOne : IReadable { public void Read(GamePacketReader reader) { } }

            [ZoneMessage(ZoneMessageOpcode.KeepAlive)]
            public sealed class LegacyTwo : IReadable { public void Read(GamePacketReader reader) { } }
        }

        [Fact]
        public void Registry_RefusesTwoModelsAtOnePlace()
        {
            Assert.Throws<InvalidOperationException>(() => ZoneMessageRegistry.Build(new[] { typeof(Duplicates.A), typeof(Duplicates.B) }, TestTable));
            Assert.Throws<InvalidOperationException>(() => ZoneMessageRegistry.Build(new[] { typeof(Duplicates.B), typeof(Duplicates.C) }, TestTable));
            Assert.Throws<InvalidOperationException>(() => ZoneMessageRegistry.Build(new[] { typeof(Duplicates.LegacyOne), typeof(Duplicates.LegacyTwo) }, TestTable));
            // One each way is two places: no clash.
            ZoneMessageRegistry both = ZoneMessageRegistry.Build(new[] { typeof(Duplicates.A), typeof(Duplicates.C) }, TestTable);
            Assert.Equal(2, both.Places.Count);
            Assert.True(both.HasModels((ZoneBase)0x7F01, Direction.ToServer));
            Assert.True(both.HasModels((ZoneBase)0x7F01, Direction.ToClient));
            Assert.True(both.TryCreate((ZoneBase)0x7F01, 1, Direction.ToServer, out IReadable a) && a is Duplicates.A);
            Assert.False(both.TryCreate((ZoneBase)0x7F01, 1, Direction.ToClient, out _), "a write-only model has no factory");
        }

        [Fact]
        public void Registry_PutsABothModelIntoBothTables()
        {
            ZoneMessageRegistry registry = ZoneMessageRegistry.Build(new[] { typeof(Duplicates.B) }, TestTable);
            Assert.Equal(2, registry.Places.Count);
            Assert.True(registry.TryCreate((ZoneBase)0x7F01, 1, Direction.ToServer, out IReadable s) && s is Duplicates.B);
            Assert.True(registry.TryCreate((ZoneBase)0x7F01, 1, Direction.ToClient, out IReadable c) && c is Duplicates.B);
            Assert.Equal(new ZoneMessageKey((ZoneBase)0x7F01, 1, Direction.ToServer), registry.Keys[typeof(Duplicates.B)]);
        }

        [Fact]
        public void Registry_RefusesASubThatDoesNotFitTheFamily()
        {
            foreach (Type wrong in new[] { typeof(Duplicates.SubOnAFamilyWithout), typeof(Duplicates.NoSubOnAFamilyWithOne),
                typeof(Duplicates.SubTooWide), typeof(Duplicates.UnknownFamily) })
                Assert.Throws<InvalidOperationException>(() => ZoneMessageRegistry.Build(new[] { wrong }, TestTable));
        }

        private static IEnumerable<string[]> Rows(string[] path)
            => File.ReadLines(Repo.PathOf(path)).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('\t'));
    }
}
