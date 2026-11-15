// Creatures.Factions.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// Factions, creatures against creatures: who may fight whom, hostility between creatures, and the nearest valid foe.

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        // ---- Factions: creatures against creatures (TASKS 6.20) --------------------------------------------------------
        // 21 Mar 2016 (P4223): allies help players against enemies, neutrals just watch; wiki "Creature Prop"
        // (Reaction): an enemy attacks anyone who comes near, a neutral fights only when provoked, an ally helps
        // visitors fight the site's other creatures; dev, 4 May 2016 (P5225): combat AI outranks everything else on
        // every creature. So, among story creatures (sites in
        // Play Mode): an ally takes on enemy creatures near it, an enemy takes on allies as well as players (the nearest
        // first), a neutral fights only whoever hit it, and none of it waits for a scripted walk. Kills by a creature drop
        // nothing and give the spawner's "dies" event no killer (P4719, 26 Apr 2016: no loot when an ally or neutral makes
        // the kill). The checks run at the AI tick, only for story creatures, within AggroRange, at most once a second
        // per idle creature (FoeScanInterval).

        /// <summary>Story factions (spawner Reaction row 17 / the faction Links): 0 enemy, 1 neutral, 2 ally.</summary>
        private const int FactionEnemy = 0, FactionNeutral = 1, FactionAlly = 2;

        /// <summary>
        /// May this creature fight this player? Enemies anyone; a neutral only someone who hurt it (its threat list);
        /// allies never.
        /// </summary>
        private static bool MayFight(Creature c, Player p)
        {
            if (c.Faction == FactionEnemy)
                return true;
            if (c.Faction != FactionNeutral)
                return false;
            lock (sync)
                return c.Threat.ContainsKey(p);
        }

        /// <summary>
        /// Would <paramref name="a"/> fight creature <paramref name="b"/>? Both story creatures on one landscape, one an enemy
        /// and the other an ally. Target Dummies take no part (enemy NPCs ignore them, P5275) and
        /// hazards (fungi, mines) are never picked as targets (they go off by themselves, <see cref="ThinkFungus"/>).
        /// </summary>
        private static bool Hostile(Creature a, Creature b)
            => a != b && a.Story && b.Story && b.State != State.Dead && a.Zone == b.Zone
                && a.Kind.Style != Behaviour.Dummy && b.Kind.Style is not (Behaviour.Dummy or Behaviour.Exploder)
                && ((a.Faction == FactionEnemy && b.Faction == FactionAlly) || (a.Faction == FactionAlly && b.Faction == FactionEnemy));

        /// <summary>A foe it may go on fighting: still hostile and within <see cref="LeashRange"/>.</summary>
        private static bool FoeValid(Creature c, Creature f) => Hostile(c, f) && Dist(c, f.Position) <= LeashRange;

        /// <summary>The nearest creature <paramref name="c"/> would fight, within <paramref name="range"/> (null when none).</summary>
        private static Creature NearestFoe(Creature c, float range)
        {
            if (!c.Story || c.Faction == FactionNeutral)
                return null;
            lock (sync)
                return Nearby(c.Zone, c.Position, range)
                    .Where(x => Hostile(c, x) && MathF.Abs(x.Position.Y - c.Position.Y) <= Math.Max(range, MaxReachHeight * 2))
                    .OrderBy(x => Dist(c, x.Position)).FirstOrDefault();
        }
    }
}
