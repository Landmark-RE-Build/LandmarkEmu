// DevCommands.Building.cs: part of the partial class DevCommands (main file: DevCommands.cs).
//
// The dev commands of the Building group (the wiki's Building commands page, tools/wiki_reference.py). Build sites,
// props and designs: claiming, site names, music, permissions and expiry, the Pioneer start and slab, prop placement,
// editing, text, settings, costs and removal, the prop stream range, copy / paste, undo / redo, design placement,
// export and offers, fireworks.

namespace LandmarkEmulator.WorldServer.Game.Operations
{
    public static partial class DevCommands
    {
        /// <summary>
        /// Runs the line's command if it is one of the Building group (<see cref="RunGroups"/>): each case runs it for
        /// <paramref name="targets"/>. <see cref="Outcome.NotMine"/> when the command is not one of this group's.
        /// </summary>
        private static Outcome RunBuilding(string raw, string line, string[] parts, List<Player> everyone,
            List<Player> targets, Source commandSource, List<string> replies)
        {
            switch (parts[0])
            {
                case "pioneerslab":
                {
                    // pioneerslab [again] [force]: stamps the slate slab under each target's own site on the Pioneer land
                    // they stand on, as a new Pioneer site gets it, in the current PioneerSlab shape (default "site": the
                    // full 210 m square, 2 m proud, the ground cut or filled to it; the Starting Location goes onto it).
                    // Name the owner (@Name): without it every online player's site there is stamped. Only a surface
                    // site with nothing built on it: a cavern site never gets a slab, and a site with any building in
                    // its box is skipped, because the slab shows wherever the build has no voxel of its own (its
                    // ground-floor rooms and doorways fill with up to 2 m of slate, ground higher than the slab is cut
                    // away from under it); "force" stamps such a site anyway. Once per site: a site that has a slab is
                    // left alone, unless "again" stamps it once more (how an owner gives an old, unbuilt Pioneer site the
                    // full slab; props on its old ground stay where they are). L180 / L260.
                    bool again = parts.Skip(1).Any(p => p.Trim().Equals("again", StringComparison.OrdinalIgnoreCase));
                    bool force = parts.Skip(1).Any(p => p.Trim().Equals("force", StringComparison.OrdinalIgnoreCase));
                    foreach (Player session in targets)
                    {
                        ClaimModel site = Claims.All().FirstOrDefault(c => c.OwnerGuid == session.PlayerGuid && c.ZoneId == session.ZoneId);
                        if (site == null || Landscapes.Get(site.ZoneId) is not { Pioneer: true })
                            log.Info($"pioneerslab {session.CharacterName}: no site of theirs on this landscape, or not a Pioneer land.");
                        else if (!Pioneer.IsSurfaceSite(site))
                            log.Info($"pioneerslab {session.CharacterName}: site {site.Id} is not a surface site (a cavern site: its "
                                + "middle lies under the ground); cavern sites get no slab.");
                        else
                            log.Info($"pioneerslab {session.CharacterName}: site {site.Id} "
                                + (Pioneer.QueueSlab(site, again, force)
                                    ? (force ? "queued (forced: stamped over any building)" : "queued (skipped when the stamp runs if anything is built in it)")
                                    : $"not queued (slab {Pioneer.SlabState(site.Id)}"
                                    + $"{(again ? "" : "; \"pioneerslab again\" stamps it once more")}; PioneerSlab "
                                    + $"{WorldConfig.Current.PioneerSlab})") + ".");
                    }
                    break;
                }
                case "propstream":
                {
                    // propstream [<metres>|off]: with a value, the placed-prop stream range (setting PropStreamRange;
                    // off / 0 = the whole landscape) until the restart, applied on each player's next stream tick;
                    // then (or alone) each targeted player's stream in the log (Props.Stream.cs).
                    string arg = parts.Length > 1 ? parts[1].Trim() : "";
                    if (arg == "off")
                        Props.StreamRange = 0f;
                    else if (arg.Length > 0)
                        Props.StreamRange = float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture);
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName} prop stream: {Props.StreamState(session)}");
                    break;
                }
                case "ensureclaim":
                    // ensureclaim: claimhere only for players without a build site (tests that need one).
                    foreach (Player session in targets)
                        if (!Claims.Owns(session.PlayerGuid))
                            Claims.DevPlaceHere(session);
                        else
                            log.Info($"{session.CharacterName} already has a build site.");
                    break;
                case "claimhere":
                    // claimhere: claims a build site at the player (gives the flag, then request + confirm).
                    foreach (Player session in targets)
                        Claims.DevPlaceHere(session);
                    break;
                case "sitename":
                    // sitename <name>: renames the player's site (same checks as Build Site Management).
                    foreach (Player session in targets)
                        Claims.DevRename(session, parts[1]);
                    break;
                case "expiresites":
                {
                    // expiresites all | <site id> …: expires those build sites as upkeep expiry does (Claims.Expire:
                    // removed for everyone, design saved, terrain reverted, props and resources mailed to the owner).
                    // Test clean-up on the one server (data loss is fine there, user 2026-10-18).
                    string[] a = parts.Length > 1 ? parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
                    var ids = a.Where(x => x != "all").Select(ulong.Parse).ToHashSet();
                    var sites = Claims.All().Where(c => a.Contains("all") || ids.Contains(c.Id)).ToList();
                    Claims.Expire(sites, "dev clean-up");
                    log.Info($"expiresites: {sites.Count} site(s) expired: {string.Join(", ", sites.Select(c => c.Id))}.");
                    break;
                }
                case "unclaim":
                    foreach (Player session in targets)
                        Claims.Abandon(session);
                    break;
                case "pioneer":
                    // pioneer: the new-player start for an existing character without a site.
                    foreach (Player session in targets)
                        if (Claims.Owns(session.PlayerGuid))
                            log.Info($"{session.CharacterName} already has a build site.");
                        else if (Pioneer.Place(session.PlayerGuid, session.CharacterName) is (uint zone, System.Numerics.Vector3 at))
                            Teleport.ToZone(session, at, zone);
                    break;
                case "claims":
                    foreach (Player session in targets)
                        Claims.SendAll(session);
                    break;
                case "claimbasic":
                    // claimbasic: re-sends the landscape's SendAllClaimBasicInfo (as answering 0x19 does).
                    foreach (Player session in targets)
                        Claims.DevSendBasicInfo(session);
                    break;
                case "beginclaim":
                    // beginclaim: puts the client into build-site placement, as using a Build Site Flag does.
                    foreach (Player session in targets)
                        Claims.BeginPlacement(session);
                    break;
                case "sitemusic":
                    // sitemusic <ClaimMusic id>: as Build Site Management's music list for the player's own site.
                    foreach (Player session in targets)
                        Claims.SetMusic(session, 0, uint.Parse(parts[1]));
                    break;
                case "paletteslot":
                    // paletteslot <slot> <type> <value>: as the radial menu's AddEntry.
                    foreach (Player session in targets)
                    {
                        string[] a = parts[1].Split(' ');
                        Palettes.SetSlot(session, uint.Parse(a[0]), uint.Parse(a[1]), ulong.Parse(a[2]));
                    }
                    break;
                case "proptext":
                {
                    // proptext <prop hex> <text>: as the sign / Story Node text editor.
                    string[] a = parts[1].Split(' ', 2);
                    foreach (Player session in targets)
                        Props.SetText(session, Convert.ToUInt64(a[0], 16), a.Length > 1 ? a[1] : "");
                    break;
                }
                case "propname":
                {
                    // propname <prop hex> <name>: as the prop menu's rename (PropBase 0x19).
                    string[] a = parts[1].Split(' ', 2);
                    foreach (Player session in targets)
                        Props.SetName(session, Convert.ToUInt64(a[0], 16), a.Length > 1 ? a[1] : "");
                    break;
                }
                case "propread":
                    // propread <prop hex>: as using a sign / book / scroll with text (Props.Read).
                    foreach (Player session in targets)
                        Props.Read(session, Convert.ToUInt64(parts[1], 16));
                    break;
                case "propshowtext":
                {
                    // propshowtext <prop hex> <mode> [seconds]: shows a prop's text as Links would (Props.DisplayText).
                    string[] a = parts[1].Split(' ');
                    Props.DisplayText(Convert.ToUInt64(a[0], 16), uint.Parse(a[1]), a.Length > 2 ? uint.Parse(a[2]) : 5);
                    break;
                }
                case "propset":
                {
                    // propset <prop hex> <setting key> <value>: as the prop's settings window.
                    string[] a = parts[1].Split(' ');
                    PropSettings.Set(Convert.ToUInt64(a[0], 16), a[1], float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture));
                    StoryTools.SettingChanged(Convert.ToUInt64(a[0], 16), a[1]);   // counter disc in Edit Mode (2.19)
                    break;
                }
                case "clearprops":
                    // clearprops: removes all of the player's props, no refund (test clean-up).
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName}: {Props.DevClear(session)} prop(s) cleared.");
                    break;
                case "beginprop":
                    // beginprop <prop id>: starts a placement as if picked from the props palette;
                    // beginprop #<item id>: as if placing that prop item from the bag (the player needs one; opens
                    // build mode as the bag does, BuildModeHolster.OpenForPlacement).
                    foreach (Player session in targets)
                        if (parts[1].StartsWith('#'))
                        {
                            var item = session.Inventory.Items.FirstOrDefault(i => i.ItemDefinitionId == uint.Parse(parts[1][1..]));
                            uint prop = Inventory.ItemDefinitionManager.Get(uint.Parse(parts[1][1..]))?.PropId ?? 0;
                            if (item != null && prop != 0)
                                BuildModeHolster.OpenForPlacement(session, Props.BeginPlacement(session, prop, item.ItemDefinitionId, item.Id));
                        }
                        else
                            Props.BeginPlacement(session, uint.Parse(parts[1]));
                    break;
                case "placeat":
                {
                    // placeat x y z [yaw]: finishes the pending placement there through the normal Save (harness
                    // placements; Props.DevSavePending). "placeat here [yaw]": at the player's feet.
                    string[] a = parts[1].Split(' ');
                    foreach (Player session in targets)
                    {
                        bool here = a[0] == "here";
                        var at = here ? session.Position : new System.Numerics.Vector3(float.Parse(a[0]), float.Parse(a[1]), float.Parse(a[2]));
                        float yaw = a.Length > (here ? 1 : 3) ? float.Parse(a[here ? 1 : 3]) : 0f;
                        if (!Props.DevSavePending(session, at, yaw))
                            log.Info($"placeat: {session.CharacterName} has no pending placement.");
                    }
                    break;
                }
                case "grantaccess":
                {
                    // grantaccess <player> <hex mask>: Special Access for a player on this player's own site
                    // (0 = No Touching, 80000000 removes it as Site Management's delete does; 11F = Ultimate).
                    string[] a = parts[1].Split(' ');
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName}: grantaccess {a[0]} " +
                            (Claims.DevGrant(session, a[0], Convert.ToUInt32(a[1], 16)) ? "done" : "no site"));
                    break;
                }
                case "propremove":
                    // propremove <guid>: delete a placed prop (no player needed, no refund).
                    Props.DevRemove(ulong.Parse(parts[1]));
                    break;
                case "proptint":
                {
                    // proptint <guid> [alias]: set or clear a placed prop's tint (no player needed).
                    string[] a = parts[1].Split(' ');
                    Props.DevSetTint(ulong.Parse(a[0]), a.Length > 1 ? a[1] : "");
                    break;
                }
                case "propdelete":
                    // propdelete <guid>: delete one of the player's placed props (cleans up after tests).
                    foreach (Player session in targets)
                        Props.PickUp(session, ulong.Parse(parts[1]), true);
                    break;
                case "propmenu":
                {
                    // propmenu <guid hex|near>: runs the server side of a right-click on a prop (RadialMenuRequest
                    // {guid, 1}) — the prop menu answer and, in build mode, the prop's name over it
                    // (Props.MenuName.cs). The client shows no menu (its pending right-click target doesn't match,
                    // FUN_14372e1c0), but the label shows and goes after 10 s or the next prop request. "near" =
                    // the nearest placed prop within 20 m.
                    string arg = parts.Length > 1 ? parts[1].Trim() : "near";
                    foreach (Player session in targets)
                    {
                        ulong guid = arg == "near" ? Props.NearestPlaced(session) : Convert.ToUInt64(arg, 16);
                        RightClickMenus.Handle(session, guid, 1u);
                        log.Info($"{session.CharacterName}: propmenu 0x{guid:X} (build mode {BuildModeHolster.InBuildMode(session)}).");
                    }
                    break;
                }
                case "propenable":
                {
                    // propenable <guid hex> <0|1>: switch a placed prop's light/effect as if from the prop menu.
                    string[] a = parts[1].Split(' ');
                    foreach (Player session in targets)
                        Props.SetEnabled(session, Convert.ToUInt64(a[0], 16), a.Length < 2 || a[1] != "0");
                    break;
                }
                case "psinstances":
                    // psinstances [clear]: the placed Player Studio designs recorded on the player's current site
                    // (visitors can't copy over them, TemplateInstances); clear drops those records.
                    foreach (Player session in targets)
                    {
                        if (Claims.ClaimAt(session.ZoneId, session.Position) is not ulong here)
                        {
                            log.Info($"{session.CharacterName}: not on a build site.");
                            continue;
                        }
                        var rows = TemplateInstances.OnSite(here);
                        foreach (var r in rows)
                            log.Info($"Site {here}: design {r.TemplateGuid} by 0x{r.PlacedBy:X} at ({r.MinX:0},{r.MinY:0},{r.MinZ:0})-({r.MaxX:0},{r.MaxY:0},{r.MaxZ:0}) {r.PlacedAt:u}");
                        if (parts.Length > 1 && parts[1].Trim() == "clear")
                            TemplateInstances.Forget(rows);
                        log.Info($"Site {here}: {rows.Count} placed Player Studio design(s){(parts.Length > 1 && parts[1].Trim() == "clear" ? " cleared" : "")}.");
                    }
                    break;
                case "exportdesign":
                    // exportdesign <design guid>: as the Designs window's export to item (TemplateBase 0x1B).
                    foreach (Player session in targets)
                        DesignItems.Export(session, ulong.Parse(parts[1]));
                    break;
                case "lapsesite":
                    // lapsesite: the player's build site lapses now (upkeep run out): reverted, props packed.
                    foreach (Player session in targets)
                        Claims.DevLapse(session);
                    break;
                case "placedesign":
                    // placedesign <design guid>: places the design 2 m in front of the player (test of design paste).
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName} placedesign {parts[1]}: " +
                            (Building.PlaceDesign(session, ulong.Parse(parts[1]), session.Position + new System.Numerics.Vector3(0, 0, 2)) ? "placed" : "refused"));
                    break;
                case "propcost":
                    // propcost <prop id>: what placing the prop costs this player.
                    foreach (Player session in targets)
                        log.Info(Props.DescribeCost(session, uint.Parse(parts[1])));
                    break;
                case "propmove":
                {
                    // propmove <guid hex> dx dy dz: opens an edit session on a placed prop (PropAccess) and saves
                    // it moved by the offset, as the placement gizmo does (tests prop-move undo).
                    string[] a = parts[1].Split(' ');
                    ulong guid = Convert.ToUInt64(a[0], 16);
                    foreach (Player session in targets)
                    {
                        Props.PlacedProp prop = Props.Find(guid);
                        if (prop == null)
                            break;
                        Props.Access(session, guid);
                        var to = prop.Spawn.Position + new System.Numerics.Vector4(float.Parse(a[1]), float.Parse(a[2]), float.Parse(a[3]), 0f);
                        // The client's Save with the moved transform first and the one before the move after it (every
                        // unknown field 0).
                        var save = new PropSave
                        {
                            Prop = guid,
                            Position = to, Rotation = prop.Spawn.Rotation, Scale = prop.Spawn.Scale,
                            PreviousPosition = prop.Spawn.Position, PreviousRotation = prop.Spawn.Rotation, PreviousScale = prop.Spawn.Scale
                        };
                        Props.Save(session, save);
                    }
                    break;
                }
                case "giveprop":
                    // giveprop <prop id>: one item that places that prop.
                    foreach (Player session in targets)
                        if (Inventory.ItemDefinitionManager.ItemsForProp(uint.Parse(parts[1])).FirstOrDefault() is { } item)
                        {
                            session.GiveItem(item.Id, 1);
                            log.Info($"Gave {session.CharacterName} item {item.Id} for prop {parts[1]}.");
                        }
                    break;
                case "copyhere":
                    // copyhere <voxels>: copies the props in a box of that many voxels around the player (Building.DevCopy).
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName}'s clipboard holds {Building.DevCopy(session, uint.Parse(parts[1]))} prop(s).");
                    break;
                case "pasteat":
                {
                    // pasteat dx dy dz: pastes the clipboard with its corner at that offset from the player.
                    string[] a = parts[1].Split(' ');
                    foreach (Player session in targets)
                        Building.DevPaste(session, session.Position + new System.Numerics.Vector3(float.Parse(a[0]), float.Parse(a[1]), float.Parse(a[2])));
                    break;
                }
                case "offgridpaste":
                {
                    // offgridpaste <yaw degrees> [design guid]: the off-grid paste (VoxelConstruction 0xF4 sub 5) of the
                    // clipboard (or a design) with its corner 2 m in front of the player, turned by that yaw (Building.DevOffGridPaste).
                    string[] a = parts.Length > 1 ? parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
                    float yaw = a.Length > 0 && float.TryParse(a[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y) ? y : 0f;
                    ulong design = a.Length > 1 && ulong.TryParse(a[1], out ulong d) ? d : 0;
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName} offgridpaste yaw {yaw} design {design}: " +
                            (Building.DevOffGridPaste(session, design, session.Position + new System.Numerics.Vector3(0, 0, 2), yaw) ? "placed" : "refused"));
                    break;
                }
                case "undo":
                case "redo":
                    // undo / redo: as Ctrl+Z / Ctrl+Y (VoxelConstruction sub 3).
                    foreach (Player session in targets)
                        Building.UndoRedo(session, parts[0] == "redo");
                    break;
                case "designoffer":
                    // designoffer <design guid hex>: as "Get Resources Now" (TemplateBase 0x1D): the missing materials offer.
                    foreach (Player session in targets)
                        DesignMaterials.SendOffer(session, Convert.ToUInt64(parts[1], 16));
                    break;
                case "launch":
                    // launch <prop hex>: launches a Fireworks Emitter for the players in its zone (as its Link action).
                    if (Props.Find(Convert.ToUInt64(parts[1], 16)) is Props.PlacedProp emitter)
                        PropEffects.Launch(targets, emitter.PropId, Convert.ToUInt64(parts[1], 16));
                    break;
                case "prop":
                    string[] p = parts[1].Split(' ');
                    var offset = p.Length >= 4
                        ? new System.Numerics.Vector3(float.Parse(p[1]), float.Parse(p[2]), float.Parse(p[3]))
                        : new System.Numerics.Vector3(2f, 0f, 0f);
                    foreach (Player session in targets)
                        log.Info($"dev prop {p[0]} placed as 0x{Props.PlaceNear(session, uint.Parse(p[0]), offset):X}.");
                    break;
                default:
                    return Outcome.NotMine;
            }
            return Outcome.Ran;
        }
    }
}
