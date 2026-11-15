// Outposts.Garrisons.cs: part of the partial class Outposts (main file: Outposts.cs).
//
// The outpost's garrison from its spawner props (Creatures puts it into the cavern's group) and the Elite's death and
// return, which wake the Lost Crystal and put it to sleep again. The crystal's awake time AwakeFor (initialised) stays
// in the main file.

namespace LandmarkEmulator.WorldServer.Game.World
{
    public static partial class Outposts
    {
        // ---- Garrisons (Creatures puts them into the cavern's group) --------------------------------------------------

        /// <summary>
        /// The outpost's garrison from its spawner props: one creature per "(100 Limit)" spawner at its spot; one Elite per
        /// BOSS kind ("(1 Limit)": one alive at a time) at a random one of that kind's spots. Capped at
        /// <see cref="MaxGarrison"/>.
        /// </summary>
        public static IEnumerable<(uint Spawner, string Name, bool Boss, Vector3 At)> GarrisonFor(int cavern)
        {
            if (!byCavern.TryGetValue(cavern, out Outpost o))
                yield break;
            var rng = new Random(cavern * 7919 + 101);
            int n = 0;
            foreach (var kind in o.Spawners.Where(s => s.Name.Contains("BOSS", StringComparison.Ordinal)).GroupBy(s => s.PropId))
            {
                var spots = kind.ToList();
                var pick = spots[rng.Next(spots.Count)];
                if (n++ < MaxGarrison)
                    yield return (pick.PropId, pick.Name, true, pick.At);
            }
            foreach (var s in o.Spawners.Where(s => !s.Name.Contains("BOSS", StringComparison.Ordinal)))
                if (n++ < MaxGarrison)
                    yield return (s.PropId, s.Name, false, s.At);
        }

        /// <summary>The Elite fell: the crystal wakes (its light), for everyone who has the outpost on screen.</summary>
        public static void EliteDied(int cavern, Player killer)
        {
            if (!byCavern.TryGetValue(cavern, out Outpost o))
                return;
            o.EliteDead = true;
            o.AwakeUntil = GameClock.UtcNow + AwakeFor;
            HitEffects.PlayOn(o.Crystal.Guid, CrystalLight, Viewers(o));
            if (killer != null)
                Chat.System(killer, "The Lost Crystal stirs: a spire of light shoots from it.");
        }

        /// <summary>The Elite is back: the crystal sleeps again.</summary>
        public static void EliteBack(int cavern)
        {
            if (byCavern.TryGetValue(cavern, out Outpost o))
                o.EliteDead = false;
        }
    }
}
