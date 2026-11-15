// DevCommands.Debug.cs: part of the partial class DevCommands (main file: DevCommands.cs).
//
// The dev commands of the Debug group (the wiki's Debug commands page, tools/wiki_reference.py). Protocol and research
// probes: raw packets, test terrain cells and block data, dig modes, client Lua, system messages and UI events, log
// dumps of internal state, cave air and vein checks, test switches, guild and mail requests as if the client sent them,
// item slot lists; also the commands no wiki group names (loot / content reload), which the wiki lists under Debug.

namespace LandmarkEmulator.WorldServer.Game.Operations
{
    public static partial class DevCommands
    {
        /// <summary>
        /// Runs the line's command if it is one of the Debug group (<see cref="RunGroups"/>): each case runs it for
        /// <paramref name="targets"/>. <see cref="Outcome.NotMine"/> when the command is not one of this group's.
        /// </summary>
        private static Outcome RunDebug(string raw, string line, string[] parts, List<Player> everyone,
            List<Player> targets, Source commandSource, List<string> replies)
        {
            switch (parts[0])
            {
                case "send":
                    // send <hex bytes>: a raw zone packet, opcode bytes included (e.g. 9A 00 05 ...). Raw packets can
                    // run client Lua too (FirstTimeEventBase Script): the caller / admins only (ClientCodeTargets).
                    byte[] packet = Convert.FromHexString(parts[1].Replace(" ", "").Replace("-", ""));
                    foreach (Player session in targets)
                        session.SendRaw(packet);
                    break;
                case "testcell":
                {
                    // testcell <level> <x> <y> <z> [height 0-65535] [extent] [variant]
                    string[] a = parts[1].Split(' ');
                    ulong id = TerrainStore.CellId(uint.Parse(a[0]), uint.Parse(a[1]), uint.Parse(a[2]), uint.Parse(a[3]));
                    ushort height = a.Length > 4 ? ushort.Parse(a[4]) : (ushort)16384;
                    ushort extent = a.Length > 5 ? ushort.Parse(a[5]) : (ushort)32767;
                    int variant = a.Length > 6 ? int.Parse(a[6]) : 0;
                    ushort origin = a.Length > 7 ? ushort.Parse(a[7]) : variant >= 8 ? Terrain.TestMesh.PositionZero : (ushort)0;
                    byte[] geometry = Terrain.TestMesh.FlatQuad(height, extent, Terrain.TestMesh.Arrays(variant), origin);
                    TerrainStore.SetLayer(id, 0, TerrainStore.LayerBlob(geometry));
                    foreach (Player session in targets)
                        Terrain.ZoneTerrain.SendManifestUpdate(session, id);
                    break;
                }
                case "ringscale":
                    Abilities.HarvestAreaScale = float.Parse(parts[1], CultureInfo.InvariantCulture);
                    foreach (Player session in targets)
                        session.SendCalculatedStats();
                    break;
                case "digmode":
                    // digmode <n>: how digs shape holes (TerrainEdits.OffsetMode): 8 the client's own surface (default),
                    // 5 the old solid shell, 0 no vertices. For side-by-side checks.
                    TerrainEdits.OffsetMode = int.Parse(parts[1]);
                    log.Info($"Dig offset mode {TerrainEdits.OffsetMode}.");
                    break;
                case "rimmode":
                    TerrainEdits.RimMode = int.Parse(parts[1]);
                    break;
                case "livecell":
                {
                    // livecell <level> <x> <y> <z> [height] [variant]: change a cell while players are in the world,
                    // pushed as a block event (damage + CellsUpdate naming the same transaction).
                    string[] a = parts[1].Split(' ');
                    ulong id = TerrainStore.CellId(uint.Parse(a[0]), uint.Parse(a[1]), uint.Parse(a[2]), uint.Parse(a[3]));
                    ushort height = a.Length > 4 ? ushort.Parse(a[4]) : (ushort)40000;
                    int variant = a.Length > 5 ? int.Parse(a[5]) : 10;
                    byte[] geometry = Terrain.TestMesh.FlatQuad(height, 32767, Terrain.TestMesh.Arrays(variant), Terrain.TestMesh.PositionZero);
                    TerrainStore.SetLayer(id, 0, TerrainStore.LayerBlob(geometry));
                    ulong tx = TerrainStore.NewTransaction();
                    var damage = TerrainCellCellBlockDamage.Of(
                        new[] { (id, (IReadOnlyCollection<(ushort, byte)>)new[] { ((ushort)0, (byte)0) }) }, tx);
                    var update = TerrainCellCellsUpdate.OfLegacyBody(TerrainStore.BuildCellsUpdate(new[] { id }, new[] { tx }));
                    foreach (Player session in targets)
                    {
                        session.Send(damage);
                        session.Send(update);
                        session.Send(new TerrainCellZoneProcessingComplete { Transaction = tx });
                    }
                    break;
                }
                case "blockdmg":
                {
                    // blockdmg <level> <x> <y> <z> <firstBlock> <lastBlock> <health%>: probe CellBlockDamage on real terrain.
                    string[] a = parts[1].Split(' ');
                    ulong id = TerrainStore.CellId(uint.Parse(a[0]), uint.Parse(a[1]), uint.Parse(a[2]), uint.Parse(a[3]));
                    ushort first = ushort.Parse(a[4]), last = ushort.Parse(a[5]);
                    byte health = byte.Parse(a[6]);
                    var blocks = new List<(ushort, byte)>();
                    for (int b = first; b <= last; b++)
                        blocks.Add(((ushort)b, health));
                    ulong tx = TerrainStore.NewTransaction();
                    var damage = TerrainCellCellBlockDamage.Of(
                        new[] { (id, (IReadOnlyCollection<(ushort, byte)>)blocks) }, tx);
                    foreach (Player session in targets)
                    {
                        session.Send(damage);
                        session.Send(new TerrainCellZoneProcessingComplete { Transaction = tx });
                    }
                    break;
                }
                case "blockcell":
                {
                    // blockcell <level> <x> <y> <z> <x0> <y0> <z0> <x1> <y1> <z1> [material] [layer] [prefixSize]:
                    // push a voxel box as block data (live).
                    string[] a = parts[1].Split(' ');
                    ulong id = TerrainStore.CellId(uint.Parse(a[0]), uint.Parse(a[1]), uint.Parse(a[2]), uint.Parse(a[3]));
                    int[] box = a.Skip(4).Take(6).Select(int.Parse).ToArray();
                    ushort material = a.Length > 10 ? ushort.Parse(a[10]) : (ushort)390;
                    uint layer = a.Length > 11 ? uint.Parse(a[11]) : 0;
                    bool prefix = a.Length > 12 && a[12] == "1";
                    var blocks = new BlockData();
                    for (int z = box[2]; z <= box[5]; z++)
                        for (int y = box[1]; y <= box[4]; y++)
                            for (int x = box[0]; x <= box[3]; x++)
                                blocks.SetSolid(BlockData.Index(x, y, z), material);
                    byte[] voxelBytes = blocks.Serialize();
                    byte[] blob = prefix ? TerrainStore.LayerBlob(voxelBytes) : TerrainStore.Pack(voxelBytes);
                    byte[] update = TerrainStore.BuildBlocksUpdate(id, layer, (uint)GameClock.TickCount, blob);
                    targets.SendToAll(TerrainCellCellsUpdate.OfLegacyBody(update));
                    log.Info($"blockcell: {voxelBytes.Length} raw bytes, {blob.Length} blob bytes.");
                    break;
                }
                case "rezonecave":
                    // rezonecave: test only. A random cavern through Teleport.Rezone (ClientBeginZoning).
                    foreach (Player session in targets)
                        if (Caves.RandomCavern() is System.Numerics.Vector3 at)
                        {
                            if (session.OnHomeContinent)
                                Teleport.To(session, at, snapToGround: false, loadingScreen: true);
                            else
                                Teleport.ToZone(session, at, TerrainStore.HomeContinent);
                            log.Info($"rezone to cavern {at}");
                        }
                    break;
                case "guildpacket":
                {
                    // guildpacket <sub hex> <body hex>: handle a GuildBase request as if the player's client sent
                    // it (tests the roster's right-click requests, which can't be driven through client Lua).
                    string[] a = parts[1].Split(' ');
                    foreach (Player session in targets)
                    {
                        ushort sub = Convert.ToUInt16(a[0], 16);
                        Social.SocialServices.Service.Guild(session, new SubMessage
                        {
                            Family = ZoneBase.Guild, Sub = sub, WireSub = sub, Body = Convert.FromHexString(a.Length > 1 ? a[1] : ""),
                        });
                    }
                    break;
                }
                case "mailpacket":
                {
                    // mailpacket <sub hex> <body hex>: handle a MailBase request as if the player's client sent it
                    // (tests compose, whose window object client Lua can't build).
                    string[] a = parts[1].Split(' ');
                    uint sub = Convert.ToUInt32(a[0], 16);
                    byte[] body = Convert.FromHexString(a.Length > 1 ? a[1] : "");
                    foreach (Player session in targets)
                        Social.SocialServices.Service.Mail(session, new SubMessage { Family = ZoneBase.Mail, Sub = sub, WireSub = sub, Body = body });
                    break;
                }
                case "lua":
                {
                    // lua <Table:Function or Table.Function> [a b c]: run a Lua function in the client
                    // (InteractionRunClientLua) with up to three numbers. Client code: the caller / admins only
                    // (ClientCodeTargets, setting DevClientCodeOnOthers).
                    string[] a = parts[1].Split(' ');
                    float N(int i) => a.Length > i ? float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture) : 0f;
                    float n1 = N(1), n2 = N(2), n3 = N(3);
                    foreach (Player session in targets)
                        ClientLua.DevRun(session, a[0], n1, n2, n3);
                    break;
                }
                case "pinatafor":
                    // pinatafor <item> [item…]: the loot chunk model each resource item drops (LootPinata.txt id).
                    log.Info(string.Join(", ", parts[1].Split(' ').Select(x => $"{x} → {LootPinatas.PinataFor(uint.Parse(x))}")));
                    break;
                case "ambients":
                    // ambients: items whose definition carries an ambient composite effect.
                    log.Info("ambient effects: " + string.Join(", ", Inventory.ItemDefinitionManager.All.Where(d => d.AmbientEffect != 0)
                        .Select(d => $"{d.Id}={d.AmbientEffect}")));
                    break;
                case "weaponkeywords":
                    Combat.WeaponCombat.SendKeywords = parts.Length < 2 || parts[1].Trim() != "off";
                    log.Info($"weapon keywords {(Combat.WeaponCombat.SendKeywords ? "on" : "off")}");
                    break;
                case "itemslot":
                {
                    // itemslot <equipment slot id>: up to 30 item definitions worn in that slot (8 = chest armour).
                    // itemslot <slot> [model text]: optionally only models containing the text (e.g. _Bow_).
                    string[] q = parts[1].Trim().Split(' ');
                    uint want = uint.Parse(q[0]);
                    var hits = Inventory.ItemDefinitionManager.All.Where(d => d.EquipSlotId == want
                        && (q.Length < 2 || (d.ModelFile ?? "").Contains(q[1]))).OrderBy(d => d.Id).ToList();
                    log.Info($"itemslot {want}: {hits.Count} item(s): " + string.Join(", ", hits.Take(30).Select(d => $"{d.Id} '{d.ModelFile}'")));
                    break;
                }
                case "loot":
                case "content":
                    // loot reload | content reload: reload ContentTables (baked + /data/content) without a world restart.
                    {
                        string sub = parts.Length > 1 ? parts[1].Trim() : "";
                        if (!string.Equals(sub, "reload", StringComparison.OrdinalIgnoreCase))
                        {
                            Reply(commandSource, replies, "usage: " + UsageOf(parts[0]));
                            break;
                        }
                        string err = ContentTables.Reload();
                        string msg = err == null
                            ? $"ContentTables reloaded (override {ContentTables.OverrideRoot()})."
                            : $"ContentTables reload failed — kept previous tables: {err}";
                        Reply(commandSource, replies, msg);
                        log.Info(msg);
                    }
                    break;
                case "lastmove":
                    foreach (Player session in targets)
                        log.Info($"last full movement: {BitConverter.ToString(session.LastFullMovement ?? Array.Empty<byte>())}");
                    break;
                case "slotitems":
                {
                    // slotitems <equip slot id>: item definitions for that equipment slot (1 outfit, 2 main hand,
                    // 3 accessory, 4 feet, 5 hook, 8 chest).
                    uint wantSlot = uint.Parse(parts[1]);
                    foreach (var d in Inventory.ItemDefinitionManager.All.Where(d => d.EquipSlotId == wantSlot).Take(60))
                        log.Info($"slot {wantSlot}: item {d.Id} {LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(d.NameId)} model '{d.ModelFile}' tint '{d.TintAlias}'");
                    log.Info($"slot {wantSlot}: {Inventory.ItemDefinitionManager.All.Count(d => d.EquipSlotId == wantSlot)} definitions");
                    break;
                }
                case "abilitystats":
                {
                    // abilitystats: the abilities the captured item definitions name (distinct ids, by type and input).
                    var all = Inventory.ItemDefinitionManager.All.SelectMany(d => d.Abilities.Select(a => (d, a))).ToList();
                    var ids = all.Select(x => x.a.AbilityId).Distinct().OrderBy(x => x).ToList();
                    log.Info($"abilitystats: {ids.Count} distinct abilities on {all.Select(x => x.d.Id).Distinct().Count()} items ({all.Count} item-ability links).");
                    foreach (var g in all.GroupBy(x => (x.a.Type, x.a.Input, x.a.Category)).OrderByDescending(g => g.Count()))
                        log.Info($"abilitystats: type {g.Key.Type} input '{g.Key.Input}' category '{g.Key.Category}': {g.Select(x => x.a.AbilityId).Distinct().Count()} abilities, {g.Count()} items");
                    log.Info($"abilitystats ids: {string.Join(",", ids)}");
                    break;
                }
                case "whoami":
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName}: guid 0x{session.PlayerGuid:X}, zone {session.ZoneId}, position {session.Position}, target 0x{session.CurrentTarget:X}");
                    break;
                case "cellcompare":
                    // cellcompare on|off: log how the stored cell compares with each edit's cell, and whether a selection Delete / Cut's client layer versions name the server's result (Building.CompareWithClient).
                    Building.CompareWithClient = parts.Length > 1 && parts[1].Trim() == "on";
                    log.Info($"Cell compare after edits: {(Building.CompareWithClient ? "on" : "off")}.");
                    break;
                case "observed":
                    // observed <operation> [size m]: sends the player a ResponseObserved (another player's edit
                    // effect, Building.SendObserved) for a box of that size 3 m in front of their feet.
                    foreach (Player session in targets)
                    {
                        string[] a = parts.Length > 1 ? parts[1].Trim().Split(' ') : Array.Empty<string>();
                        uint op = a.Length > 0 && uint.TryParse(a[0], out uint o) ? o : 0;
                        double size = a.Length > 1 && double.TryParse(a[1], System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out double m) ? m * 10 : 20;
                        double x = session.Position.X * 10 + 30, y = session.Position.Y * 10, z = session.Position.Z * 10;
                        Building.SendObserved(new[] { session }, op, (x, y, z), (x + size, y + size, z + size));
                        log.Info($"Sent {session.CharacterName} ResponseObserved {op} ({size / 10} m box).");
                    }
                    break;
                case "uievent":
                    // uievent <id>: as if the client reported UIEventTriggered <id> (goal hooks, first-time help).
                    foreach (Player session in targets)
                    {
                        Achievements.UiEvent(session, uint.Parse(parts[1]));
                        FirstTimeEvents.UiEvent(session, uint.Parse(parts[1]));
                    }
                    break;
                case "portraitcrc":
                    // portraitcrc <crc hex>: as if the client sent AddClientPortraitCrc (tests the upload check).
                    foreach (Player session in targets)
                        WorldChannelServices.Commerce.PortraitCrc(session, Convert.ToUInt32(parts[1].Trim(), 16));
                    break;
                case "luacode":
                    // luacode <Lua code>: run a line of Lua in the client (ClientLua.RunCode). Client code: the caller
                    // / admins only (ClientCodeTargets, setting DevClientCodeOnOthers).
                    foreach (Player session in targets)
                        ClientLua.DevRunCode(session, parts[1]);
                    break;
                case "luas":
                    // luas <Table.Method> [arg arg ...]: call a client Lua function with string arguments. Client
                    // code: the caller / admins only.
                    foreach (Player session in targets)
                        ClientLua.DevRunWithArgs(session, parts[1].Split(' ')[0], parts[1].Split(' ').Skip(1).ToArray());
                    break;
                case "stream":
                    // stream: why surface objects are (not) streaming to each player.
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName}: zone {session.ZoneId} at {session.Position}, nostream {NoStreaming}, "
                            + $"heights {TerrainHeights.Has(session.ZoneId)}, arriving {session.IsArriving}; {Creatures.Describe(session)}");
                    break;
                case "spirefull":
                    Spire.SendFullAtOnce = parts.Length < 2 || parts[1] != "off";
                    break;
                case "gamelabels":
                    InstancedGames.ControlLabels = parts.Length < 2 || parts[1] != "off";
                    break;
                case "sysmsg":
                {
                    // sysmsg id <text id> [name=value ...] | sysmsg key <key or text> | sysmsg chan7 <text>:
                    // PacketShowSystemMessage / a channel-7 chat line, to compare what the client shows.
                    string[] a = parts[1].Split(' ', 2);
                    foreach (Player session in targets)
                    {
                        if (a[0] == "id")
                        {
                            string[] f = a[1].Split(' ');
                            var ps = f.Skip(1).Select(x => x.Split('=', 2)).Where(x => x.Length == 2).Select(x => (x[0], x[1])).ToArray();
                            SystemMessages.Show(session, uint.Parse(f[0]), ps);
                        }
                        else if (a[0] == "key")
                            SystemMessages.ShowKey(session, a[1]);
                        else
                            Chat.SystemChannel(session, a[1]);
                        log.Info($"sysmsg {parts[1]} sent to {session.CharacterName}.");
                    }
                    break;
                }
                case "propslide":
                {
                    // propslide <guid hex> dx dy dz [seconds]: L135 probe — sends a movement (PlayerUpdate Position,
                    // as creatures move) for the prop's transient id towards its spot + offset, to see whether the
                    // client moves a placed prop that way (Magical Platform movement). The server's record is unchanged.
                    string[] a = parts[1].Split(' ');
                    ulong slideGuid = Convert.ToUInt64(a[0].Replace("0x", ""), 16);
                    var slide = new System.Numerics.Vector3(float.Parse(a[1]), float.Parse(a[2]), float.Parse(a[3]));
                    if (Props.Find(slideGuid) is Props.PlacedProp slid)
                    {
                        var from = new System.Numerics.Vector3(slid.Spawn.Position.X, slid.Spawn.Position.Y, slid.Spawn.Position.Z);
                        float seconds = a.Length > 4 ? float.Parse(a[4]) : 0f;
                        var velocity = seconds > 0f ? slide / seconds : System.Numerics.Vector3.Zero;
                        byte[] movement = Creatures.MovementBody(from + slide, 0f, velocity);
                        foreach (Player viewer in PlayerManager.InZone(slid.Zone))
                            Network.MovementFanout.Queue(viewer.Session, slid.Spawn.TransientId, movement);
                        log.Info($"propslide: 0x{slideGuid:X} (transient {slid.Spawn.TransientId}) → {from + slide}.");
                    }
                    break;
                }
                case "harvestfail":
                    // harvestfail <reason> [resource]: the client's harvest failure message (Gathering.HarvestFail).
                    foreach (Player session in targets)
                    {
                        string[] a = parts[1].Split(' ');
                        Gathering.HarvestFail(session, uint.Parse(a[0]), a.Length > 1 ? uint.Parse(a[1]) : 0);
                    }
                    break;
                case "durability":
                {
                    // durability <item def> <value>: sends a carried item's ItemUpdate +0x24 field (test). The
                    // client names it ConsumedCount (item +0xd4, clamped to the count), not durability.
                    string[] a = parts[1].Split(' ');
                    foreach (Player session in targets)
                        foreach (var item in session.Inventory.Items.Where(i => i.ItemDefinitionId == uint.Parse(a[0])))
                            session.EnqueueMessage(new ClientUpdateItemUpdate
                            {
                                Guid = item.Id, Count = item.Count, Slot = item.Slot, Container = item.Container,
                                ConsumedCount = uint.Parse(a[1])
                            });
                    break;
                }
                case "npcmode":
                    // npcmode <n>: creature spawn control mode for later spawns (0 = client ignores positions).
                    Creatures.ControlMode = sbyte.Parse(parts[1]);
                    log.Info($"Creature control mode {Creatures.ControlMode}.");
                    break;
                case "caveair":
                {
                    // caveair <gx gy gz> (global dm): is the client's generated world cave air there?
                    string[] c = parts[1].Split(' ');
                    log.Info($"caveair {parts[1]}: {CavePieces.IsAir(double.Parse(c[0]), double.Parse(c[1]), double.Parse(c[2]))}");
                    break;
                }
                case "veintest":
                {
                    // veintest: the vein port against fixed inputs (compare with the Python reference).
                    var defs = VeinGenerator.LoadDefinitions();
                    foreach (uint vid in new uint[] { 233, 239, 246 })
                    {
                        var d = defs[vid];
                        var pts = VeinGenerator.Walk(d, (25584000.0 + 1234.0, 30000.0 + 77.0, 25564500.0 + 555.0), (0.2, -0.9, 0.1), 987654321u);
                        var cells = VeinGenerator.CellsOf(d, pts);
                        long vox = 0, chk = 0;
                        foreach (var c in cells)
                            foreach (var ((x, y, z), m) in VeinGenerator.ApplyCell(d, pts, c, (_, _, _) => true))
                            {
                                vox++;
                                chk += x * 7 + y * 13 + z * 31 + m;
                            }
                        var last = pts[^1];
                        log.Info($"veintest {vid} {d.Name} pts {pts.Count} last ({last.X:F3}, {last.Y:F3}, {last.Z:F3}, {last.Width:F3}) {last.Seed} cells {cells.Count} vox {vox} chk {chk}");
                    }
                    var g = new VeinGenerator.SpawnRandom(12345);
                    log.Info($"veintest rng {g.Next():F12} {g.Next():F12} {g.Next():F12}");
                    break;
                }
                case "stampdry":
                {
                    // stampdry [n]: counts outpost n's template voxels as the stamp sees them (air / cave air), writes nothing.
                    var o = Outposts.ByIndex(parts.Length > 1 ? int.Parse(parts[1]) : 0);
                    var t = VoxelTemplate.Load(System.IO.Path.Combine(VoxelTemplate.Folder, o.Ruin + ".otd"));
                    long changedCount = 0, airCount = 0, caveAir = 0;
                    string sample = "";
                    var hist = new Dictionary<(byte, ushort), long>();
                    foreach (var cell in t.Cells)
                        for (int i = 0; i < BlockData.Count; i += 7)
                        {
                            if ((cell.Changed[i >> 3] & (0x80 >> (i & 7))) == 0)
                                continue;
                            changedCount++;
                            byte f = cell.Blocks.Flags[i];
                            ushort m = cell.Blocks.Materials[i];
                            hist[(f, m)] = hist.GetValueOrDefault((f, m)) + 1;
                            bool air = (f & 1) != 0 && (m == 0 || m == 0xFFFC);
                            if (!air)
                                continue;
                            airCount++;
                            int x = i % 40, y = i / 40 % 40, z = i / 1600;
                            long gx = o.Corner.X + cell.X * 40L + x, gy = o.Corner.Y + cell.Y * 40L + y, gz = o.Corner.Z + cell.Z * 40L + z;
                            if (CavePieces.IsAir((gx + 0.5) * 4, (gy + 0.5) * 4, (gz + 0.5) * 4, o.Zone))
                                caveAir++;
                            else if (sample.Length == 0 && y > 30)
                                sample = $"rock at voxel ({gx},{gy},{gz}) flags {f} mat {m}";
                        }
                    // The column through the template's middle: per 1 m (2-3 voxels), T = template solid, a = template air,
                    // f = interior air, v = vertex-only, . = not written; then C = cave air / R = cave rock.
                    {
                        var byCell = t.Cells.ToDictionary(c => (c.X, c.Y, c.Z));
                        long mx = t.Size.X / 2, mz = t.Size.Z / 2;
                        var col = new System.Text.StringBuilder();
                        var cave = new System.Text.StringBuilder();
                        for (long vy = 0; vy < Math.Min(t.Size.Y, 120); vy += 3)
                        {
                            char ch = '.';
                            if (byCell.TryGetValue(((int)(mx / 40), (int)(vy / 40), (int)(mz / 40)), out var cc))
                            {
                                int i = BlockData.Index((int)(mx % 40), (int)(vy % 40), (int)(mz % 40));
                                if ((cc.Changed[i >> 3] & (0x80 >> (i & 7))) != 0)
                                {
                                    byte f = cc.Blocks.Flags[i]; ushort m = cc.Blocks.Materials[i];
                                    ch = (f & 1) == 0 ? 'v' : m == 0 ? 'a' : m == 0xFFFC ? 'f' : 'T';
                                }
                            }
                            col.Append(ch);
                            cave.Append(CavePieces.IsAir((o.Corner.X + mx + 0.5) * 4, (o.Corner.Y + vy + 0.5) * 4, (o.Corner.Z + mz + 0.5) * 4, o.Zone) ? 'C' : 'R');
                        }
                        log.Info($"stampdry column (bottom up, 1.2 m steps): template {col} / cave {cave}");
                    }
                    log.Info($"stampdry {o.Name}: every 7th voxel: {changedCount} changed, {airCount} air, {caveAir} on cave air; corner {o.Corner}; {sample}; top (flags, material): " + string.Join(", ", hist.OrderByDescending(h => h.Value).Take(6).Select(h => $"{h.Key}={h.Value}")));
                    break;
                }
                case "isair":
                {
                    // isair [n]: cave air (CavePieces.IsAir) on a vertical line through outpost n's floor middle, every 4 m.
                    var o = Outposts.ByIndex(parts.Length > 1 ? int.Parse(parts[1]) : 0);
                    var sb = new System.Text.StringBuilder($"outpost {o.Name} floor {o.Floor}:");
                    for (int dy = -8; dy <= 40; dy += 4)
                    {
                        var g = TerrainEdits.ToGlobal(o.Floor + new System.Numerics.Vector3(0, dy, 0));
                        sb.Append($" {dy}:{(CavePieces.IsAir(g.Item1, g.Item2, g.Item3, o.Zone) ? "air" : "rock")}");
                    }
                    log.Info(sb.ToString());
                    break;
                }
                default:
                    return Outcome.NotMine;
            }
            return Outcome.Ran;
        }
    }
}
