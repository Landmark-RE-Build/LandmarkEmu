// DevCommands.World.cs: part of the partial class DevCommands (main file: DevCommands.cs).
//
// The dev commands of the World group (the wiki's World commands page, tools/wiki_reference.py). The world itself: the
// world clock, tree pools, felling and streaming, outpost crystals and chests, the event island expiry, Barren recipes,
// loot pinatas and effects on the ground.

namespace LandmarkEmulator.WorldServer.Game.Operations
{
    public static partial class DevCommands
    {
        /// <summary>
        /// Runs the line's command if it is one of the World group (<see cref="RunGroups"/>): each case runs it for
        /// <paramref name="targets"/>. <see cref="Outcome.NotMine"/> when the command is not one of this group's.
        /// </summary>
        private static Outcome RunWorld(string raw, string line, string[] parts, List<Player> everyone,
            List<Player> targets, Source commandSource, List<string> replies)
        {
            switch (parts[0])
            {
                case "timeofday":
                {
                    // timeofday <hour 0-24>: moves the world clock; everyone online is synced at once.
                    WorldClock.SetHour(double.Parse(parts[1], CultureInfo.InvariantCulture));
                    foreach (Player session in targets)
                        session.Send(new GameTimeSync
                        {
                            Time = WorldClock.SyncTime(Sessions.ClientClock.LastClientTime),
                            CycleSpeed = WorldClock.CycleSpeed,
                        });
                    log.Info($"World clock now {WorldClock.SecondsOfDay / 3600:F2} h.");
                    break;
                }
                case "clock":
                {
                    // clock: logs the world clock and tells the targets in chat, to compare with the client's
                    // GameData.Time data source (SceneTime / IslandTime; harness HXT.dd("GameData.Time")).
                    string text = $"World clock {WorldClock.Describe()}.";
                    foreach (Player session in targets)
                        Chat.System(session, text);
                    log.Info(text);
                    break;
                }
                case "pinata":
                {
                    // pinata <definition> [kind] [a b c]: a loot pinata 2 m ahead of the player.
                    string[] a = parts[1].Split(' ');
                    uint P(int i, uint d) => a.Length > i ? uint.Parse(a[i]) : d;
                    foreach (Player session in targets)
                        LootPinatas.Spawn(session, session.Position + new System.Numerics.Vector3(0, 1.5f, a.Length > 5 ? float.Parse(a[5]) : -4f), P(0, 21), P(1, 3), P(2, 0), P(3, 0), P(4, 0));
                    break;
                }
                case "treepools":
                {
                    // treepools: the min / max pools of the player's landscape (most short of their minimum first).
                    // treepools fell <n>: fell n standing trees of the nearest tree's pool (no drops) to push it below
                    // its minimum; treepools now: make the landscape's queued respawns due (Gathering.Respawn.cs).
                    string[] a = parts.Length > 1 ? parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
                    foreach (Player session in targets)
                        log.Info(a.Length > 0 && a[0] == "fell"
                            ? Gathering.DevFell(session, a.Length > 1 && int.TryParse(a[1], out int n) ? n : 1)
                            : a.Length > 0 && a[0] == "now" ? Gathering.DevRespawnNow(session.ZoneId)
                            : Gathering.RespawnReport(session.ZoneId));
                    break;
                }
                case "treestream":
                {
                    // treestream [<metres>]: with a value, the tree / plant stream range (setting TreeStreamRange,
                    // 64-1000) until the restart, applied on each player's next stream tick; then (or alone) each
                    // targeted player's tree stream in the log (Gathering.Stream.cs).
                    string arg = parts.Length > 1 ? parts[1].Trim() : "";
                    if (arg.Length > 0)
                        Gathering.StreamRange = float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture);
                    foreach (Player session in targets)
                        log.Info($"{session.CharacterName} tree stream: {Gathering.StreamState(session)}");
                    break;
                }
                case "treefall":
                {
                    // treefall [u64 u32 u32 u32 u32 u32 f f f f]: PlayerUpdate 0x2D Destroyed for the nearest tree.
                    string[] a = parts.Length > 1 ? parts[1].Split(' ') : Array.Empty<string>();
                    string Arg(int i, string d) => i < a.Length ? a[i] : d;
                    foreach (Player session in targets)
                    {
                        ulong guid = Gathering.NearestStandingGuid(session.Position, 64f, session.ZoneId);
                        // Raw packets go out as given: the 0.695 header, u16 0x26 + u32 sub (docs/protocol.md §1.6).
                        var body = new List<byte> { 0x26, 0x00, 0x2D, 0x00, 0x00, 0x00 };
                        body.AddRange(BitConverter.GetBytes(guid));
                        body.AddRange(BitConverter.GetBytes(ulong.Parse(Arg(0, "0"))));
                        for (int i = 1; i <= 5; i++)
                            body.AddRange(BitConverter.GetBytes(uint.Parse(Arg(i, "0"))));
                        for (int i = 6; i <= 9; i++)
                            body.AddRange(BitConverter.GetBytes(float.Parse(Arg(i, "0"), System.Globalization.CultureInfo.InvariantCulture)));
                        log.Info($"treefall {guid:X}: {BitConverter.ToString(body.ToArray())}");
                        session.SendRaw(body.ToArray());
                    }
                    break;
                }
                case "eventexpire":
                {
                    // eventexpire: dry run of the event island expiry (Landscapes.EventExpiry.cs): the setting, the
                    // island open now and at the last run, and every site on 460-462 with what happens to it (log;
                    // a summary in chat). eventexpire confirm <zone>: expires a closed island's sites now (design
                    // saved, terrain reverted, contents mailed; refused for the open island).
                    string[] a = parts.Length > 1 ? parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>();
                    List<string> report;
                    if (a.Length == 2 && a[0] == "confirm" && uint.TryParse(a[1], out uint closedZone))
                        report = new List<string> { Landscapes.ExpireIslandByHand(closedZone) };
                    else
                        report = Landscapes.EventExpiryReport();
                    foreach (string l in report)
                        log.Info($"eventexpire: {l}");
                    foreach (Player session in targets)
                        foreach (string l in report.Where(l => !l.StartsWith("  ")))
                            Chat.System(session, l);
                    break;
                }
                case "composite":
                    // composite <effect id>: plays that composite effect on the player (as a hit impact does).
                    foreach (Player session in targets)
                        HitEffects.PlayOn(session.PlayerGuid, uint.Parse(parts[1]), new[] { session });
                    break;
                case "outpostwake":
                    // outpostwake <n>: outpost n's crystal wakes, as when its Elite dies.
                    Outposts.EliteDied(Outposts.ByIndex(int.Parse(parts[1])).Cavern, null);
                    break;
                case "outpostuse":
                {
                    // outpostuse <n> chest|crystal: as if the player clicked that outpost's Lost Chest / Lost Crystal.
                    string[] a = parts[1].Split(' ');
                    var o = Outposts.ByIndex(int.Parse(a[0]));
                    foreach (Player session in targets)
                        if (a[1] == "chest")
                            Outposts.OpenChest(session, o.Chest.Guid);
                        else
                            Outposts.UseCrystal(session, o.Crystal.Guid);
                    break;
                }
                case "barrenrecipes":
                {
                    // barrenrecipes [drop]: logs the twelve "Recipe: Barren …" items (L44) — built or not, prop, palette
                    // knowledge — for each player; "drop" leaves a loot bag at their feet with one they don't know,
                    // picked as a Barren kill picks it (BarrenRecipes.RandomUnknown, the chance roll skipped).
                    bool drop = parts.Length > 1 && parts[1].Trim() == "drop";
                    foreach (Player session in targets)
                    {
                        foreach (BarrenRecipes.Recipe r in BarrenRecipes.All)
                            log.Info($"barrenrecipes {session.CharacterName}: {r.ItemId} {r.Name} → prop {r.PropId}: "
                                + $"built {Inventory.ItemDefinitionManager.Get(r.ItemId) != null}, taught {RecipeBook.Teaches(r.ItemId)}, "
                                + $"known {RecipeBook.KnowsProp(session, r.PropId)}, in bag {session.Inventory.CountOf(r.ItemId)}");
                        if (drop)
                        {
                            uint item = BarrenRecipes.RandomUnknown(session, GameRandom.Shared);
                            if (item != 0)
                                LootPinatas.SpawnBag(session, session.Position, new[] { (item, 1u) });
                            log.Info($"barrenrecipes {session.CharacterName}: drop {(item != 0 ? item.ToString() : "none (all known)")}.");
                        }
                    }
                    break;
                }
                case "fxat":
                    // fxat <effect> [metres] [ms]: plays a composite effect on the ground in front of the player (TargetLocation).
                    foreach (Player session in targets)
                    {
                        string[] f = parts[1].Split(' ');
                        float dist = f.Length > 1 ? float.Parse(f[1]) : 6f;
                        var fwd = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitZ, session.Facing);
                        fwd.Y = 0;
                        fwd = fwd.LengthSquared() > 0.01f ? System.Numerics.Vector3.Normalize(fwd) : System.Numerics.Vector3.UnitZ;
                        var at = session.Position + fwd * dist;
                        HitEffects.PlayAt(at, uint.Parse(f[0]), new[] { session }, f.Length > 2 ? uint.Parse(f[2]) : 0);
                        log.Info($"{session.CharacterName} fxat {f[0]} at {at}.");
                    }
                    break;
                default:
                    return Outcome.NotMine;
            }
            return Outcome.Ran;
        }
    }
}
