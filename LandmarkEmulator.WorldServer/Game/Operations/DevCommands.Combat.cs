// DevCommands.Combat.cs: part of the partial class DevCommands (main file: DevCommands.cs).
//
// The dev commands of the Combat group (the wiki's Combat commands page, tools/wiki_reference.py). Combat and
// creatures: the held weapon's attacks, projectiles, hits on and by creatures, spawning and clearing creatures, world
// NPC helpers, attack and caster info, combat statuses and states, the combat test switches, creature pathing and
// sight, creature weapons.

namespace LandmarkEmulator.WorldServer.Game.Operations
{
    public static partial class DevCommands
    {
        /// <summary>
        /// Runs the line's command if it is one of the Combat group (<see cref="RunGroups"/>): each case runs it for
        /// <paramref name="targets"/>. <see cref="Outcome.NotMine"/> when the command is not one of this group's.
        /// </summary>
        private static Outcome RunCombat(string raw, string line, string[] parts, List<Player> everyone,
            List<Player> targets, Source commandSource, List<string> replies)
        {
            switch (parts[0])
            {
                case "creatures":
                    foreach (Player session in targets)
                        log.Info(Creatures.Describe(session));
                    break;
                case "attackinfo":
                    // attackinfo [ids]: how weapon casts are classified (kind, damage ×, Energy cost).
                    foreach (string id in (parts.Length > 1 ? parts[1] : "760 816 761 1181 1182 799 801 1049 1050 1051").Split(' '))
                        log.Info($"attack {id}: {WeaponAttacks.KindOf(uint.Parse(id))} ×{WeaponAttacks.DamageMultiplier(uint.Parse(id))} energy {WeaponAttacks.EnergyCost(uint.Parse(id))}");
                    break;
                case "meleetargeters":
                    // meleetargeters on|off: melee weapon replies with or without their client Sweep targeter
                    // (WeaponCombat.Targeters, L170); the targeted players get their attack info again.
                    Combat.WeaponCombat.MeleeTargeters = parts.Length < 2 || parts[1].Trim() != "off";
                    foreach (Player session in targets)
                        Combat.WeaponCombat.SendAttackInfo(session);
                    log.Info($"melee targeters {(Combat.WeaponCombat.MeleeTargeters ? "on" : "off")}");
                    break;
                case "blockvisible":
                    // blockvisible on|off: blocking stances shown to the other clients or not (BlockStanceVisible,
                    // Combat.BlockStance, L170) until the restart; stances already shown still end normally.
                    Combat.BlockStance.Visible = parts.Length < 2 || parts[1].Trim() != "off";
                    log.Info($"block stances {(Combat.BlockStance.Visible ? "shown" : "not shown")} to other clients");
                    break;
                case "blockstances":
                    // blockstances: the blocking stances up now (guid, arc, end, clients told), in the log.
                    log.Info($"block stances: {Combat.BlockStance.DevState()}");
                    break;
                case "fire":
                    // fire [power]: the held weapon's Basic / Power attack straight ahead (no input; WeaponCombat).
                    foreach (Player session in targets)
                        log.Info($"fire: {session.CharacterName} hit {Combat.WeaponCombat.DevFire(session, parts.Length > 1 && parts[1].Trim() == "power")}");
                    break;
                case "projectile":
                {
                    // projectile <definition> [distance] [speed]: projectiles fly at the player from N / S / E / W
                    // (Projectiles family 0xEE, L138); Delete at arrival. speed 0 = the definition's own.
                    string[] a = parts[1].Split(' ');
                    uint def = uint.Parse(a[0]);
                    float dist = a.Length > 1 ? float.Parse(a[1], CultureInfo.InvariantCulture) : 20f;
                    float speed = a.Length > 2 ? float.Parse(a[2], CultureInfo.InvariantCulture) : 4f;
                    foreach (Player session in targets)
                    {
                        // a 4th argument "r": positions in the remote frame (local + zone origin / 10) instead of the local one.
                        var frame = a.Length > 3 && a[3] == "r" ? WorldFrame.RemoteOffset : System.Numerics.Vector3.Zero;
                        var aim = session.Position + frame + new System.Numerics.Vector3(0f, 1.2f, 0f);
                        var viewers = new[] { session };
                        // From the four compass points at once, so one is in the camera's view.
                        foreach (var side in new[] { System.Numerics.Vector3.UnitX, -System.Numerics.Vector3.UnitX, System.Numerics.Vector3.UnitZ, -System.Numerics.Vector3.UnitZ })
                        {
                            var origin = aim + side * dist + new System.Numerics.Vector3(0f, 2f, 0f);
                            uint id = Projectiles.NewId();
                            Projectiles.Create(viewers, id, def, origin, aim - origin, 0, aim, session.PlayerGuid, speed);
                            float seconds = (speed > 0f ? dist / speed : dist / 25f) + 0.1f;
                            log.Info($"projectile {id}: definition {def}, from {origin} at {speed} m/s, delete in {seconds:F1} s");
                            _ = GameClock.Delay(System.TimeSpan.FromSeconds(seconds)).ContinueWith(_ => Projectiles.Delete(viewers, id, aim, true, session.PlayerGuid));
                        }
                    }
                    break;
                }
                case "hitnear":
                    // hitnear <damage>: the nearest creature takes a hit from this player.
                    foreach (Player session in targets)
                        Creatures.DevHitNearest(session, parts.Length > 1 ? uint.Parse(parts[1]) : 50u, 30f);
                    break;
                case "struck":
                    // struck [damage] [count]: the nearest creature (30 m) hits this player [count] times through the
                    // normal path (blocks, Harden, shields, the armour's defensive passives: Crashing Waves, Frost
                    // Lord's Guard, Harden explosions …; each passive that fires logs "<name> passive: …").
                    {
                        string[] a = parts.Length > 1 ? parts[1].Split(' ') : Array.Empty<string>();
                        uint dmg = a.Length > 0 ? uint.Parse(a[0]) : 20u;
                        int count = a.Length > 1 ? Math.Clamp(int.Parse(a[1]), 1, 50) : 1;
                        foreach (Player session in targets)
                        {
                            int landed = 0;
                            for (int i = 0; i < count && Creatures.DevStruckByNearest(session, dmg, 30f); i++)
                                landed++;
                            log.Info($"{session.CharacterName}: struck {landed} time(s) for {dmg} by the nearest creature{(landed == 0 ? " (none within 30 m)" : "")}.");
                        }
                    }
                    break;
                case "slay":
                    // slay [radius]: the nearest creature dies as if this player killed it (loot bag, goals).
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName}: slay {(Creatures.DevSlayNearest(session, parts.Length > 1 ? float.Parse(parts[1]) : 30f) ? "done" : "nothing near")}.");
                    break;
                case "clearcreatures":
                    // clearcreatures [radius]: kills creatures near the player (they respawn later).
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName}: {Creatures.DevKillNear(session, parts.Length > 1 ? float.Parse(parts[1]) : 60f)} creature(s) cleared.");
                    break;
                case "creature":
                {
                    // creature <kobold|runt|shaman|skeleton|slaug|ogre> [dx dz]: a hostile creature near the player.
                    string[] k = parts.Length > 1 ? parts[1].Split(' ') : new[] { "kobold" };
                    float dx = k.Length > 2 ? float.Parse(k[1]) : 0f, dz = k.Length > 2 ? float.Parse(k[2]) : 6f;
                    foreach (Player session in targets)
                        Creatures.SpawnNear(session, dx, dz, k[0]);
                    break;
                }
                case "kobold":
                    // kobold [dx dz]: a hostile kobold next to the player.
                    {
                        string[] k = parts.Length > 1 ? parts[1].Split(' ') : new[] { "0", "6" };
                        foreach (Player session in targets)
                            Creatures.SpawnNear(session, float.Parse(k[0]), float.Parse(k[1]));
                    }
                    break;
                case "npc":
                {
                    // npc <model> [dx dz]: spawn a creature model next to the player (visual test).
                    // npc reload | goto <id> | reset | flag <id> <key> [value]: world NPC scripting helpers.
                    string[] a = parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (a.Length > 0 && a[0] is "reload" or "goto" or "talk" or "reset" or "flag")
                    {
                        foreach (Player session in targets)
                            log.Info($"npc: {Npc.WorldNpcs.DevCommand(session, a)}");
                        break;
                    }
                    foreach (Player session in targets)
                    {
                        var at = session.Position + new System.Numerics.Vector3(a.Length > 2 ? float.Parse(a[1]) : 3f, 0f, a.Length > 2 ? float.Parse(a[2]) : 3f);
                        if (TerrainHeights.HeightAt(at.X, at.Z, session.ZoneId) is float gy)
                            at.Y = gy;
                        session.EnqueueMessage(new PlayerUpdateAddLightweightNpc
                        {
                            Guid = 0x5000_0000_0000_0000ul | (ulong)GameClock.TickCount64,
                            TransientId = TransientIds.Next(),
                            ModelId = uint.Parse(a[0]),
                            Position = new System.Numerics.Vector4(at, 1f)
                        });
                    }
                    break;
                }
                case "creatureweapon":
                {
                    // creatureweapon <creature guid hex | near> <Wield_*.adr | off> [tint alias]: puts a weapon actor
                    // in a creature's main hand (EquipmentSetCharacterEquipmentSlot slot 2 to the players that have
                    // it as a full entity; CreatureWeapons, OPEN-LEADS L95), whatever CreatureWeapons is set to.
                    // "near" = the creature nearest the command's player (30 m).
                    string[] f = parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    var guids = new List<ulong>();
                    if (f[0].Equals("near", StringComparison.OrdinalIgnoreCase))
                        foreach (Player session in targets)
                            guids.Add(Creatures.NearestGuid(session, 30f));
                    else
                        guids.Add(ulong.Parse(f[0], System.Globalization.NumberStyles.HexNumber));
                    string model = f.Length > 1 && !f[1].Equals("off", StringComparison.OrdinalIgnoreCase) ? f[1] : null;
                    foreach (ulong guid in guids)
                        log.Info($"creatureweapon {parts[1]}: {(guid == 0 ? null : Creatures.DevWeapon(guid, model, f.Length > 2 ? f[2] : "")) ?? "no such creature"}");
                    break;
                }
                case "casterinfo":
                    // casterinfo <ability>: sends that item ability's CasterInfoReply unasked (what the client
                    // gets when it asks because the item is held), e.g. to check the sickle's arc in a test.
                    if (Inventory.ItemDefinitionManager.FindAbility(uint.Parse(parts[1])) is { } src)
                        foreach (Player session in targets)
                            session.EnqueueMessage(Abilities.BuildItemAbilityInfo(src.Item, src.Ability));
                    break;
                case "sight":
                    // sight: line-of-sight check of the creatures near the player (Game/Sessions/Sight.cs), logged.
                    foreach (Player session in targets)
                        foreach (string sightLine in Creatures.DevSight(session))
                            log.Info($"sight {session.CharacterName}: {sightLine}");
                    break;
                case "pathing":
                {
                    // pathing [on|off]: creature navigation (Game/World/Pathing, TASKS 6.61) — the walkable floors at the
                    // player's spot and each creature within 40 m (nav kind, straight line to the player, path), logged;
                    // on / off switches it until the restart (setting CreaturePathing).
                    string arg = parts.Length > 1 ? parts[1].Trim().ToLowerInvariant() : "";
                    if (arg is "on" or "off")
                    {
                        Pathing.Enabled = arg == "on";
                        log.Info($"pathing: creature navigation {arg} until the restart.");
                    }
                    foreach (Player session in targets)
                        foreach (string pathLine in Creatures.DevPathing(session))
                            log.Info($"pathing {session.CharacterName}: {pathLine}");
                    break;
                }
                case "sitepathing":
                {
                    // sitepathing [on|off]: story creatures' build-site navigation (Pathing site grids, OPEN-LEADS L133)
                    // — every site / dug outpost grid held, logged; on / off switches it until the restart (setting
                    // SitePathing).
                    string arg = parts.Length > 1 ? parts[1].Trim().ToLowerInvariant() : "";
                    if (arg is "on" or "off")
                    {
                        Pathing.SitesEnabled = arg == "on";
                        log.Info($"sitepathing: site navigation {arg} until the restart.");
                    }
                    List<string> siteLines = Pathing.ExplainSites();
                    if (siteLines.Count == 0)
                        log.Info($"sitepathing: no site grids held (site navigation {(Pathing.SitesEnabled ? "on" : "off")}).");
                    foreach (string siteLine in siteLines)
                        log.Info($"sitepathing: {siteLine}");
                    break;
                }
                case "weaponattack":
                    // weaponattack basic|charged|power|special [times]: the held weapon's attack at the nearest
                    // creature (Combat.WeaponCombat); "charged" is the basic attack fully charged (held), as the
                    // client's charged cast ends; "special" is an E cast (the kit's Special, else its Power attack).
                    foreach (Player session in targets)
                    {
                        string[] w = parts[1].Split(' ');
                        int times = w.Length > 1 ? int.Parse(w[1]) : 1;
                        for (int i = 0; i < times; i++)
                            Combat.WeaponCombat.DevAttack(session, w[0] == "power", w[0] == "charged", w[0] == "special");
                    }
                    break;
                case "status":
                    // status <name> [seconds]: puts a combat status on the player (Combat.Status, e.g. Eruption so
                    // the next fire hits erupt, which is otherwise a 15 % roll).
                    foreach (Player session in targets)
                    {
                        string[] a = parts.Length > 1 ? parts[1].Split(' ') : Array.Empty<string>();
                        if (a.Length > 0 && Enum.TryParse(a[0], true, out Combat.Status status))
                        {
                            bool on = Combat.Statuses.Apply(session.PlayerGuid, status, session, seconds: a.Length > 1 ? float.Parse(a[1]) : 0f);
                            log.Info($"{session.CharacterName} status {status}: {(on ? "applied" : "not applied")}.");
                        }
                        else
                            log.Info($"status: unknown status '{(a.Length > 0 ? a[0] : "")}'.");
                    }
                    break;
                case "states":
                    // states: combat states on the player and the creatures within 25 m.
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName} states: {Combat.WeaponCombat.DevStates(session)}");
                    break;
                case "pathquery":
                {
                    // pathquery dx dy dz: the PathFindVisualize tool's DebugPathQueryRequest (0x1E / 0x4A7) from the player
                    // to that offset, answered in chat (AdminCommands.DebugPathQuery; admins only, as from the client).
                    string[] a = parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    foreach (Player session in targets)
                    {
                        var to = session.Position + new System.Numerics.Vector3(float.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture),
                            float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture));
                        var request = new CommandDebugPathQueryRequest
                        {
                            StartX = session.Position.X, StartY = session.Position.Y, StartZ = session.Position.Z, StartW = 1f,
                            EndX = to.X, EndY = to.Y, EndZ = to.Z, EndW = 1f, Flag = 0
                        };
                        // Source as the client's request carries it: the admin gate logs it when it refuses a non-admin.
                        request.Source = ZonePacket.Of(request).Data;
                        AdminCommands.PathQuery(session, request);
                    }
                    break;
                }
                default:
                    return Outcome.NotMine;
            }
            return Outcome.Ran;
        }
    }
}
