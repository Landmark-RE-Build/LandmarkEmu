// Creatures.Navigation.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// Creature navigation: when to walk straight or along a path (Pathing), walking a step, the dev pathing report, facing
// a point, and the client height corrections.

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        /// <summary>
        /// Which navigation a creature walks with (<see cref="Pathing"/>), or null for the plain straight step: cavern and
        /// outpost creatures on the cave / ruin grid; surface creatures off build sites on the generated ground; story
        /// creatures on their build site's grid of player builds and props (OPEN-LEADS L133: live's creatures pathed around
        /// player walls and props, P5781 / forum 56713) — the surface one, or the cave one on a cave build site — once that
        /// grid is built (Pathing.SiteReady; until then, with setting SitePathing off, or a creature without a site, the
        /// straight step as before).
        /// </summary>
        private static Pathing.Mode? NavMode(Creature c)
        {
            if (!Pathing.Enabled)
                return null;
            if (c.Cavern >= 0)
                return Pathing.Mode.Cave;
            if (c.Story)
            {
                if (!Pathing.SiteReady(c.Zone, c.Site))
                    return null;
                if (c.Deep)
                    return CavePieces.HasData(c.Zone) ? Pathing.Mode.Cave : null;
                return TerrainHeights.Has(c.Zone) ? Pathing.Mode.Surface : null;
            }
            if (c.Deep || !TerrainHeights.Has(c.Zone))
                return null;
            return Pathing.Mode.Surface;
        }

        /// <summary>Can it walk straight to a point? (No navigation, or tiles still building: yes, as before.)</summary>
        private static bool DirectOk(Creature c, Vector3 to)
            => NavMode(c) is not Pathing.Mode mode
                || Pathing.Line(c.Zone, mode, c.Position, to) is Pathing.LineResult.Clear or Pathing.LineResult.Unknown;

        /// <summary>Forgets a creature's path and search.</summary>
        private static void DropPath(Creature c)
        {
            c.Path = null;
            c.PathQuery = null;
            c.PathPartial = false;
        }

        /// <summary>
        /// Moves toward a goal around obstacles (TASKS 6.61): straight when the line is clear — or when the navigation can't
        /// tell (tiles still being built, or the creature or its goal stands where the grid has rock: the data doesn't match
        /// the world there, so it fails open as Sight does) — else along a path from the background search (one search per
        /// creature at a time, again when the goal has moved). While the first search runs the creature waits, a chaser
        /// facing its target. A chase whose path ends short of the target (out of reach: a ledge, a gap) stands at the
        /// nearest point facing it, like a creature below a player it can't reach; walking home or to a Travel Point with no
        /// way found steps straight, as before, so nobody is stranded. True once within <paramref name="stopShort"/>.
        /// </summary>
        private static bool Walk(Creature c, Vector3 to, float distance, float stopShort = 0f, bool chase = false)
        {
            if (NavMode(c) is not Pathing.Mode mode)
                return Step(c, to, distance, stopShort);
            float remaining = Geometry.Flat(c.Position, to);
            if (remaining <= stopShort + 0.05f)
            {
                DropPath(c);
                return true;
            }
            if (Pathing.Line(c.Zone, mode, c.Position, to) != Pathing.LineResult.Blocked)
            {
                DropPath(c);
                return Step(c, to, distance, stopShort);
            }
            DateTime now = GameClock.UtcNow;
            if (c.PathQuery is Pathing.PathRequest query)
            {
                if (query.Done)
                {
                    c.PathQuery = null;
                    c.Path = query.Points ?? new List<Vector3>();
                    c.PathIndex = 0;
                    c.PathGoal = query.To;
                    c.PathPartial = !query.Reached;
                    if (c.Story && now >= c.NextPathLog)
                    {
                        c.NextPathLog = now + PathLogInterval;
                        log.Info($"Site pathing: story {c.Kind.Name} 0x{c.Guid:X} on site {c.Site}: straight line to {query.To} blocked, path of "
                            + $"{c.Path.Count} waypoint(s) {(query.Reached ? "reaching the goal" : "ending short (out of reach)")} ({query.Nodes} nodes): "
                            + string.Join(" → ", c.Path.Take(12).Select(p => $"({p.X:0.0}, {p.Y:0.0}, {p.Z:0.0})")));
                    }
                }
                else if (now - query.Created > PathQueryTimeout)
                    c.PathQuery = null;
            }
            float moved = c.Path == null ? float.MaxValue : Vector3.Distance(c.PathGoal, to);
            if (moved > Math.Max(RepathDistance, 0.25f * remaining) && c.PathQuery == null && now >= c.NextPathQuery)
            {
                c.PathQuery = Pathing.RequestPath(c.Zone, mode, c.Position, to);
                c.NextPathQuery = now + RepathInterval;
            }
            // A path towards a goal that has since moved far away is no use while the new one is searched.
            if (c.Path != null && moved > Math.Max(8f, 0.5f * remaining))
                c.Path = null;
            if (c.Path == null)
            {
                if (chase)
                    Face(c, to);
                return false;
            }
            if (c.PathIndex >= c.Path.Count)
            {
                // The end of the path: out of reach (or no way at all) — a chaser stands facing its target; anyone else, or
                // the last bit of a complete path, steps straight as before.
                if (chase && (c.PathPartial || c.Path.Count == 0))
                {
                    Face(c, to);
                    return false;
                }
                return Step(c, to, distance, stopShort);
            }
            if (!CanMove(c))
                return false;
            float budget = distance * MoveFactor(c);
            for (int guard = 0; guard < 4 && budget > 0.01f && c.PathIndex < c.Path.Count; guard++)
            {
                Vector3 w = c.Path[c.PathIndex];
                float d = Geometry.Flat(c.Position, w);
                if (!StepRaw(c, w, budget, 0f, w, out _))
                    break;
                budget -= d;
                c.PathIndex++;
            }
            return false;
        }

        /// <summary>Admin monitor (page 32 "Characters", ours): creatures with a path or a path search right now.</summary>
        public static int PathingCharacters()
        {
            lock (sync)
                return regions.Values.SelectMany(r => r).Concat(cavernGroups.Values.SelectMany(g => g))
                    .Count(c => c.State != State.Dead && (c.Path != null || c.PathQuery != null));
        }

        /// <summary>Dev command "pathing": the grid at the player's spot and each creature within 40 m with its walk state.</summary>
        public static List<string> DevPathing(Player session)
        {
            uint zone = session.ZoneId;
            Pathing.Mode here = Caves.HasCaverns(zone) && TerrainHeights.DepthBelowGround(session.Position, zone) > UndergroundShowDepth
                ? Pathing.Mode.Cave : Pathing.Mode.Surface;
            var lines = new List<string> { Pathing.Explain(zone, here, session.Position) };
            lines.AddRange(Pathing.ExplainSites());
            lock (sync)
                foreach (Creature c in Nearby(zone, session.Position, 40f).Where(Alive))
                {
                    Pathing.Mode? mode = NavMode(c);
                    string line = mode is Pathing.Mode m ? Pathing.Line(c.Zone, m, c.Position, session.Position).ToString() : "-";
                    lines.Add($"{c.Kind.Name} {c.Guid:X} {c.State} at {c.Position} ({Vector3.Distance(c.Position, session.Position):0.0} m): "
                        + $"nav {(mode?.ToString() ?? "off (straight steps)")}{(c.Story ? $" [{Pathing.SiteState(c.Zone, c.Site)}]" : "")}, line to you {line}, "
                        + (c.Path != null ? $"path {c.PathIndex}/{c.Path.Count}{(c.PathPartial ? " partial" : "")} to {c.PathGoal}" : "no path")
                        + (c.PathQuery != null ? ", searching" : ""));
                }
            return lines;
        }

        /// <summary>
        /// Turns a creature towards a point (only when the change is noticeable, to save movement packets).
        /// </summary>
        private static void Face(Creature c, Vector3 at)
        {
            float yaw = MathF.Atan2(at.X - c.Position.X, at.Z - c.Position.Z);
            if (MathF.Abs(yaw - c.Yaw) > 0.2f)
            {
                c.Yaw = yaw;
                c.Moved = true;
            }
        }

        /// <summary>Largest height change one client report may make (metres): a ground snap, not a teleport.</summary>
        private const float MaxHeightCorrection = 12f;

        /// <summary>A client's report counts only for creatures within this distance of the reporter (its query radius is smaller).</summary>
        private const float HeightReportRange = 120f;

        /// <summary>
        /// PacketCorrectNpcHeights from a client (0x114). The local player runs a proximity query for NPC actors (entity
        /// type 0x10) around itself (FUN_14332cf10: physics query, listener at player +0x4b50); for each NPC whose
        /// movement component flags a pending height correction (component +0x278, vtable +0x30) and that rides nothing,
        /// the result callback FUN_1433278c0 sends the NPC's current client-side height (its transform +0x34 = y), i.e.
        /// where the client's own ground snap put it. Live used it to learn heights the server didn't know (caves,
        /// edited terrain; P5669 fixed outpost NPCs spawning inside the terrain). We adopt the height for creatures the
        /// reporter can see, near it, and only within <see cref="MaxHeightCorrection"/>; nothing is sent back (the next
        /// movement update carries it, and other viewers' clients snap the same way). Ours: the limits.
        /// </summary>
        public static void CorrectHeights(Player player, List<ulong> guids, List<float> heights)
        {
            for (int i = 0; i < guids.Count && i < heights.Count; i++)
            {
                Creature c = Find(guids[i]);
                float y = heights[i];
                if (c == null || c.State == State.Dead || c.Zone != player.ZoneId || !float.IsFinite(y))
                    continue;
                float dy = y - c.Position.Y;
                bool take = Math.Abs(dy) <= MaxHeightCorrection && Math.Abs(dy) > 0.05f
                    && Vector3.Distance(c.Position, player.Position) <= HeightReportRange && ViewersOf(c).Contains(player);
                log.Debug($"NPC height from {player.CharacterName}: 0x{c.Guid:X} {c.Kind.Name} ours {c.Position.Y:F2}, client {y:F2}"
                    + (take ? " (taken)" : ""));
                if (!take)
                    continue;
                lock (sync)
                    c.Position = c.Position with { Y = y };
            }
        }

        /// <summary>
        /// Elites (bosses) and very large creatures (Giants / Ogres) shrug off crowd control: hotfix 11 May 2016,
        /// P5266: elites and very large creatures are immune to stun, root, freeze, snare and silence (burn), while the
        /// attacks' effects still play. The statuses still land (their visuals and damage over time run);
        /// only their hold on the creature is ignored. "Very large" = the Ogre kind (ours: the only giant body here).
        /// </summary>
        /// The Highfall Catapult is an Elite (wiki "Highfall Catapult": "Elite: Yes") and a war machine, so it shrugs them
        /// off too.
        private static bool IgnoresControl(Creature c) => c.Boss || c.Kind == Ogre || c.Kind.Style == Behaviour.Siege;
    }
}
