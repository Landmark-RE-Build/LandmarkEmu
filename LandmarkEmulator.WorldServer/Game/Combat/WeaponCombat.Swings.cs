// WeaponCombat.Swings.cs: part of the partial class WeaponCombat (main file: WeaponCombat.cs).
//
// One use of an attack: the player's pace (combo runs, streaks, marks), the cast or dev entry, the aim, the attacker's
// damage boosts, finding and striking targets per shape, the shot drawn for a ranged swing, and the on-hit affinity
// properties (the weapon's and the accessories' weaker ones).

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class WeaponCombat
    {
        /// <summary>Draws a ranged swing's shot from the player to <paramref name="to"/>, ended when it gets there.</summary>
        private static void Fly(Swing s, Vector3 to)
        {
            if (s.Projectile == 0)
                return;
            Player p = s.Player;
            Vector3 from = p.Position + new Vector3(0f, 1.5f, 0f);
            if (Vector3.Distance(from, to) < 1f)
                return;
            var viewers = AreaViewers(p, to).ToList();
            uint row = s.Projectile;
            if (row == 117)
            {
                bool left = leftHandNext.TryGetValue(p, out bool l) && l;
                leftHandNext[p] = !left;
                if (left)
                    row = 118;
            }
            uint id = Projectiles.NewId();
            // The shooter guid lets the client start the shot at the weapon bone (R_Weapon) of the player's actor.
            Projectiles.Create(viewers, id, row, from, to - from, p.PlayerGuid, to, 0);
            Later((int)(Vector3.Distance(from, to) / ProjectileSpeed(row) * 1000f) + 50,
                () => Projectiles.Delete(viewers, id, to, false, 0));
        }

        // ---- Swinging ------------------------------------------------------------------------------------------------

        private sealed class Pace
        {
            public DateTime LastBasic;
            public int BasicRun;
            public readonly Dictionary<ulong, (int Count, DateTime At)> Streak = new();
            public readonly Dictionary<string, DateTime> Marks = new();
            public bool FirstPowerAfterFrenzy, FirstPowerWhileExalted;
            public ItemDefinitionManager.ItemDefinition InfoFor;
        }

        private static Pace PaceOf(Player s)
        {
            lock (sync)
            {
                if (!paces.TryGetValue(s, out Pace p))
                    paces[s] = p = new Pace();
                return p;
            }
        }

        /// <summary>
        /// A weapon cast: runs the held weapon's Basic or Power attack. <paramref name="damage"/> is the cast's damage
        /// before affinity bonuses. Returns true when something was hit.
        /// </summary>
        public static bool Use(Player player, AbilityCastAttempt attempt, ItemDefinitionManager.ItemDefinition weapon, uint ability, uint damage)
            => Use(player, attempt.AimRay(player.Position), new Vector3(attempt.TargetX, attempt.TargetY, attempt.TargetZ), weapon, ability, damage,
                cast: attempt);

        private static bool Use(Player player, (Vector3 Origin, Vector3 Direction)? ray, Vector3 fallbackAim,
            ItemDefinitionManager.ItemDefinition weapon, uint ability, uint damage, bool? fullyCharged = null, AbilityCastAttempt cast = null)
        {
            Kit kit = KitOf(weapon);
            if (kit == null || Health.IsDead(player))
                return false;
            WeaponAttacks.Kind kind = WeaponAttacks.KindOf(ability);
            bool power = kind is WeaponAttacks.Kind.Power or WeaponAttacks.Kind.PowerCombo or WeaponAttacks.Kind.Special;
            Attack attack = AttackFor(kit, kind);
            Pace pace = PaceOf(player);
            DateTime now = GameClock.UtcNow;
            bool charged;
            lock (sync)
            {
                if (!power)
                {
                    pace.BasicRun = now - pace.LastBasic <= ComboWindow ? pace.BasicRun + 1 : 0;
                    pace.LastBasic = now;
                }
                // Charged attacks come back through FinishCharge with how long they were held; a dev or
                // uncharged use counts as fully charged for a Power Attack, every third Basic in a row otherwise.
                charged = attack.Charged && (fullyCharged ?? (power || pace.BasicRun % 3 == 2));
            }
            Vector3 dir = ray?.Direction ?? Facing(player);
            Vector3 flat = new(dir.X, 0f, dir.Z);
            flat = flat.LengthSquared() > 0.0001f ? Vector3.Normalize(flat) : Vector3.UnitZ;
            Vector3 aim = ray is var (o, d) ? AimPoint(player, o, d, attack.Range) : fallbackAim;
            int run = power ? WeaponAttacks.PowerRunOf(player) : 0;
            // Rolling Thunder: "dealing greater damage … with each strike"; the third in a row is the finisher.
            if (attack.Series)
                damage = (uint)Math.Round(damage * (1f + SeriesStep * (run % 3)));
            // Dirty Fighting and the like: the player's primer state makes this use the attack's stronger form.
            // "with your next shot" / "your next swing" (573170 / 573171): the attack that uses it spends it, hit or miss
            // [I literal reading].
            bool primed = attack.Primer is Status primer && Statuses.Has(player.PlayerGuid, primer);
            if (primed)
                Statuses.Remove(player.PlayerGuid, attack.Primer.Value);
            // An attack with its own parameter row hits for that row's value (the number its description shows), not the
            // base weapon damage × the kind's multiplier. (No row attack is charged, so no charge share is lost here.)
            if (attack.DamageRow != 0)
                damage = RowDamage(player, primed && attack.PrimedRow != 0 ? attack.PrimedRow : attack.DamageRow);
            var swing = new Swing
            {
                Player = player, Kit = kit, Attack = attack, Power = power, Charged = charged,
                Origin = player.Position, Forward = flat, Aim = aim,
                Damage = Boosted(player, kit, power, damage),
                Strength = (Statuses.Has(player.PlayerGuid, Status.Exalt) ? 1.25f : 1f)
                    * (Statuses.Has(player.PlayerGuid, Status.Rejuvenate) && Gear.Has(player, Gear.HighHeraldsRing) ? 1.25f : 1f),
                Ranged = attack.Shape is Shape.FirstHit or Shape.Pierce or Shape.AreaAtAim || attack.Range > 10f,
                Projectile = attack.Shape is Shape.FirstHit or Shape.Pierce or Shape.AreaAtAim ? ProjectileRow(weapon, kit.Affinity, power) : 0,
                Run = run,
                Primed = primed
            };
            // A held channel (cast by the client with the channelled kind): open until the button is let go, the last hit,
            // the Energy running out or (a stance) the block being used up. Dev and test uses (no cast) run as before.
            bool channel = cast != null && attack.Channel;
            if (attack.Shape == Shape.Block)
            {
                Statuses.Apply(player.PlayerGuid, Status.Block, player);
                if (channel)
                    OpenChannel(player, cast, swing, block: true);
                return false;
            }
            // Nightfall, Terminal Voltage: immune during the leap; Rolling Thunder's third leap "briefly makes you immune".
            if (attack.Immune || (attack.Series && run % 3 == 2))
                Statuses.Apply(player.PlayerGuid, Status.Immune, player);
            // A melee swing whose caster info carried a Sweep targeter (OPEN-LEADS L170): the client's sweep reports the
            // opponents it hits (FindTarget) and the server strikes those after checking them against this cone; see
            // WeaponCombat.Targeters.cs. Dev swings and casts without a client targeter are resolved here, as before.
            if (cast != null && DeferToSweep(swing, ray, weapon, ability, cast))
                return false;
            if (channel)
                OpenChannel(player, cast, swing, block: false);
            Resolve(swing, ray);
            // Channels: every further hit costs the weapon's "energy cost over time" (WeaponAttacks.Balance, 26 Apr /
            // 25 May 2016 notes); the channel stops when the Energy runs out.
            uint tickEnergy = power ? WeaponAttacks.TickEnergy(weapon) : 0;
            for (int t = 1; t < attack.Ticks; t++)
            {
                int tick = t;
                Later(attack.TickMs * tick, () =>
                {
                    if (player.Disconnected || Health.IsDead(player) || swing.Stopped)
                    {
                        if (channel)
                            EndChannel(player, swing, swing.Stopped ? "stopped" : "died or left");
                        return;
                    }
                    if (!WeaponAttacks.TrySpendEnergy(player, tickEnergy))
                    {
                        swing.Stopped = true;
                        if (channel)
                            EndChannel(player, swing, "out of Energy");
                        return;
                    }
                    var again = new Swing
                    {
                        Player = player, Kit = kit, Attack = attack, Power = power, Charged = charged,
                        Origin = player.Position, Forward = flat, Aim = aim, Damage = swing.Damage, Strength = swing.Strength,
                        Ranged = swing.Ranged, Projectile = swing.Projectile, Run = run, Primed = swing.Primed
                    };
                    Resolve(again, ray);
                    // The channel's last hit: the server ends it even while the button is still held [I: Ticks is our cap].
                    if (channel && tick == attack.Ticks - 1)
                        EndChannel(player, swing, "last hit");
                });
            }
            if (channel && attack.Ticks <= 1)
                EndChannel(player, swing, "one hit");
            return swing.Hits.Count > 0;
        }

        /// <summary>
        /// Where the aim lands: the first creature on the ray, else Range along the camera ray (kept in 3D). Used to
        /// clamp Y to the player's feet + 2 m, which put AreaAtAim splashes (Raygun Ooze Bolt) on the ground under an
        /// elevated reticle and missed ledge giants.
        /// </summary>
        private static Vector3 AimPoint(Player player, Vector3 origin, Vector3 dir, float range)
        {
            ulong first = Creatures.AlongRay(player.ZoneId, origin, dir, range + 5f, 1.5f).FirstOrDefault();
            if (first != 0 && Creatures.PositionOfGuid(first) is Vector3 p)
                return p;
            return origin + dir * Math.Min(range, 30f);
        }

        /// <summary>Damage after the attacker's states and gear: Exalt +20 %, Infect +4 % a stack, Supercharge +30 % on Power, Flow at max +15 % (The Drowners Ring).</summary>
        private static uint Boosted(Player p, Kit kit, bool power, uint damage)
        {
            ulong g = p.PlayerGuid;
            float f = 1f;
            if (Statuses.Has(g, Status.Exalt)) f *= 1.2f;
            int infect = Statuses.Stacks(g, Status.Infect);
            if (infect > 0) f *= 1f + infect * (Gear.Has(p, Gear.PoisonEtchedAmulet) ? 0.06f : 0.04f);
            if (power && Statuses.Has(g, Status.Supercharge)) f *= 1.3f;
            if (Gear.Has(p, Gear.DrownersRing) && Statuses.AtMax(g, Status.Flow)) f *= 1.15f;
            return (uint)Math.Round(damage * f);
        }

        /// <summary>Players near a point (and the attacker) — who sees an area effect.</summary>
        private static IEnumerable<Player> AreaViewers(Player p, Vector3 at)
            => PlayerManager.InZone(p.ZoneId).Where(v => Vector3.Distance(v.Position, at) < 150f).Append(p).Distinct();

        /// <summary>Finds who the swing hits and strikes them.</summary>
        private static void Resolve(Swing s, (Vector3 Origin, Vector3 Direction)? ray)
        {
            Attack a = s.Attack;
            Player p = s.Player;
            List<ulong> targets = a.Shape switch
            {
                Shape.Cone => Creatures.InCone(p.ZoneId, p.Position, s.Forward, a.Range, a.Size),
                Shape.Around => Creatures.InSight(p.ZoneId, p.Position, a.Range),
                Shape.AreaAtAim => Creatures.InSight(p.ZoneId, s.Aim, a.Size),
                Shape.Pierce => Pierce(s, a.Range, a.Size),
                Shape.Path => Creatures.AlongRay(p.ZoneId, p.Position + new Vector3(0f, 1f, 0f), s.Forward, a.Range, a.Size),
                Shape.FirstHit => FirstHit(s, ray, a.Range, a.Size),
                _ => new List<ulong>()
            };
            if (a.MaxTargets > 0)
                targets = targets.Take(a.MaxTargets).ToList();
            // The visible shot: to the first target hit, else to the aimed point (Pierce: its full range).
            if (s.Projectile != 0)
            {
                Vector3 to = a.Shape == Shape.Pierce ? p.Position + new Vector3(0f, 1.2f, 0f) + s.Forward * a.Range
                    : targets.Count > 0 && Creatures.PositionOfGuid(targets[0]) is Vector3 hitAt ? hitAt + new Vector3(0f, 1f, 0f)
                    : s.Aim + new Vector3(0f, 1f, 0f);
                Fly(s, to);
            }
            if (a.Effect != 0)
            {
                // The attack's area effect where it lands: the aimed point, round the player, or along the path.
                Vector3 at = a.Shape switch
                {
                    Shape.AreaAtAim => s.Aim,
                    Shape.Around => p.Position,
                    Shape.Path => p.Position + s.Forward * (a.Range / 2f),
                    _ => p.Position + s.Forward * Math.Min(a.Range / 2f, 8f)
                };
                HitEffects.PlayAt(at, a.Effect, AreaViewers(p, at));
            }
            foreach (ulong t in targets)
                Strike(s, t, s.Damage, a.OnHit);
            Finish(s);
        }

        /// <summary>
        /// The end of a swing, once all its hits are in: the attack's rule for the whole swing (After), and a Power
        /// Attack spends the "first Power Attack after Frenzy / while Exalted" armour triggers.
        /// </summary>
        private static void Finish(Swing s)
        {
            Player p = s.Player;
            s.Attack.After?.Invoke(s);
            if (s.Power)
            {
                Pace pace = PaceOf(p);
                lock (sync)
                {
                    pace.FirstPowerAfterFrenzy = false;
                    pace.FirstPowerWhileExalted = false;
                }
            }
        }

        private static List<ulong> FirstHit(Swing s, (Vector3 Origin, Vector3 Direction)? ray, float range, float splash)
        {
            Vector3 origin = ray?.Origin ?? s.Origin + new Vector3(0f, 1.5f, 0f);
            Vector3 dir = ray?.Direction ?? s.Forward;
            ulong first = Creatures.AlongRay(s.Player.ZoneId, origin, dir, range, 1.5f).FirstOrDefault();
            if (first == 0)
                return new List<ulong>();
            var hits = new List<ulong> { first };
            if (splash > 0 && Creatures.PositionOfGuid(first) is Vector3 at)
                hits.AddRange(Creatures.InSight(s.Player.ZoneId, at, splash).Where(g => g != first));
            return hits;
        }

        private static List<ulong> Pierce(Swing s, float range, float width)
            => Creatures.AlongRay(s.Player.ZoneId, s.Origin + new Vector3(0f, 1f, 0f), s.Forward, range, width);

        /// <summary>
        /// One opponent hit: Erupt roll (Fire), the damage, then the attack's rule, the affinity's on-hit property and
        /// the armour's Maximum Affinity Effect.
        /// </summary>
        private static void Strike(Swing s, ulong target, uint damage, Action<Hit> then = null)
        {
            Player p = s.Player;
            Affinity aff = s.Kit.Affinity;
            bool erupted = false;
            // Erupt: a Fire weapon's property, or the weaker one a Fire accessory gives with another weapon
            // (Gear.WeakerProperty: half the chance; nothing guarantees it).
            bool weakFire = aff != Affinity.Fire && Gear.WeakerProperties(p, aff).Contains(Affinity.Fire);
            if (aff == Affinity.Fire || weakFire)
            {
                Pace pace = PaceOf(p);
                bool guaranteed = !weakFire && (Statuses.Has(p.PlayerGuid, Status.Eruption)
                    || (s.Power && pace.FirstPowerAfterFrenzy && Gear.Wields(p, Gear.WanderersBlazingGuise, aff)));
                float chance = EruptChance * s.Strength * (Gear.Has(p, Gear.MoltenIronOrb) ? 1.6f : 1f)
                    * (weakFire ? Gear.WeakerProperty : 1f);
                erupted = guaranteed || GameRandom.Shared.NextDouble() < chance;
                if (erupted)
                {
                    damage = (uint)(damage * (Gear.Has(p, Gear.VolcanicBracer) ? 2.5f : 2f));
                    s.Erupted.Add(target);
                    HitEffects.PlayOn(target, 11059, Statuses.Viewers(target, p));   // PFX_Combat_Fire_Generic_Explosion_02m
                    if (Gear.Has(p, Gear.BandOfFlame))
                        Statuses.Apply(target, Status.Burn, p, power: s.Damage * BurnPerSecond);
                    if (guaranteed && s.Power && Gear.Wields(p, Gear.WanderersBlazingGuise, aff) && Creatures.PositionOfGuid(target) is Vector3 at)
                    {
                        Field(s, at, 3f, 4, null, 0.2f, effect: 12729);                // the blazing cyclone
                        Gear.Fired(p, Gear.WanderersBlazingGuise, "first Power Attack after Frenzy Erupted, blazing cyclone 3 m / 4 s");
                    }
                    if (weakFire)
                        Gear.Fired(p, WeakerItem(p, Affinity.Fire), "weaker Erupt (no Fire weapon)");
                }
            }
            if (Statuses.Has(target, Status.Weakened) == false && aff == Affinity.Affliction && Gear.Has(p, Gear.BeltOfVirulence)
                && Statuses.AtMax(p.PlayerGuid, Status.Infect))
                Statuses.Apply(target, Status.Weakened, p);
            float lifeBefore = Creatures.HealthFraction(target);
            var (dealt, killed) = Creatures.Damage(p, target, damage, s.Ranged);
            if (dealt == 0 && !killed)
                return;
            int inARow;
            Pace pc = PaceOf(p);
            lock (sync)
            {
                DateTime now = GameClock.UtcNow;
                inARow = pc.Streak.TryGetValue(target, out var st) && now - st.At <= ComboWindow ? st.Count + 1 : 1;
                pc.Streak[target] = (inARow, now);
                foreach (ulong old in pc.Streak.Where(x => now - x.Value.At > ComboWindow).Select(x => x.Key).ToList())
                    pc.Streak.Remove(old);
            }
            s.Hits.Add(target);
            var hit = new Hit { Swing = s, Target = target, Dealt = dealt, Killed = killed, Erupted = erupted, InARow = inARow };
            if (!killed)
            {
                then?.Invoke(hit);
                Gear.OnHit(hit, lifeBefore);
            }
            Property(hit);
        }

        /// <summary>
        /// The on-hit properties (wiki / 21 Mar 2016 notes P4197: Flow, Energize, Regrowth, Infect, Siphon, Rejuvenate):
        /// the weapon affinity's own, then the weaker one of each accessory affinity the weapon doesn't have
        /// (<see cref="Gear.WeakerProperties"/>; Fire's weaker Erupt is rolled in <see cref="Strike"/>).
        /// </summary>
        private static void Property(Hit h)
        {
            Player p = h.Swing.Player;
            Affinity weapon = h.Swing.Kit.Affinity;
            PropertyOf(h, weapon, 1f);
            foreach (Affinity a in Gear.WeakerProperties(p, weapon))
                if (a != Affinity.Fire && PropertyOf(h, a, Gear.WeakerProperty))
                    Gear.Fired(p, WeakerItem(p, a), $"weaker {PropertyName(a)} (no {a} weapon)");
        }

        /// <summary>The on-hit property of an affinity (21 Mar 2016 notes, P4197).</summary>
        private static string PropertyName(Affinity a) => a switch
        {
            Affinity.Fire => "Erupt", Affinity.Water => "Flow", Affinity.Lightning => "Energize", Affinity.Earth => "Regrowth",
            Affinity.Affliction => "Infect", Affinity.Shadow => "Siphon", Affinity.Radiance => "Rejuvenate", _ => "none"
        };

        /// <summary>The first equipped accessory of an affinity (whose weaker property fired; for the log).</summary>
        private static uint WeakerItem(Player p, Affinity a)
            => p.Inventory?.Items.Where(i => i.Container == Inventory.Inventory.EquippedContainer)
                   .Select(i => i.ItemDefinitionId).FirstOrDefault(id => Gear.AccessoryAffinity(id) == a) ?? 0;

        /// <summary>
        /// One affinity's on-hit property at a strength: 1 for the weapon's own, <see cref="Gear.WeakerProperty"/> for an
        /// accessory's weaker version, where it happens on that share of the hits (Flow, Energize, Infect), with that
        /// share of the chance (Regrowth, Rejuvenate) or turns that share of the damage into life (Siphon). The
        /// accessories' boosts apply to either. True when the property happened.
        /// </summary>
        private static bool PropertyOf(Hit h, Affinity affinity, float strength)
        {
            Swing s = h.Swing;
            Player p = s.Player;
            bool some = strength >= 1f || GameRandom.Shared.NextDouble() < strength;
            switch (affinity)
            {
                case Affinity.Water:
                    if (!some)
                        return false;
                    int flow = Gear.Has(p, Gear.RingOfTheRisingTide) ? 2 : 1;
                    Statuses.Apply(p.PlayerGuid, Status.Flow, p, stacks: flow);
                    // Flow raises the Energy maximum while it lasts (WeaponAttacks.EnergyCap; Sigil of Piercing Floods:
                    // more per stack); the stack's Energy is ours on top. GainEnergy also tells the client the new maximum.
                    WeaponAttacks.GainEnergy(p, FlowEnergy * flow);
                    return true;
                case Affinity.Lightning:
                    if (!s.Power || !some)
                        return false;
                    Statuses.Apply(p.PlayerGuid, Status.Energize, p,
                        seconds: Statuses.Defs[Status.Energize].Seconds * (Gear.Has(p, Gear.EarringsOfEnduringEnergy) ? 1.5f : 1f));
                    return true;
                case Affinity.Earth:
                    float chance = RegrowthChance * s.Strength * strength * (Gear.Has(p, Gear.BracerOfSurvival) ? 1.75f : 1f);
                    if (GameRandom.Shared.NextDouble() >= chance)
                        return false;
                    Health.Heal(p, (uint)(Health.Max(p) * RegrowthShare * (Gear.Has(p, Gear.DefendersWristguard) ? 1.6f : 1f)));
                    HitEffects.PlayOn(p.PlayerGuid, 11668, Statuses.Viewers(p.PlayerGuid));
                    if (Gear.Has(p, Gear.RingOfIndifference))
                        Statuses.Apply(p.PlayerGuid, Status.Bulwark, p);
                    return true;
                case Affinity.Affliction:
                    if (!some)
                        return false;
                    Statuses.Apply(p.PlayerGuid, Status.Infect, p, stacks: Gear.Has(p, Gear.DefilersPiercings) ? 2 : 1);
                    return true;
                case Affinity.Shadow:
                    float share = (s.Power ? SiphonShare * (Gear.Has(p, Gear.ShadowforgedBand) ? 1.6f : 1f)
                        : Gear.Has(p, Gear.EarringsOfDarkestNight) ? SiphonShare * 0.5f : 0f) * strength;
                    // Plate of Unrelenting Vengeance: "significantly" more Siphon while its window runs (TryVengeance).
                    if (Recently(p, "revenge", VengeanceSiphon) && Gear.Wields(p, Gear.PlateOfUnrelentingVengeance, Affinity.Shadow))
                        share *= 2f;
                    if (share <= 0)
                        return false;
                    Health.Heal(p, (uint)Math.Max(1, h.Dealt * share * s.Strength));
                    // Spite Etched Bracer (574932): "Siphon temporarily increases the damage opponents take when you
                    // attack them" — when Siphon happens (was: on every Shadow hit, Siphon or not).
                    if (!h.Killed && Gear.Has(p, Gear.SpiteEtchedBracer))
                        Statuses.Apply(h.Target, Status.Siphoned, p);
                    return true;
                case Affinity.Radiance:
                    if (GameRandom.Shared.NextDouble() >= RejuvenateChance * s.Strength * strength)
                        return false;
                    Statuses.Apply(p.PlayerGuid, Status.Rejuvenate, p,
                        power: Health.Max(p) * RejuvenateShare * (Gear.Has(p, Gear.BlessedBrooch) ? 2f : 1f),
                        seconds: Statuses.Defs[Status.Rejuvenate].Seconds * (Gear.Has(p, Gear.RadiantBulwark) ? 1.6f : 1f));
                    return true;
            }
            return false;
        }
    }
}
