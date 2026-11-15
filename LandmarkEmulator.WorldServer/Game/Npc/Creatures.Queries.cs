// Creatures.Queries.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// Read-only creature lookups: by guid, alive, per zone, in radius or sight, eye height, disposition, position, health
// fraction, whether a client has the full entity, and the reaction distance.

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        /// <summary>Distance a creature reacts over: 3D in the caverns (players above must not wake them), else flat.</summary>
        private static float Dist(Creature c, Vector3 p) => c.Cavern >= 0 ? Vector3.Distance(c.Position, p) : Geometry.Flat(c.Position, p);

        /// <summary>Any creature by guid (regions, caverns, story creatures); the index is rebuilt on a miss.</summary>
        private static Creature Find(ulong guid)
        {
            lock (sync)
            {
                if (byGuid.TryGetValue(guid, out Creature c) && Alive(c))
                    return c;
                // A miss or a dead entry: dev / story spawns can reuse a guid, so the living creature wins.
                byGuid = regions.Values.SelectMany(r => r).Concat(cavernGroups.Values.SelectMany(g => g))
                    .GroupBy(x => x.Guid).ToDictionary(g => g.Key, g => g.OrderByDescending(Alive).First());
                return byGuid.GetValueOrDefault(guid);
            }
        }

        private static bool Alive(Creature c) => c.State != State.Dead;

        /// <summary>Admin monitor (/admin/monitor): creatures alive per landscape, in generated regions and caverns.</summary>
        public static Dictionary<uint, int> AliveByZone()
        {
            var result = new Dictionary<uint, int>();
            lock (sync)
                foreach (Creature c in regions.Values.Concat(cavernGroups.Values).SelectMany(g => g))
                    if (c != null && Alive(c))
                        result[c.Zone] = result.GetValueOrDefault(c.Zone) + 1;
            return result;
        }

        /// <summary>Living creatures within <paramref name="radius"/> m of a point (height allowance radius + 3 m).</summary>
        public static List<ulong> InRadius(uint zone, Vector3 at, float radius)
        {
            lock (sync)
                return Nearby(zone, at, radius).Where(c => Alive(c) && MathF.Abs(c.Position.Y - at.Y) <= radius + 3f)
                    .OrderBy(c => Vector3.Distance(c.Position, at)).Select(c => c.Guid).Distinct().ToList();
        }

        /// <summary>
        /// <see cref="InRadius"/> for an area attack: a cavern creature behind rock or an outpost wall from the blast's
        /// centre is not hit (P5726, 7 Jun 2016: "Area of effect abilities on weapons should no longer pass through blocks
        /// and attract the attention of creatures on the other side of walls"; <see cref="Sight"/>).
        /// </summary>
        public static List<ulong> InSight(uint zone, Vector3 at, float radius)
        {
            List<ulong> all = InRadius(zone, at, radius);
            Vector3 from = at + new Vector3(0f, 1f, 0f);
            return all.Where(g => Find(g) is not Creature c || c.Cavern < 0 || Sight.Clear(zone, from, Eye(c))).ToList();
        }

        /// <summary>Where a creature sees from (and is seen at): 1.2 m above its feet.</summary>
        private static Vector3 Eye(Creature c) => c.Position + new Vector3(0f, 1.2f, 0f);

        /// <summary>
        /// A creature's disposition for the client (<see cref="NpcDisposition"/>): the story faction maps one to one (Enemy 0 →
        /// Hostile, Neutral 1 → Neutral, Ally 2 → Friendly); creatures that aren't story creatures (camps, caverns, the
        /// open world) are always hostile.
        /// </summary>
        private static NpcDisposition DispositionOf(Creature c) => !c.Story ? NpcDisposition.Hostile : c.Faction switch
        {
            FactionNeutral => NpcDisposition.Neutral,
            FactionAlly => NpcDisposition.Friendly,
            _ => NpcDisposition.Hostile
        };

        public static Vector3? PositionOfGuid(ulong guid) => Find(guid) is Creature c && Alive(c) ? c.Position : null;

        /// <summary>A creature's health as a fraction of its maximum (1 when unknown).</summary>
        public static float HealthFraction(ulong guid) => Find(guid) is Creature c && c.Kind.MaxHealth > 0 ? (float)c.Health / c.Kind.MaxHealth : 1f;

        /// <summary>
        /// Is the creature a full entity on this client (it asked for and got LightweightToFullNpc for the creature's
        /// current spawn)? Then the client finds it in its entity table and it can speak bubbles itself (L96).
        /// </summary>
        public static bool IsFullFor(Player session, ulong guid)
            => guid != 0 && Find(guid) is Creature c && session.FullNpcs.TryGetValue(guid, out uint transient) && transient == c.TransientId;
    }
}
