// DevCommands.Character.cs: part of the partial class DevCommands (main file: DevCommands.cs).
//
// The dev commands of the Character group (the wiki's Character commands page, tools/wiki_reference.py). The player's
// own state: health, death and revival, resource pools and stats, goals, titles and unlocks, first-time events,
// animations and emote timing, movement and safe-eject switches, worn tints, grief, buffs, the position.

namespace LandmarkEmulator.WorldServer.Game.Operations
{
    public static partial class DevCommands
    {
        /// <summary>
        /// Runs the line's command if it is one of the Character group (<see cref="RunGroups"/>): each case runs it for
        /// <paramref name="targets"/>. <see cref="Outcome.NotMine"/> when the command is not one of this group's.
        /// </summary>
        private static Outcome RunCharacter(string raw, string line, string[] parts, List<Player> everyone,
            List<Player> targets, Source commandSource, List<string> replies)
        {
            switch (parts[0])
            {
                case "objective":
                    // objective <id> [amount]: counts towards an achievement objective (goals testing).
                    {
                        string[] o = parts[1].Split(' ');
                        uint amount = o.Length > 1 ? uint.Parse(o[1]) : 1;
                        foreach (Player session in targets)
                            Achievements.Progress(session, uint.Parse(o[0]), amount);
                    }
                    break;
                case "achreset":
                    // achreset <achievement id>: back to not started (tests that complete an achievement).
                    foreach (Player session in targets)
                        Achievements.ResetObjectives(session.PlayerGuid, uint.Parse(parts[1]), 0);
                    break;
                case "movementeffects":
                    // movementeffects on|off: sprint / boot caster-info replies with or without their client-run
                    // movement effects (MovementEffects, L160). The client keeps replies it has until relog.
                    MovementEffects.Enabled = parts.Length < 2 || parts[1].Trim() != "off";
                    log.Info($"movement effects {(MovementEffects.Enabled ? "on" : "off")}");
                    break;
                case "safeeject":
                {
                    // safeeject [clear|on|off]: the launches reported (SafeEject 0x26/0x4C) and not ended yet, in the
                    // log; clear = end the targeted players' launches now (bit 26 cleared); on / off = the setting
                    // SafeEjectReset until the restart (Game/World/SafeEject).
                    string arg = parts.Length > 1 ? parts[1].Trim() : "";
                    if (arg == "on" || arg == "off")
                        SafeEject.Reset = arg == "on";
                    if (arg == "clear")
                        foreach (Player session in targets)
                            if (!SafeEject.End(session, "dev command"))
                                session.Send(SafeEject.ClearMessage(session.PlayerGuid));
                    log.Info($"safe-eject launches (reset {(SafeEject.Reset ? "on" : "off")}): {SafeEject.DevState()}");
                    break;
                }
                case "movement":
                    // movement: the player's open channel (sprint, Immediate Delivery, Endless Breeze), charging leap
                    // and movement-ability cooldowns (MovementEffects, L168); Energy is in "states".
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName} movement: {MovementEffects.DevState(session)}; "
                            + $"Energy {WeaponAttacks.EnergyOf(session)}");
                    break;
                case "charstats":
                    // charstats [on|off]: the live character stats (CharacterStats, L162); "on" also sends them to
                    // the targeted players now.
                    CharacterStats.Enabled = parts.Length < 2 || parts[1].Trim() != "off";
                    foreach (Player session in targets)
                        CharacterStats.SendOwn(session);
                    log.Info($"character stats {(CharacterStats.Enabled ? "on" : "off")}");
                    break;
                case "respawn":
                    // respawn [type]: answers the death window for the player (10 here, 11 safe point).
                    foreach (Player session in targets)
                        Health.HandleRespawn(session, parts.Length > 1 ? uint.Parse(parts[1]) : 11u);
                    break;
                case "pos":
                    // pos: the player's position (local metres), landscape and the surface height there (harness checks).
                    foreach (Player session in targets)
                    {
                        var here = session.Position;
                        float? ground = TerrainHeights.HeightAt(here.X, here.Z, session.ZoneId);
                        log.Info($"pos {session.CharacterName}: {here.X:F1} {here.Y:F1} {here.Z:F1} landscape {session.ZoneId}, surface {(ground is float g ? g.ToString("F1") : "?")}");
                    }
                    break;
                case "hurt":
                    // hurt <hp>: damage the player (death at 0).
                    foreach (Player session in targets)
                        Health.Damage(session, parts.Length > 1 ? uint.Parse(parts[1]) : 500u);
                    break;
                case "portraittest":
                {
                    // portraittest <character> <Headshot|Portrait> <image set id>: store an exported icon as that
                    // character's image and send it to the player (tests the client's portrait display).
                    string[] a = parts[1].Split(' ');
                    byte[] png = File.ReadAllBytes(GameDataFiles.PathOf(Path.Combine("icons", a[2] + ".png")));
                    WorldChannelServices.Commerce.PortraitStore(ulong.Parse(a[0]), a[1], png);
                    foreach (Player session in targets)
                        log.Info($"portraittest {a[0]} {a[1]}: sent {WorldChannelServices.Commerce.PortraitSend(session, ulong.Parse(a[0]), a[1])}");
                    break;
                }
                case "fte":
                    // fte <id>: show a first-time event (if not seen yet); fte clear: forget every seen event.
                    foreach (Player session in targets)
                        if (parts.Length > 1 && parts[1] == "clear")
                            Unlocks.Clear(session, Unlocks.FirstTimeEventSeen);
                        else
                            FirstTimeEvents.Trigger(session, uint.Parse(parts[1]));
                    break;
                case "setres":
                    // setres <resource id> <type> <value>: sets one of the player's resource pools on their client
                    // (19 2 = Energy, 13 10 = Stamina, 4 1 = Life), as SetCharacterResource does.
                {
                    string[] a = parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    foreach (Player session in targets)
                        CharacterResources.Send(session, uint.Parse(a[0]), uint.Parse(a[1]), uint.Parse(a[2]));
                }
                    break;
                case "cancelbuff":
                    // cancelbuff <buff name>: as the buff bar's cancel button for that buff.
                    foreach (Player session in targets)
                        Buffs.Cancel(session, Buffs.EffectId(parts[1]));
                    break;
                case "anim":
                    // anim <AnimationSelection id> [dx dz]: play an animation on the player (emote testing),
                    // turning them towards their position + (dx, 0, dz).
                    {
                        string[] a = parts[1].Split(' ');
                        foreach (Player session in targets)
                            Emotes.PlayAnim(session, uint.Parse(a[0]), a.Length >= 3
                                ? session.Position + new System.Numerics.Vector3(float.Parse(a[1]), 0f, float.Parse(a[2]))
                                : null);
                    }
                    break;
                case "weartint":
                {
                    // weartint <alias>: re-send the player's own worn outfit / armour slots with another tint
                    // alias (this client only, nothing saved) — to see which ArtTints alias gives which colour
                    // (OPEN-LEADS L103). "weartint" alone re-sends the items' own tints.
                    string alias = parts.Length > 1 ? parts[1].Trim() : null;
                    foreach (Player session in targets)
                        foreach ((uint slot, var item) in session.VisibleEquipment())
                        {
                            var slotMessage = session.BuildEquipmentSlot(slot, item);
                            string own = slotMessage.TintAlias;
                            if (alias != null && !string.IsNullOrEmpty(own))
                                slotMessage.TintAlias = alias;
                            session.EnqueueMessage(slotMessage);
                            log.Info($"weartint: slot {slot} item {item.ItemDefinitionId} model '{slotMessage.ModelName}' tint '{own}' -> '{slotMessage.TintAlias}'");
                        }
                    break;
                }
                case "resettitles":
                    // resettitles: forget every title the player owns or shows (test).
                    foreach (Player session in targets)
                        Titles.DevReset(session);
                    break;
                case "calcstats":
                    // calcstats: logs the calculated stats the server sends the player (non-default ones).
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName} stats: " + string.Join(" ", Abilities.CalculatedStats(session)
                            .Where(s => s.Value != 0).Select(s => $"{s.StatId}={s.Value:0.###}")));
                    break;
                case "emotelead":
                    // emotelead <ms>: how long after putting a held tool away an emote is played (EmoteHolster.PutAwayLead).
                    EmoteHolster.PutAwayLead = TimeSpan.FromMilliseconds(double.Parse(parts[1]));
                    log.Info($"Emote lead after a put-away: {EmoteHolster.PutAwayLead.TotalMilliseconds} ms.");
                    break;
                case "revive":
                    // revive: a dead player is alive again with full health where they stand (tests).
                    foreach (Player session in targets)
                        Health.DevRevive(session);
                    break;
                case "reviveby":
                    // reviveby <dead player>: as if the player cast the revive (246) at them (the 0.589 UI
                    // can't reach that cast; see Health.ReviveBy).
                    if (parts.Length >= 2)
                        foreach (Player session in targets)
                            Health.ReviveBy(session, PlayerManager.Snapshot().FirstOrDefault(p =>
                                string.Equals(p.CharacterName, parts[1], StringComparison.OrdinalIgnoreCase)));
                    break;
                case "god":
                    // god on|off: the player takes no damage (tests with hostile creatures).
                    foreach (Player session in targets)
                        lock (Health.Invulnerable)
                            if (parts.Length > 1 && parts[1] == "off") Health.Invulnerable.Remove(session);
                            else Health.Invulnerable.Add(session);
                    break;
                case "grief":
                    // grief level <n> | points <n> | damage <n> | award <damage> | show | reset (Grief.cs, L144):
                    // level / points / damage set the state (GriefBase 2 / 1), award <damage> counts that much
                    // damage to an ally as a friendly-fire hit would (even with GRIEF_AWARDS off), show makes the
                    // client print the points it holds (GriefBase 1 with -1, -1), reset clears everything.
                    foreach (Player session in targets)
                    {
                        string[] g = parts.Length > 1 ? parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
                        int value = g.Length > 1 && int.TryParse(g[1], out int v) ? v : 0;
                        switch (g.Length > 0 ? g[0] : "reset")
                        {
                            case "level": Grief.SetLevel(session, value); break;
                            case "points": Grief.SetPoints(session, value, -1); break;
                            case "damage": Grief.SetPoints(session, -1, value); break;
                            case "award": Grief.AllyDamage(session, null, (uint)Math.Max(0, value), force: true); break;
                            case "show": Grief.Show(session); break;
                            default: Grief.Reset(session); break;
                        }
                    }
                    break;
                case "clearunlocks":
                    // clearunlocks <kind>…: forget the player's unlocks of those kinds (Unlocks.*; test).
                    foreach (Player session in targets)
                        Unlocks.Clear(session, parts[1].Split(' ').Select(uint.Parse).ToArray());
                    break;
                default:
                    return Outcome.NotMine;
            }
            return Outcome.Ran;
        }
    }
}
