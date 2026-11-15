// Creatures.Dev.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// Dev-command helpers for creatures: describe, sight report, slay / text / struck-by / hit / kill the nearest, weapon
// override, and the nearest creature lookups they use.

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        /// <summary>
        /// Dev "creatureweapon": puts <paramref name="model"/> (a Wield_*.adr; null / "" = none) in the creature's main hand,
        /// in place of its kind's weapon, and sends it to the players that have it as a full entity. Returns a line for the
        /// log, or null when there is no such creature.
        /// </summary>
        public static string DevWeapon(ulong guid, string model, string tint)
        {
            Creature c = Find(guid);
            if (c == null)
                return null;
            lock (sync)
            {
                c.WeaponOverridden = true;
                c.WeaponOverride = string.IsNullOrEmpty(model) ? null : new CreatureWeapons.Weapon(model, tint ?? "", "dev");
            }
            SendWeapon(c, always: true);
            int full = ViewersOf(c).Count(s => IsFullFor(s, c.Guid));
            return $"creature 0x{c.Guid:X} ({c.Kind.Name}, model {c.Kind.Model}): hand {(c.WeaponOverride?.Model ?? "empty")}"
                + $"{(WeaponShown(c) == null && c.WeaponOverride != null ? " (story creature Sheathed: shown when Equipped)" : "")}; sent to {full} full viewer(s)";
        }

        /// <summary>The nearest living creature to the player within <paramref name="radius"/> metres; 0 when none.</summary>
        public static ulong NearestGuid(Player session, float radius) => NearestLiving(session, radius)?.Guid ?? 0;

        /// <summary>Dev: describes creatures near a player.</summary>
        public static string Describe(Player session)
        {
            lock (sync)
                return string.Join("; ", Nearby(session.ZoneId, session.Position, 40f).Select(c =>
                    $"{c.Kind.Name} {c.Guid:X} {c.State} hp {c.Health} at {c.Position} d {Geometry.Flat(c.Position, session.Position):F1}"
                    + (c.Story ? $" faction {c.Faction} tactics {c.Tactics}{(c.Foe != null ? $" foe {c.Foe.Guid:X}" : "")}" : "")))
                    + $" | regions sent {(sent.TryGetValue(session, out var h) ? h.Count : 0)}"
                    + $" | caverns sent {(cavernsSent.TryGetValue(session, out var cs) ? cs.Count : 0)}, nearest cavern "
                    + $"{(!Caves.HasCaverns(session.ZoneId) ? -1 : Caves.In(session.ZoneId).Min(i => Vector3.Distance(CavernFloor(i), session.Position))):F0} m"
                    + $" | at {session.Position} arriving {session.IsArriving} home {session.OnHomeContinent}";
        }

        /// <summary>Dev/testing: kills every creature within a radius of a player (no loot). Returns how many.</summary>
        /// <summary>Dev/testing: the nearest living creature within a radius dies as if the player killed it (loot bag).</summary>
        /// <summary>Dev command "sight": each living creature within 40 m, and whether it would see the player (F4).</summary>
        public static List<string> DevSight(Player session)
        {
            uint zone = session.ZoneId;
            var lines = new List<string> { $"player spot solid: {Sight.SolidAt(session.Position + new Vector3(0f, 1.5f, 0f), zone)} at {session.Position}" };
            for (float dy = -2f; dy <= 4f; dy += 0.5f)
                lines.Add($"  column {dy:+0.0;-0.0} m: {Sight.Explain(session.Position + new Vector3(0f, dy, 0f), zone)}");
            foreach (ulong g in InRadius(session.ZoneId, session.Position, 40f))
                if (Find(g) is Creature c)
                    lines.Add($"{c.Kind.Name} cavern {c.Cavern} at {Vector3.Distance(c.Position, session.Position):0.0} m: "
                        + $"sees {Sees(c, session.Position)}, eye solid {Sight.SolidAt(Eye(c), c.Zone)}");
            return lines;
        }

        public static bool DevSlayNearest(Player session, float radius)
        {
            Creature c = NearestLiving(session, radius);
            if (c == null)
                return false;
            Kill(c, session);
            return true;
        }

        /// <summary>The living creature nearest the player within <paramref name="radius"/> on their landscape (or null).</summary>
        private static Creature NearestLiving(Player session, float radius)
        {
            lock (sync)
                return Nearby(session.ZoneId, session.Position, radius).Where(x => x.State != State.Dead)
                    .OrderBy(x => Vector3.Distance(x.Position, session.Position)).FirstOrDefault();
        }

        /// <summary>
        /// Dev "npctext": DisplayPropText from the nearest creature through the story route (OPEN-LEADS L96): over the
        /// creature when this client has it full, else over the player. Returns the creature's guid, 0 when none is near.
        /// </summary>
        public static ulong DevTextNearest(Player session, uint mode, string text, float radius)
        {
            Creature c = NearestLiving(session, radius);
            if (c == null)
                return 0;
            // The player is the fallback speaker: the bubble shows over the creature only when this client has it as a
            // full entity (IsFullFor, the story route), else over the player.
            Props.DisplayTextBy(session.PlayerGuid, c.Zone, c.Position, text, mode, 8, creature: c.Guid);
            return c.Guid;
        }

        /// <summary>Dev "hitnear": the nearest creature takes a hit from this player (aggro, hit reaction, health).</summary>
        /// <summary>
        /// Dev: the nearest living creature's attack lands on the player through the normal path (<see cref="HurtPlayer"/>:
        /// blocks, Harden, shields, the armour's defensive passives, then the damage). False when none is near.
        /// </summary>
        public static bool DevStruckByNearest(Player session, uint damage, float radius)
        {
            Creature c = NearestLiving(session, radius);
            if (c == null)
                return false;
            HurtPlayer(c, session, damage);
            return true;
        }

        public static bool DevHitNearest(Player session, uint damage, float radius)
        {
            Creature c = NearestLiving(session, radius);
            if (c == null)
                return false;
            Hit(session, c, damage);
            return true;
        }

        public static int DevKillNear(Player session, float radius)
        {
            List<Creature> near;
            lock (sync)
                near = Nearby(session.ZoneId, session.Position, radius).Where(c => c.State != State.Dead || (c.Guid & 0xFF) >= 200).ToList();
            foreach (Creature c in near)
            {
                lock (sync)
                {
                    c.State = State.Dead;
                    c.RespawnAt = GameClock.UtcNow + RespawnTime;
                    c.Target = null;
                    // Dev-spawned ones (camp index 200+, see SpawnNear) are removed for good, not respawned.
                    if ((c.Guid & 0xFF) >= 200)
                    {
                        if (regions.TryGetValue(c.RegionKey, out Creature[] members))
                            regions[c.RegionKey] = members.Where(m => m != c).ToArray();
                    }
                }
                foreach (Player s in ViewersOf(c))
                    RemoveFor(s, c.Guid);
            }
            return near.Count;
        }
    }
}
