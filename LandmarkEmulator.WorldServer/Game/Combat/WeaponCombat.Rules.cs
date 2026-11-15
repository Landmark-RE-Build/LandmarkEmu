// WeaponCombat.Rules.cs: part of the partial class WeaponCombat (main file: WeaponCombat.cs).
//
// Rule helpers the attacks use: opponent states and states on the attacker (scaled by strength), Surge, chain damage,
// streak and mark checks, Exalt and Consecrate for allies, and lingering areas (Blizzard, molten field, cyclone, ice
// storm).

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class WeaponCombat
    {
        // ---- Rule helpers --------------------------------------------------------------------------------------------

        private static float Defs(Status s) => Statuses.Defs[s].Seconds;

        /// <summary>Puts an opponent state on the hit target (durations scaled by the swing's strength).</summary>
        public static void Apply(Hit h, Status st)
        {
            float power = st switch
            {
                Status.Burn => h.Swing.Damage * BurnPerSecond,
                Status.Rot => h.Swing.Damage * RotPerSecond,
                _ => 0f
            };
            if (st == Status.Condemn && Gear.Wields(h.Swing.Player, Gear.HauberkOfPiercingJudgment, Affinity.Shadow))
            {
                power = h.Swing.Damage * CondemnPerSecond;
                Gear.Fired(h.Swing.Player, Gear.HauberkOfPiercingJudgment, $"Condemn deals {power:0} damage a second");
            }
            Statuses.Apply(h.Target, st, h.Swing.Player, power: power, seconds: Defs(st) * h.Swing.Strength);
            Gear.OnApplied(h, st);
        }

        private static void Burn(Hit h) => Apply(h, Status.Burn);
        private static void Rot(Hit h) => Apply(h, Status.Rot);
        private static void Condemn(Hit h) => Apply(h, Status.Condemn);

        /// <summary>A state on the attacker (scaled by strength).</summary>
        public static void Grant(Swing s, Status st)
        {
            float power = st == Status.Illuminate ? Health.Max(s.Player) * IlluminateShare * s.Strength : 0f;
            Statuses.Apply(s.Player.PlayerGuid, st, s.Player, power: power, seconds: Defs(st) * s.Strength);
        }

        /// <summary>
        /// Surge: half of the player's stored energy is spent as bonus damage on the target — a base amount whatever
        /// was spent, plus more per Energy than before but less in all at high reserves (26 Apr 2016 notes, see
        /// <see cref="SurgeBaseShare"/>). Raiment of Frozen Sorrow: double against the Frozen, and a small ice storm
        /// stays behind.
        /// </summary>
        public static void Surge(Hit h)
        {
            Player p = h.Swing.Player;
            double spent = WeaponAttacks.SpendHalfEnergy(p);
            bool frozen = Statuses.Has(h.Target, Status.Freeze);
            bool raiment = frozen && Gear.Wields(p, Gear.RaimentOfFrozenSorrow, Affinity.Water);
            double surge = h.Swing.Damage * SurgeBaseShare + spent * SurgePerEnergy;
            uint bonus = (uint)(surge * (raiment ? 2.0 : 1.0));
            if (bonus == 0)
                return;
            HitEffects.PlayOn(h.Target, 11533, Statuses.Viewers(h.Target, p));   // PFX_Combat_Ice_Staff_SpecialAttack_Explosion
            Creatures.Damage(p, h.Target, bonus, true, impact: false);
            if (raiment && Creatures.PositionOfGuid(h.Target) is Vector3 at)
            {
                Field(h.Swing, at, 4f, 4, null, 0.1f, effect: 11528);
                Gear.Fired(p, Gear.RaimentOfFrozenSorrow, $"Surge on a Frozen target doubled to {bonus}, ice storm 4 m / 4 s");
            }
        }

        /// <summary>Bonus damage (share of the swing) to everyone within <paramref name="radius"/> of each target hit; returns who was hit.</summary>
        private static List<ulong> Chain(Swing s, float radius, float share)
        {
            var near = new HashSet<ulong>();
            foreach (ulong t in s.Hits.ToList())
                if (Creatures.PositionOfGuid(t) is Vector3 at)
                    foreach (ulong n in Creatures.InSight(s.Player.ZoneId, at, radius))
                        near.Add(n);
            foreach (ulong n in near)
                Creatures.Damage(s.Player, n, (uint)(s.Damage * share), s.Ranged);
            return near.ToList();
        }

        /// <summary>Was this the player's second (or later) hit of the same kind in a row on someone?</summary>
        private static bool SecondInARow(Swing s)
        {
            Pace pace = PaceOf(s.Player);
            lock (sync)
                return s.Hits.Any(t => pace.Streak.TryGetValue(t, out var st) && st.Count >= 2);
        }

        private static void Mark(Player p, string what)
        {
            Pace pace = PaceOf(p);
            lock (sync)
                pace.Marks[what] = GameClock.UtcNow;
        }

        private static bool Recently(Player p, string what, TimeSpan within)
        {
            Pace pace = PaceOf(p);
            lock (sync)
                return pace.Marks.TryGetValue(what, out DateTime at) && GameClock.UtcNow - at <= within;
        }

        /// <summary>Exalt for the player and every other player within <paramref name="radius"/> of a point.</summary>
        private static void ExaltAllies(Swing s, Vector3 at, float radius)
        {
            foreach (Player ally in PlayerManager.InZone(s.Player.ZoneId).Where(a => Vector3.Distance(a.Position, at) <= radius && !Health.IsDead(a)).Append(s.Player).Distinct())
                Statuses.Apply(ally.PlayerGuid, Status.Exalt, s.Player, seconds: Defs(Status.Exalt) * s.Strength);
        }

        /// <summary>Consecrate's channel: the caster and allies within 8 m take less damage while it lasts.</summary>
        private static void Consecrate(Swing s)
        {
            foreach (Player ally in PlayerManager.InZone(s.Player.ZoneId).Where(a => Vector3.Distance(a.Position, s.Player.Position) <= 8f).Append(s.Player).Distinct())
                Statuses.Apply(ally.PlayerGuid, Status.Consecrated, s.Player, seconds: 0.6f);
            Mark(s.Player, "consecrating");
        }

        // ---- Lingering areas (Blizzard, molten field, cyclone, ice storm) -------------------------------------------

        private sealed class Area
        {
            public Player Source;
            public uint Zone;
            public Vector3 At;
            public float Radius;
            public int TicksLeft;
            public Status? Applies;
            public uint PerTick;
            public bool EndFreeze;
            public DateTime Next;
            public float Strength;
            public uint Damage;
        }

        /// <summary>A lingering area: every second for <paramref name="seconds"/> it damages (share of the swing) and/or applies a state to everyone inside.</summary>
        private static void Field(Swing s, Vector3 at, float radius, int seconds, Status? applies, float share, bool endFreeze = false,
            uint effect = 0)
        {
            if (effect != 0)
                HitEffects.PlayAt(at, effect, AreaViewers(s.Player, at), (uint)(seconds * 1000));
            lock (sync)
                areas.Add(new Area
                {
                    Source = s.Player, Zone = s.Player.ZoneId, At = at, Radius = radius, TicksLeft = seconds, Applies = applies,
                    PerTick = (uint)(s.Damage * share), EndFreeze = endFreeze, Next = GameClock.UtcNow, Strength = s.Strength,
                    Damage = s.Damage
                });
        }
    }
}
