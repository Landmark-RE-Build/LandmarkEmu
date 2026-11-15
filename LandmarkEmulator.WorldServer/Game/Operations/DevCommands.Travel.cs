// DevCommands.Travel.cs: part of the partial class DevCommands (main file: DevCommands.cs).
//
// The dev commands of the Travel group (the wiki's Travel commands page, tools/wiki_reference.py). Moving players:
// teleports, to another player or the own build site, falls, the Spire, caves and cavern trips, outposts, landscapes,
// portal crystals, graveyards and the nearest tree or treasure chest.

namespace LandmarkEmulator.WorldServer.Game.Operations
{
    public static partial class DevCommands
    {
        /// <summary>
        /// Runs the line's command if it is one of the Travel group (<see cref="RunGroups"/>): each case runs it for
        /// <paramref name="targets"/>. <see cref="Outcome.NotMine"/> when the command is not one of this group's.
        /// </summary>
        private static Outcome RunTravel(string raw, string line, string[] parts, List<Player> everyone,
            List<Player> targets, Source commandSource, List<string> replies)
        {
            switch (parts[0])
            {
                case "tpto":
                {
                    // tpto <character>: to another player's landscape and position (two-player tests).
                    Player other = PlayerManager.Snapshot().FirstOrDefault(p => string.Equals(p.CharacterName, parts[1].Trim(), StringComparison.OrdinalIgnoreCase));
                    if (other != null)
                        foreach (Player session in targets)
                            if (session != other)
                                Teleport.ToZone(session, other.Position + new System.Numerics.Vector3(1f, 0f, 0f), other.ZoneId);
                    break;
                }
                case "tpz":
                {
                    // tpz x y z: teleport through a re-zone (loading screen), like long jumps.
                    string[] a = parts[1].Split(' ');
                    var v = new System.Numerics.Vector3(float.Parse(a[0]), float.Parse(a[1]), float.Parse(a[2]));
                    foreach (Player session in targets)
                        Teleport.To(session, v, true, loadingScreen: true);
                    break;
                }
                case "tp":
                case "tpo":
                {
                    // tp x y z [nosnap] (local metres) / tpo dx dy dz (relative): ClientUpdate 0xC
                    // TeleportToLocation. "nosnap" keeps the exact height (e.g. inside a cave) instead of
                    // dropping onto the surface.
                    string[] a = parts[1].Split(' ');
                    var v = new System.Numerics.Vector3(float.Parse(a[0]), float.Parse(a[1]), float.Parse(a[2]));
                    bool snap = !(a.Length > 3 && a[3] == "nosnap");
                    foreach (Player session in targets)
                        Teleport.To(session, parts[0] == "tpo" ? session.Position + v : v, snap);
                    break;
                }
                case "cave":
                    // cave [zone]: the same as Travel -> An Underground Adventure (a random cavern graveyard; with a
                    // zone, one of that landscape's, outposts placed or not; a cavern while its graveyards aren't ready).
                    foreach (Player session in targets)
                        Caves.TravelRandom(session, parts.Length > 1 ? uint.Parse(parts[1].Trim()) : null);
                    break;
                case "cavetrip":
                    // cavetrip <crystal|adventure> [client world id] [zone]: a Lost Crystal / Underground Adventure
                    // trip to another world of the gateway now (L131), whatever the roll and CavernTripsOtherWorlds
                    // say (default: the first reachable world, a random Chaos Cavern landscape). That world picks the
                    // cavern as for a real trip.
                    {
                        string[] a = parts.Length > 1 ? parts[1].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
                        uint? world = a.Length > 1 ? uint.Parse(a[1]) : null;
                        uint? zone = a.Length > 2 ? uint.Parse(a[2]) : null;
                        foreach (Player session in targets)
                            log.Info($"cavetrip {session.CharacterName}: " + CrossWorld.DevCavernTrip(session, a.Length > 0 ? a[0] : "", world, zone));
                    }
                    break;
                case "spire":
                    // spire: the same as casting the Spire travel ability.
                    foreach (Player session in targets)
                        Spire.TravelTo(session);
                    break;
                case "drop":
                {
                    // drop <metres>: teleport straight up without snapping to the ground (fall tests).
                    float h = parts.Length > 1 ? float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) : 20f;
                    foreach (Player session in targets)
                        Teleport.To(session, session.Position + new System.Numerics.Vector3(0f, h, 0f), snapToGround: false);
                    break;
                }
                case "tree":
                {
                    // tree [dx dz [plant]]: stand next to the nearest standing tree or plant (default 2.5 m on its -x side).
                    string[] a = parts.Length > 1 ? parts[1].Split(' ') : new[] { "-2.5", "0" };
                    foreach (Player session in targets)
                        if (Gathering.NearestStanding(session.Position, a.Length > 2 && a[2] == "plant", 64f, session.ZoneId) is System.Numerics.Vector3 t)
                            Teleport.To(session, t + new System.Numerics.Vector3(float.Parse(a[0]), 1f, float.Parse(a[1])));
                    break;
                }
                case "landscape":
                    // landscape <zone id>: travel there (same as choosing it in the Landscapes window; also a
                    // closed event island 460-462, e.g. to bake its heights).
                    foreach (Player session in targets)
                        Landscapes.TravelTo(session, uint.Parse(parts[1]), anyEventIsland: true);
                    break;
                case "landscapes":
                    // landscapes: sends the Other Worlds list (the client opens the Travel window on it).
                    foreach (Player session in targets)
                        Landscapes.SendLocations(session);
                    break;
                case "tpclaim":
                    // tpclaim: to the middle of the player's own build site.
                    foreach (Player session in targets)
                        if (Claims.ArrivalOf(session.PlayerGuid) is (System.Numerics.Vector3 centre, uint siteZone, ulong siteId))
                        {
                            StoryTools.ExpectArrival(session, siteId, respawn: false);
                            var ground = TerrainHeights.OnGround(centre.X, centre.Z, siteZone) ?? centre;
                            Teleport.ToZone(session, ground + new System.Numerics.Vector3(0, 1, 0), siteZone);
                            log.Info($"{session.CharacterName} to build site {siteId} at {ground}.");
                        }
                        else
                            log.Info($"{session.CharacterName} has no build site.");
                    break;
                case "outpost":
                {
                    // outpost <n>: go to outpost n (Chaos Caverns), next to its middle. Home continent 0-80; another
                    // landscape 128 × (zone - 390) + k (cavelands lists them), re-zoning there.
                    int n = int.Parse(parts[1]);
                    if (Outposts.ByIndex(n) is Outposts.Outpost o)
                        foreach (Player session in targets)
                        {
                            var at = o.Floor + new System.Numerics.Vector3(0f, 1f, 0f);
                            if (o.Zone == session.ZoneId)
                                Teleport.To(session, at, snapToGround: false, loadingScreen: true);
                            else
                                Teleport.ToZone(session, at, o.Zone);
                            log.Info($"outpost {n}: {o.Name} (landscape {o.Zone}, cavern {o.Cavern}, {o.Spawners.Count} spawners, {o.ChestSpots.Count} chest spots) at {o.Floor}");
                        }
                    else
                        log.Info($"outpost {n}: no such outpost (yet).");
                    break;
                }
                case "chest":
                    // chest [go|open]: the nearest treasure chest; "go" walks there, "open" opens it.
                    foreach (Player session in targets)
                        if (LootChests.Nearest(session.Position) is (int i, float d, ulong g))
                        {
                            log.Info($"chest {i} at {LootChests.PositionOf(i)}, {d:F0} m");
                            if (parts.Length > 1 && parts[1] == "go")
                                Teleport.To(session, LootChests.PositionOf(i) + new System.Numerics.Vector3(2f, 1f, 0f), snapToGround: false, loadingScreen: true);
                            else if (parts.Length > 1 && parts[1] == "open")
                                LootChests.OpenChest(session, g);
                        }
                    break;
                case "graveyard":
                {
                    // graveyard [go] [cavern|surface]: the landscape's graveyards (counts, the player's layer, whether
                    // they stand in a buffer zone) and the nearest one of their layer (or the named one); "go" moves
                    // the player to its arrival point (Graveyards.Landscape.cs, FEATURES #47).
                    string[] a = parts.Length > 1 ? parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
                    bool? cavern = a.Contains("cavern") ? true : a.Contains("surface") ? false : null;
                    foreach (Player session in targets)
                    {
                        (string report, System.Numerics.Vector3? arrival, bool underground) = Graveyards.Describe(session, cavern);
                        log.Info($"graveyard ({session.CharacterName}): {report}");
                        Chat.System(session, report);
                        if (a.Contains("go") && arrival is System.Numerics.Vector3 to)
                            Teleport.To(session, to, snapToGround: !underground, loadingScreen: true);
                    }
                    break;
                }
                case "terminal":
                {
                    // terminal <hub | c<index> | hex node> [open 0/1]: TeleportBase ActivateTerminal, as if
                    // the player used that portal crystal (hub and c<index>: of the player's own landscape).
                    string[] a = parts[1].Split(' ');
                    foreach (Player session in targets)
                    {
                        ulong node = a[0] == "hub" ? WarpNetwork.HubNodeOn(session.ZoneId)
                            : a[0].StartsWith('c') ? WarpNetwork.CrystalNodeOn(session.ZoneId, int.Parse(a[0][1..]))
                            : Convert.ToUInt64(a[0], 16);
                        WarpNetwork.ActivateTerminal(session, node, a.Length > 1 && a[1] == "1");
                        log.Info($"terminal {a[0]} = node {node:X} (landscape {session.ZoneId})");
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
