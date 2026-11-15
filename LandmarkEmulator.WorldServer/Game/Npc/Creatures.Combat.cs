// Creatures.Combat.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// Creature weapon combat: creature attacks on players (melee, ranged bolts, Abomination spit, the shots in flight), hit
// tests (sight, cones, sweeps, rays), and player weapons hitting creatures (damage, status damage, execute, wounds,
// swings, strikes, hits, shield blocks).

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        // ---- Weapon combat (Combat.WeaponCombat) ---------------------------------------------------------------------

        /// <summary>
        /// A creature's attack lands on a player: its damage (less while it Rots or is Weakened) goes through the
        /// player's defences (<see cref="Combat.WeaponCombat.Incoming"/>: blocks, Harden, shields, armour), then hurts.
        /// </summary>
        /// <param name="ability">The creature ability that hit (Combat.CreatureAbilities): its name is the combat spam's
        /// [*Ability*] (CombatResourceEvent +0x40; rank 2 / 3 names only to 0.695 clients). Null: no name.</param>
        private static void HurtPlayer(Creature c, Player t, uint damage, Combat.CreatureAbilities.Ability ability = null)
        {
            uint amount = (uint)Math.Round(damage * Combat.Statuses.DealtFactor(c.Guid));
            amount = Combat.WeaponCombat.Incoming(t, amount, c.Guid, c.Position);
            if (amount == 0)
                return;
            Health.Damage(t, amount, sourceGuid: c.Guid);
            SendCombatEvent(t, c.Guid, t.PlayerGuid, amount, ability?.Name ?? 0);
        }

        // ---- Abomination spit as a projectile ----------------------------------------------------------------------------

        /// <summary>
        /// The Abomination's "poisonous lumps of goo" travel: wiki Monsters (PvE) — it alternates one projectile with a
        /// spreading volley of three, and strafing or terrain cover are the only ways to avoid them [P]. Speed and size
        /// are ProjectileDefinitions row 54
        /// (SPEED 25, RADIUS 1, COLLISIONEFFECT_ID 11625 = <see cref="AbominationSpitImpact"/>, bone Tongue_05) [P: matched
        /// by the impact effect]. The spread angle of the triple is ours [I]. Each lump flies as a Projectiles 0xEE shot
        /// (<see cref="Projectiles"/>, row 54: the client starts it at the creature's Tongue_05 bone when the creature is a
        /// full entity there, and draws the skull model and trail; tested 2026-10-17, L138 / L156); Delete lands it where
        /// the server resolved it. (PlayerUpdate LaunchProjectile 0x31 is an empty handler in both builds, L139.) The release
        /// and impact composites stay as before [I: whether Delete plays COLLISIONEFFECT_ID itself is open, L156].
        /// </summary>
        private const float SpitSpeed = 25f, SpitRadius = 1f, SpitSpreadDegrees = 12f, BodyHalfWidth = 0.5f;

        /// <summary>ProjectileDefinitions row of the Abomination's skull toss (model FX_Projectiles_…_Affliction_Skull_01).</summary>
        private const uint SpitProjectile = 54;

        /// <summary>Draws a healer's radiance bolt from the creature to <paramref name="to"/> (Projectiles 0xEE, row 112).</summary>
        private static void ShowBolt(Creature c, Vector3 to, ulong target, List<Player> viewers)
        {
            Vector3 from = Eye(c);
            uint id = Projectiles.NewId();
            Projectiles.Create(viewers, id, HealerBoltProjectile, from, to - from, c.Guid, to, target);
            int ms = (int)(Vector3.Distance(from, to) / HealerBoltSpeed * 1000f) + 50;
            _ = GameClock.Delay(ms).ContinueWith(_ => Projectiles.Delete(viewers, id, to, true, target));
        }

        /// <summary>The projectile row an outpost ranged creature shoots (0 = none), from its name [I].</summary>
        private static uint RangedProjectileFor(string name)
        {
            bool Has(params string[] words) => words.Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase));
            bool archer = Has("Ranged", "Archer", "shot", "Bowman");
            bool caster = Has("Caster", "mancer", "Lightbringer") || (Has("mage") && !Has("Damage"));
            if (!archer && !caster)
                return 0;
            if (Has("Fire", "Flame")) return archer ? 87u : 94u;
            if (Has("Frost", "Cold", "Ice")) return archer ? 90u : 97u;
            if (Has("Storm", "Shock", "Lightning")) return archer ? 88u : 96u;
            if (Has("Shadow", "Dark")) return archer ? 89u : 98u;
            if (Has("Flash", "Light", "Radian")) return archer ? 91u : 95u;
            if (Has("Tox", "Plague", "Blight")) return archer ? 86u : 100u;
            return archer ? 85u : 109u;
        }

        /// <summary>
        /// An outpost archer's or caster's shot: one projectile at where the target is now, landing (hit or miss) when it
        /// arrives, like the Abomination's spit (P5727: outpost NPCs shoot; the caller checks sight).
        /// </summary>
        private static void Shoot(Creature c, Creature foe, Player player, Vector3 at, DateTime now,
            Combat.CreatureAbilities.Ability ability)
        {
            uint row = c.Kind.Projectile;
            (float speed, uint impact) = creatureShots.TryGetValue(row, out var known) ? known : (40f, 0u);
            Vector3 origin = Eye(c), aim = at + new Vector3(0f, 1f, 0f);
            List<Player> viewers = ViewersOf(c);
            ulong target = foe?.Guid ?? player?.PlayerGuid ?? 0;
            uint id = Projectiles.NewId();
            Projectiles.Create(viewers, id, row, origin, aim - origin, c.Guid, aim, target);
            lock (shots)
                shots.Add(new Shot
                {
                    From = c, Player = player, Foe = foe, Origin = origin, Aim = aim, Ability = ability, ProjectileId = id,
                    Impact = impact, Arrive = now + TimeSpan.FromSeconds(Vector3.Distance(origin, aim) / speed)
                });
        }

        /// <summary>Throws one spit (or, every other time, three spread ones) at where the target is now.</summary>
        private static void Spit(Creature c, Creature foe, Player player, Vector3 at, DateTime now,
            Combat.CreatureAbilities.Ability ability = null)
        {
            c.Spits++;
            Vector3 origin = Eye(c), aim = at + new Vector3(0f, 1f, 0f);
            var aims = new List<Vector3> { aim };
            if (c.Spits % 2 == 0)
                foreach (float degrees in new[] { -SpitSpreadDegrees, SpitSpreadDegrees })
                    aims.Add(origin + Vector3.Transform(aim - origin, Quaternion.CreateFromAxisAngle(Vector3.UnitY, degrees * MathF.PI / 180f)));
            List<Player> viewers = ViewersOf(c);
            ulong target = foe?.Guid ?? player?.PlayerGuid ?? 0;
            lock (shots)
                foreach (Vector3 a in aims)
                {
                    uint id = Projectiles.NewId();
                    Projectiles.Create(viewers, id, SpitProjectile, origin, a - origin, c.Guid, a, target);
                    shots.Add(new Shot
                    {
                        From = c, Player = player, Foe = foe, Origin = origin, Aim = a, Ability = ability, ProjectileId = id,
                        Arrive = now + TimeSpan.FromSeconds(Vector3.Distance(origin, a) / SpitSpeed)
                    });
                }
        }

        /// <summary>
        /// Lands the spits that have arrived: a hit when the target is still within the projectile's radius of the aim point
        /// (plus half a body) and no rock or ruin wall stood in the way (cavern creatures, <see cref="Sight"/>); a miss
        /// splashes where it was aimed.
        /// </summary>
        private static void ResolveShots(DateTime now)
        {
            List<Shot> due;
            lock (shots)
            {
                if (shots.Count == 0)
                    return;
                due = shots.Where(s => s.Arrive <= now).ToList();
                shots.RemoveAll(s => s.Arrive <= now);
            }
            foreach (Shot shot in due)
            {
                Creature c = shot.From;
                List<Player> viewers = ViewersOf(c);
                bool blocked = c.Cavern >= 0 && !Sight.Clear(c.Zone, shot.Origin, shot.Aim);
                bool hit = false;
                if (!blocked && shot.Foe != null && Alive(shot.Foe))
                    hit = Vector3.Distance(shot.Foe.Position + new Vector3(0f, 1f, 0f), shot.Aim) <= SpitRadius + BodyHalfWidth;
                else if (!blocked && shot.Player != null && !Health.IsDead(shot.Player) && shot.Player.ZoneId == c.Zone
                    && PlayerManager.FindByGuid(shot.Player.PlayerGuid) == shot.Player)
                    hit = Vector3.Distance(shot.Player.Position + new Vector3(0f, 1f, 0f), shot.Aim) <= SpitRadius + BodyHalfWidth;
                Projectiles.Delete(viewers, shot.ProjectileId, shot.Aim, hit, hit ? shot.Foe?.Guid ?? shot.Player?.PlayerGuid ?? 0 : 0);
                if (!hit)
                {
                    HitEffects.PlayAt(shot.Aim, shot.Impact, viewers);
                    continue;
                }
                uint damage = shot.Ability == null ? c.Kind.Damage : (uint)MathF.Round(c.Kind.Damage * shot.Ability.DamageFactor);
                if (shot.Foe != null)
                    HurtCreature(c, shot.Foe, damage, shot.Impact);
                else
                {
                    HitEffects.PlayOn(shot.Player.PlayerGuid, shot.Impact, viewers);
                    HurtPlayer(c, shot.Player, damage, shot.Ability);
                }
            }
        }

        /// <summary>
        /// A cavern creature sees this player (P5727: outpost NPCs stop shooting through walls and ceilings; <see
        /// cref="Sight"/>). Surface creatures always do (no terrain test there).
        /// </summary>
        private static bool Sees(Creature c, Vector3 player)
            => c.Cavern < 0 || Sight.Clear(c.Zone, Eye(c), player + new Vector3(0f, 1.5f, 0f));

        /// <summary>Living creatures in front: within <paramref name="range"/> m and ±<paramref name="halfAngle"/>° of the flat direction.</summary>
        public static List<ulong> InCone(uint zone, Vector3 from, Vector3 forward, float range, float halfAngle)
        {
            float cos = MathF.Cos(halfAngle * MathF.PI / 180f);
            lock (sync)
                return Nearby(zone, from, range + 1f).Where(c => Alive(c) && MathF.Abs(c.Position.Y - from.Y) <= 4f + range * 0.3f)
                    .Where(c =>
                    {
                        Vector3 to = new(c.Position.X - from.X, 0f, c.Position.Z - from.Z);
                        float len = to.Length();
                        return len < 1.5f || Vector3.Dot(to / len, forward) >= cos;
                    })
                    .OrderBy(c => Geometry.Flat(c.Position, from)).Select(c => c.Guid).Distinct().ToList();
        }

        /// <summary>
        /// The server check of one opponent a client Sweep targeter reported (FindTarget 0x27/0x24; WeaponCombat.Targeters,
        /// OPEN-LEADS L170): a living creature on this landscape, within <paramref name="range"/> m (flat) of
        /// <paramref name="from"/>, inside ±<paramref name="halfAngle"/>° of one of <paramref name="forwards"/> (or closer
        /// than 1.5 m), at most the cone's height off (<see cref="InCone"/>'s rule), and for a cavern creature in sight of
        /// the player's eye (<see cref="Sight"/>, as <see cref="InSight"/>).
        /// </summary>
        public static bool InSweep(uint zone, ulong guid, Vector3 from, IEnumerable<Vector3> forwards, float range, float halfAngle)
        {
            if (Find(guid) is not Creature c || !Alive(c) || c.Zone != zone)
                return false;
            if (!InSweepShape(from, c.Position, forwards, range, halfAngle))
                return false;
            return c.Cavern < 0 || Sight.Clear(zone, from + new Vector3(0f, 1.5f, 0f), Eye(c));
        }

        /// <summary>
        /// <see cref="InSweep"/>'s geometry: <paramref name="at"/> within <paramref name="range"/> m of <paramref name="from"/>
        /// on the flat, at most 4 m + 0.3 × range off in height, and inside ±<paramref name="halfAngle"/>° of one of the flat
        /// unit <paramref name="forwards"/> (or closer than 1.5 m, where any direction counts).
        /// </summary>
        internal static bool InSweepShape(Vector3 from, Vector3 at, IEnumerable<Vector3> forwards, float range, float halfAngle)
        {
            Vector3 to = new(at.X - from.X, 0f, at.Z - from.Z);
            float len = to.Length();
            if (len > range || MathF.Abs(at.Y - from.Y) > 4f + range * 0.3f)
                return false;
            float cos = MathF.Cos(halfAngle * MathF.PI / 180f);
            return len < 1.5f || forwards.Any(f => Vector3.Dot(to / len, f) >= cos);
        }

        /// <summary>
        /// Living creatures whose upright body (0.5–4.5 m above the feet) passes within <paramref name="width"/> m of a
        /// ray, nearest first. A single point at +1 m missed camera aim at a giant's chest/head (reticle on the model,
        /// ray clear of the feet centre).
        /// </summary>
        public static List<ulong> AlongRay(uint zone, Vector3 origin, Vector3 direction, float range, float width)
        {
            var hits = new List<(float T, ulong Guid)>();
            lock (sync)
                foreach (Creature c in Nearby(zone, origin, range + 10f).Where(Alive))
                {
                    float bestT = float.MaxValue;
                    for (float h = 0.5f; h <= 4.5f; h += 1f)
                    {
                        Vector3 centre = c.Position + new Vector3(0f, h, 0f);
                        float t = Vector3.Dot(centre - origin, direction);
                        if (t <= 0 || t > range)
                            continue;
                        if (Vector3.Distance(origin + direction * t, centre) <= width && t < bestT)
                            bestT = t;
                    }
                    if (bestT < float.MaxValue)
                        hits.Add((bestT, c.Guid));
                }
            return hits.OrderBy(h => h.T).Select(h => h.Guid).Distinct().ToList();
        }

        /// <summary>
        /// Weapon damage on a creature by guid: the usual hit (Torment applies, aggro, reaction, death, loot), with or
        /// without the weapon's impact effect. Returns the damage dealt and whether it died.
        /// </summary>
        public static (uint Dealt, bool Killed) Damage(Player attacker, ulong guid, uint amount, bool ranged, bool impact = true)
        {
            if (Find(guid) is not Creature c || !Alive(c) || amount == 0)
                return (0, false);
            Health.EnteredCombat(attacker);
            if (c.Kind.Style == Behaviour.Exploder)
            {
                Hit(attacker, c, amount, ranged);
                return (amount, true);
            }
            uint before = c.Health;
            if (impact)
                Hit(attacker, c, amount, ranged);
            else
                Wound(attacker, c, (uint)(amount * Combat.Statuses.TakenFactor(c.Guid)));
            uint dealt = before > c.Health ? before - c.Health : (c.State == State.Dead ? before : 0);
            return (dealt, c.State == State.Dead);
        }

        /// <summary>Damage over time from a state (Burn, Rot, Condemn with the Hauberk): numbers, no impact or reaction.</summary>
        public static void StatusDamage(Player source, ulong guid, uint amount)
        {
            // A Burn / Rot whose player has left still ticks, but as nobody's: no aggro on, combat text to, kill credit,
            // goals or loot bag for a session that is gone (bughunt-combat.md B8; lingering areas and Bleed skip them too).
            if (source != null && source.Disconnected)
                source = null;
            if (Find(guid) is Creature c && Alive(c) && c.Kind.Style != Behaviour.Exploder)
            {
                Health.EnteredCombat(source);
                Wound(source, c, amount);
            }
        }

        /// <summary>An armour "instantly kill" effect on a creature low on life (not on an Elite).</summary>
        public static void Execute(Player attacker, ulong guid)
        {
            if (Find(guid) is Creature c && Alive(c) && !c.Boss)
                Wound(attacker, c, c.Health);
        }

        /// <summary>Takes health without the impact effect or hit reaction (states, splash, revenge).</summary>
        private static void Wound(Player attacker, Creature c, uint amount)
        {
            bool died, engaged = false;
            lock (sync)
            {
                if (c.State == State.Dead || Shielded(c))
                    return;
                c.Health = amount >= c.Health ? 0 : c.Health - amount;
                c.LastHurt = GameClock.UtcNow;
                died = c.Health == 0;
                if (!died && attacker != null)
                    engaged = Provoked(c, attacker);
                if (!died)
                    NoteDamage(c, attacker, amount);
            }
            SendHitpoints(c, amount);
            if (attacker != null)
                SendCombatEvent(attacker, attacker.PlayerGuid, c.Guid, amount);
            if (died)
                Kill(c, attacker);
            else if (engaged && c.Story && c.State == State.Chase)
                StoryTools.CreatureCombat(c.Guid, true);
        }

        /// <summary>
        /// A weapon swing (any cast that isn't a tool's): the creature nearest the aim point within reach takes the
        /// player's damage. Returns true if something was hit.
        /// </summary>
        public static bool Swing(Player attacker, Vector3 aim, uint damage)
        {
            Creature hit;
            lock (sync)
                hit = Nearby(attacker.ZoneId, attacker.Position, 6f).Where(c => c.State != State.Dead)
                    .Where(c => Geometry.Flat(c.Position, attacker.Position) <= 4f || Geometry.Flat(c.Position, aim) <= 2.5f)
                    .OrderBy(c => Geometry.Flat(c.Position, aim)).FirstOrDefault();
            return hit != null && Hit(attacker, hit, damage);
        }

        /// <summary>
        /// A targeted attack (gear abilities, ranged weapons): the creature with this guid takes the damage if it is alive,
        /// on the attacker's landscape and within <paramref name="range"/> metres. Returns true if it was hit.
        /// </summary>
        public static bool Strike(Player attacker, ulong guid, uint damage, float range)
        {
            Creature hit;
            lock (sync)
                hit = Nearby(attacker.ZoneId, attacker.Position, range).FirstOrDefault(c => c.Guid == guid && c.State != State.Dead);
            return hit != null && Hit(attacker, hit, damage);
        }

        /// <summary>
        /// A ranged shot along the player's aim (camera origin + unit direction from the cast): the first living creature
        /// whose centre (1 m above its feet) passes within 1.5 m of the ray, up to <paramref name="range"/> metres.
        /// </summary>
        public static bool Shoot(Player attacker, Vector3 origin, Vector3 direction, uint damage, float range)
        {
            Creature hit = null;
            float best = float.MaxValue;
            lock (sync)
                foreach (Creature c in Nearby(attacker.ZoneId, attacker.Position, range + 10f).Where(c => c.State != State.Dead))
                {
                    Vector3 centre = c.Position + new Vector3(0f, 1f, 0f);
                    float t = Vector3.Dot(centre - origin, direction);
                    if (t <= 0 || t > range + 10f)
                        continue;
                    float miss = Vector3.Distance(origin + direction * t, centre);
                    if (miss <= 1.5f && t < best)
                    {
                        best = t;
                        hit = c;
                    }
                }
            return hit != null && Hit(attacker, hit, damage, ranged: true);
        }

        /// <summary>Applies one attack to a creature: damage (±15 %), aggro, hit reaction or death and loot.</summary>
        private static bool Hit(Player attacker, Creature hit, uint damage, bool ranged = false)
        {
            if (hit.Kind.Style == Behaviour.Exploder)
            {
                // Shooting or hitting a Fiery Fungus sets it off (wiki: shoot them to set them off from a safe
                // distance). Same arming as approach: swell composite then boom; loot goes to the attacker.
                bool arm = false;
                lock (sync)
                    if (hit.FuseAt == default)
                    {
                        hit.Target = attacker;
                        arm = true;
                    }
                    else if (hit.FuseAt > GameClock.UtcNow)
                        hit.Target = attacker;
                if (arm)
                    ArmExploder(hit, attacker, attacker.Position, GameClock.UtcNow);
                SendCombatEvent(attacker, attacker.PlayerGuid, hit.Guid, damage);
                Health.HitConfirmed(attacker);
                HitEffects.Play(attacker, hit.Guid, ViewersOf(hit), ranged);
                return true;
            }
            // A shield block (Combat Node "Secondary Ability", Combat.CreatureAbilities.Role.Block): the blow lands (effect,
            // reaction, aggro) but deals nothing.
            uint dealt = Shielded(hit) ? 0u : (uint)(damage * (0.85 + random.NextDouble() * 0.3) * Combat.Statuses.TakenFactor(hit.Guid));
            bool died, engaged = false;
            lock (sync)
            {
                hit.Health = dealt >= hit.Health ? 0 : hit.Health - dealt;
                hit.LastHurt = GameClock.UtcNow;
                died = hit.Health == 0;
                if (!died)
                    engaged = Provoked(hit, attacker);
                if (!died)
                    NoteDamage(hit, attacker, dealt);
            }
            if (engaged && hit.Story && hit.State == State.Chase)
                StoryTools.CreatureCombat(hit.Guid, true);
            SendHitpoints(hit, dealt);
            SendCombatEvent(attacker, attacker.PlayerGuid, hit.Guid, dealt);
            Health.HitConfirmed(attacker);
            HitEffects.Play(attacker, hit.Guid, ViewersOf(hit), ranged);
            if (!died)
                PlayAnim(hit, AnimOuch, attacker.Position);
            if (died)
                Kill(hit, attacker);
            return true;
        }

        /// <summary>A shield block is up (<see cref="Combat.CreatureAbilities.Role.Block"/>): no damage gets through.</summary>
        private static bool Shielded(Creature c) => c.ShieldUntil != default && GameClock.UtcNow < c.ShieldUntil;
    }
}
