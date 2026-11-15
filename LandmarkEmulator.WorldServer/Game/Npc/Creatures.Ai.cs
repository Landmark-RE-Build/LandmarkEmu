// Creatures.Ai.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// The creature AI: one think step (idle, chase, return, flee), stepping towards a point, aggro and target choice
// (provoked, highest damage dealer), looking for a fight and ending one, the Target Dummy's step, and the movement /
// action gates (stuns, roots, slows).

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        /// <summary>
        /// One AI step for a creature. Idle: wander around its home, or start chasing the nearest living player within
        /// <see cref="AggroRange"/>. Chase: run to the target and hit it every <see cref="AttackInterval"/> once in reach; give
        /// up when the target dies, leaves or the creature is <see cref="LeashRange"/> from home. Return: run home and heal.
        /// Dead: respawn after <see cref="RespawnTime"/>. Movement is only sent when the creature actually moved.
        /// </summary>
        private static void Think(Creature c, List<Player> players, DateTime now, float dt)
        {
            if (c.State == State.Dead)
            {
                if (c.RemoveAt != default && now >= c.RemoveAt)
                {
                    c.RemoveAt = default;
                    foreach (Player s in ViewersOf(c))
                        RemoveFor(s, c.Guid);
                    // An exploded story fungus / mine: gone for good (its spawner makes a new one, StoryTools.CreatureDied).
                    if (c.Story)
                    {
                        RemoveFromRegion(c);
                        return;
                    }
                }
                if (now >= c.RespawnAt && !c.Story)
                    Respawn(c);
                return;
            }
            if (c.Kind.Style == Behaviour.Exploder)
            {
                ThinkFungus(c, players, now);
                return;
            }
            if (c.Kind.Style == Behaviour.Dummy)
            {
                ThinkDummy(c, now);
                return;
            }
            // A siege engine never moves (it takes its heading from its placed prop on its first step).
            if (c.Kind.Style == Behaviour.Siege && c.State is State.Idle or State.Chase)
            {
                ThinkSiege(c, players, now);
                return;
            }
            // The spawn heading (P4715): taken on the first step, before the creature can have moved or turned (new
            // creatures start Idle with their first wander seconds away; an engage this step only sets the state).
            c.HomeYaw ??= c.Yaw;
            c.Moved = false;
            Vector3 before = c.Position;
            switch (c.State)
            {
                case State.Idle:
                {
                    // Combat comes before a scripted walk: combat AI outranks everything else on every creature (dev, 4
                    // May 2016, "[Feedback] Prop Linking", P5225). A walk that combat interrupts goes on afterwards
                    // (EndCombat).
                    if (Engage(c, players, now))
                        break;
                    if (c.WalkTo is Vector3 dest)
                    {
                        // A story walk: the Travel Point becomes its new home, and the point hears it arrived.
                        if (Walk(c, dest, WanderSpeed * 1.5f * dt))
                        {
                            c.WalkTo = null;
                            c.Home = c.Position;
                            // Its new home's heading: the way it arrived (P4715 faces it this way after a fight).
                            c.HomeYaw = c.Yaw;
                            StoryTools.CreatureArrived(c.Guid, c.WalkTag);
                        }
                        break;
                    }
                    if (c.FocusAt is Vector3 focus)
                    {
                        Face(c, focus);
                        break;
                    }
                    // Chompers stand; so do creatures on Combat Tactics "Stationary" (in place until visitors fight
                    // them) and "Do Nothing" (in place, doing nothing) — wiki "Creature Prop", General Settings.
                    if (c.Kind.Style == Behaviour.Stationary || c.Tactics != TacticsStandard)
                        break;
                    if (c.WanderTo is Vector3 w)
                    {
                        if (Step(c, w, WanderSpeed * dt))
                            c.WanderTo = null;
                    }
                    else if (now >= c.NextWander)
                    {
                        c.NextWander = now.AddSeconds(5 + random.NextDouble() * 10);
                        float a = (float)(random.NextDouble() * Math.PI * 2), r = 3f + (float)random.NextDouble() * 6f;
                        c.WanderTo = c.Home + new Vector3(MathF.Cos(a) * r, 0f, MathF.Sin(a) * r);
                        // With navigation: only a spot it can stroll to in a straight line (none into a wall or off a
                        // ledge); otherwise it stays put this time.
                        if (!DirectOk(c, c.WanderTo.Value))
                            c.WanderTo = null;
                    }
                    break;
                }
                case State.Chase:
                {
                    // The fight's other side: a creature foe (story creatures, 6.20) wins over a player target.
                    Player t = c.Target;
                    Creature f = c.Foe;
                    // A player who reaches a graveyard's buffer zone is let go (wiki Graveyard: roaming monsters don't
                    // attack there; Graveyards.InSafeZone).
                    bool Valid(Player p) => p != null && !Health.IsDead(p) && players.Contains(p) && p.ZoneId == c.Zone
                        && MayFight(c, p) && !Graveyards.InSafeZone(p.ZoneId, p.Position);
                    bool leashed = Geometry.Flat(c.Position, c.Anchor ?? c.Home) > LeashRange;
                    if (f != null && !FoeValid(c, f))
                        f = null;
                    if (f == null && !Valid(t) && !leashed)
                    {
                        // Its target is gone (dead, left): the next highest damage dealer, if any (P3651); else a story
                        // creature takes on the next foe near it.
                        lock (sync)
                        {
                            foreach (Player gone in c.Threat.Keys.Where(p => !Valid(p)).ToList())
                                c.Threat.Remove(gone);
                            t = c.Faction != FactionAlly && c.Threat.Count > 0 ? c.Threat.MaxBy(k => k.Value).Key : null;
                            c.Target = t;
                        }
                        if (t == null && c.Story)
                            f = NearestFoe(c, AggroRange);
                    }
                    c.Foe = f;
                    if (leashed || (f == null && !Valid(t)))
                    {
                        EndCombat(c, toIdle: false);
                        break;
                    }
                    Vector3 tp = f != null ? f.Position : t.Position;
                    ulong tg = f != null ? f.Guid : t.PlayerGuid;
                    // One attack on whichever it fights: the swing, the kind's release / impact effects, then the damage
                    // (a player's defences, or a creature's own health with hit visuals: HurtCreature).
                    void Attack(uint release, uint impact)
                    {
                        c.NextAttack = now + AttackInterval;
                        // Which of its abilities this is (Combat.CreatureAbilities): the one a Combat Node asked for, else
                        // its basic attack. Its name goes to the combat spam; ranks and specials change the damage.
                        Combat.CreatureAbilities.Ability ability = c.Pending ?? Combat.CreatureAbilities.Basic(c.Kind.Name);
                        c.Pending = null;
                        uint damage = ability == null ? c.Kind.Damage : (uint)MathF.Round(c.Kind.Damage * ability.DamageFactor);
                        PlayNpcSwing(c, tp);
                        if (release == AbominationSpitRelease && c.Kind.Projectile != 0)
                        {
                            Shoot(c, f, t, tp, now, ability);
                            return;
                        }
                        if (release == AbominationSpitRelease)
                        {
                            // A projectile that can be dodged: the impact and the damage come when it arrives (Spit).
                            HitEffects.PlayOn(c.Guid, release, ViewersOf(c));
                            Spit(c, f, t, tp, now, ability);
                            return;
                        }
                        if (release != 0 || impact != 0)
                        {
                            List<Player> viewers = ViewersOf(c);
                            if (release != 0)
                                HitEffects.PlayOn(c.Guid, release, viewers);
                            if (release == HealerBoltRelease)
                                ShowBolt(c, tp + new Vector3(0f, 1f, 0f), tg, viewers);
                            if (impact != 0)
                                HitEffects.PlayOn(tg, impact, viewers);
                        }
                        if (f != null)
                            HurtCreature(c, f, damage);
                        else
                            HurtPlayer(c, t, damage, ability);
                    }
                    uint meleeImpact = f != null ? CreatureMeleeImpact : 0u;
                    float d = Dist(c, tp);
                    // A healer first looks after its side: a heal takes this step (it is "busy healing", P4696); when nobody
                    // needs one it fights on below as a ranged caster and follows a target that leaves its range.
                    if (c.Kind.Healer && TryHeal(c, now))
                        break;
                    if (c.Tactics == TacticsStationary && c.Kind.Style != Behaviour.Stationary)
                    {
                        // Combat Tactics "Stationary": it turns and strikes whoever is in reach (spits when ranged), but
                        // never moves; out of reach for long it calms down (as a Chomper).
                        Face(c, tp);
                        float reach = c.Kind.Style == Behaviour.Ranged ? SpitRange : AttackRange;
                        if (d > Math.Max(reach * 1.6f, AggroRange))
                            EndCombat(c, toIdle: true);
                        else if (d <= reach && MathF.Abs(tp.Y - c.Position.Y) <= MaxReachHeight && now >= c.NextAttack
                            && CanAct(c) && (c.Kind.Style != Behaviour.Ranged || Sees(c, tp)))
                            Attack(0, meleeImpact);
                        break;
                    }
                    if (c.Kind.Style == Behaviour.Stationary)
                    {
                        // A Chomper doesn't move: it turns and spews its spore cloud on anyone in reach, and calms down
                        // once they're gone.
                        Face(c, tp);
                        // (Calms only beyond AggroRange, so an idle Chomper doesn't re-engage the same target at once and
                        // flap its spawner's enters / exits combat Links.)
                        if (d > Math.Max(SporeReach * 1.6f, AggroRange + 1f))
                            EndCombat(c, toIdle: true);
                        else if (d <= SporeReach && now >= c.NextAttack && CanAct(c))
                            Attack(ChomperSporeRelease, ChomperSporeImpact);
                        break;
                    }
                    if (c.Kind.Style == Behaviour.Ranged)
                    {
                        // An Abomination closes in to spitting range, backs off from anyone too close, and spits. A
                        // healer does the same with radiance bolts: healers with nobody to heal now chase enemies who
                        // leave their range instead of standing still (26 Apr 2016, P4696) [P] — the
                        // step towards a target beyond SpitRange is that pursuit.
                        if (d > SpitRange)
                            Walk(c, tp, RunSpeed * 0.8f * dt, stopShort: SpitRange * 0.8f, chase: true);
                        else if (d < SpitKeepAway)
                        {
                            Vector3 away = new(c.Position.X - tp.X, 0f, c.Position.Z - tp.Z);
                            if (away.LengthSquared() > 0.01f)
                                Step(c, c.Position + Vector3.Normalize(away) * 4f, RunSpeed * 0.6f * dt);
                        }
                        else
                        {
                            Face(c, tp);
                            // No shot through rock or an outpost wall (P5727): it moves in until it sees the target.
                            if (now >= c.NextAttack && CanAct(c) && !Sees(c, tp))
                                Walk(c, tp, RunSpeed * 0.8f * dt, stopShort: 2f, chase: true);
                            else if (now >= c.NextAttack && CanAct(c))
                            {
                                if (c.Kind.Healer)
                                    Attack(HealerBoltRelease, HealerBoltImpact);
                                else
                                    Attack(AbominationSpitRelease, AbominationSpitImpact);
                            }
                        }
                        break;
                    }
                    if (d > AttackRange)
                        Walk(c, tp, RunSpeed * dt, stopShort: AttackRange * 0.8f, chase: true);
                    else if (MathF.Abs(tp.Y - c.Position.Y) > MaxReachHeight)
                    {
                        // Right above or below (the creature walks the generated ground; the player may be in a cave,
                        // on rocks or on a build): it can't reach, so it waits there, facing the player.
                        Face(c, tp);
                    }
                    else
                    {
                        Face(c, tp);
                        if (now >= c.NextAttack && CanAct(c))
                            Attack(0, meleeImpact);
                    }
                    break;
                }
                case State.Flee:
                {
                    // Run straight away from the player; calm down once safe (or too far from home: head back).
                    Player t = c.Target;
                    if (t == null || !players.Contains(t) || t.ZoneId != c.Zone || Geometry.Flat(t.Position, c.Position) >= SafeRange)
                    {
                        c.State = State.Idle;
                        c.Target = null;
                        c.WanderTo = null;
                        c.NextWander = now.AddSeconds(3);
                        break;
                    }
                    if (Geometry.Flat(c.Position, c.Home) > LeashRange)
                    {
                        c.State = State.Return;
                        c.Target = null;
                        break;
                    }
                    Vector3 away = new(c.Position.X - t.Position.X, 0f, c.Position.Z - t.Position.Z);
                    if (away.LengthSquared() < 0.01f)
                        away = new Vector3(MathF.Sin(c.Yaw), 0f, MathF.Cos(c.Yaw));
                    Step(c, c.Position + Vector3.Normalize(away) * 5f, RunSpeed * 1.3f * dt);
                    break;
                }
                case State.Return:
                    if (Walk(c, c.Home, RunSpeed * dt))
                    {
                        DropPath(c);
                        c.State = State.Idle;
                        c.Health = c.Kind.MaxHealth;
                        SendHitpoints(c, 0);
                        // A creature back at its spawn point faces the right way again (26 Apr 2016, P4715) [P]: the
                        // heading it spawned with. Moved → one movement update (the arrival step
                        // sends one anyway, so this costs no extra packet).
                        if (c.HomeYaw is float homeYaw && MathF.Abs(homeYaw - c.Yaw) > 0.01f)
                        {
                            c.Yaw = homeYaw;
                            c.Moved = true;
                        }
                        // Its next wander waits a little, so it is seen standing at its post facing the right way.
                        c.NextWander = now.AddSeconds(5 + random.NextDouble() * 10);
                    }
                    break;
            }
            bool moving = c.Position != before;
            c.Velocity = moving && dt > 0 ? new Vector3(c.Position.X - before.X, c.Position.Y - before.Y, c.Position.Z - before.Z) / dt : Vector3.Zero;
            if (c.Moved || (c.WasMoving && !moving))
                SendMovement(c);
            c.WasMoving = moving;
        }

        /// <summary>
        /// Moves toward a point on the ground in a straight line; true once there — or blocked (a wall or drop: callers
        /// such as wandering then give up the point).
        /// </summary>
        private static bool Step(Creature c, Vector3 to, float distance, float stopShort = 0f)
        {
            // Frozen, Electrocuted, Crushed or Condemned creatures stay put; Crippled ones move at half speed.
            if (!CanMove(c))
                return false;
            bool arrived = StepRaw(c, to, distance * MoveFactor(c), stopShort, null, out bool blocked);
            return arrived || blocked;
        }

        /// <summary>A height correction from a client (<see cref="CorrectHeights"/>) up to this far off the grid's floor is kept.</summary>
        private const float MaxHeightOffset = 1.5f;

        /// <summary>
        /// One straight move of at most <paramref name="distance"/> metres (speed factors already applied). Returns true once
        /// within <paramref name="stopShort"/>; <paramref name="blocked"/> when the ground ahead can't be walked onto.
        /// The height: for cavern creatures with navigation (<see cref="NavMode"/>) the floor the grid gives for the step
        /// (cave rock and outpost ruin floors, which the cave-only floor search below never saw; a client's height correction
        /// is kept as an offset); else as before 6.61 — the cave floor of the client's cave shapes for cavern creatures, the
        /// generated ground on the surface (where the grid only refuses cliffs). <paramref name="waypoint"/>: following a
        /// found path, a step the grid refuses (rounding between the path's columns and this step's) is taken anyway, its
        /// height eased towards the waypoint's.
        /// </summary>
        private static bool StepRaw(Creature c, Vector3 to, float distance, float stopShort, Vector3? waypoint, out bool blocked)
        {
            blocked = false;
            Vector3 flat = new(to.X - c.Position.X, 0f, to.Z - c.Position.Z);
            float length = flat.Length();
            if (length <= stopShort + 0.05f)
                return true;
            float move = MathF.Min(distance, length - stopShort);
            Vector3 next = c.Position + flat / length * move;
            Pathing.Probe probe = Pathing.Probe.Unknown;
            float here = 0f, there = 0f;
            if (NavMode(c) is Pathing.Mode mode)
                probe = Pathing.Step(c.Zone, mode, c.Position, next, out here, out there);
            if (probe == Pathing.Probe.None)
            {
                if (waypoint is not Vector3 w)
                {
                    blocked = true;
                    return false;
                }
                next.Y = c.Position.Y + (w.Y - c.Position.Y) * MathF.Min(1f, move / length);
            }
            else if (probe == Pathing.Probe.Found && (c.Cavern >= 0 || c.Story))
            {
                // Cavern creatures, and story creatures on their site's grid (player floors, stairs, dug holes; L133).
                float offset = c.Position.Y - here;
                next.Y = there + (MathF.Abs(offset) <= MaxHeightOffset ? offset : 0f);
            }
            else if (c.Cavern >= 0)
            {
                // Cavern creatures walk the cave floor (the client's own cave shapes, of their landscape); a wall or drop
                // stops them.
                if (Caves.FloorNear(next with { Y = c.Position.Y }, 3f, c.Zone) is not Vector3 floor)
                {
                    blocked = true;
                    return false;
                }
                next.Y = floor.Y;
            }
            else if (c.Deep)
                // A story creature on a cave build site: the cave floor when there is one near its height, else it keeps
                // its height (a built floor; the client's CorrectNpcHeights reports fix the rest). Never the surface.
                next.Y = Caves.FloorNear(next with { Y = c.Position.Y }, 3f, c.Zone) is Vector3 caveFloor ? caveFloor.Y : c.Position.Y;
            else
                next.Y = TerrainHeights.HeightAt(next.X, next.Z, c.Zone) ?? c.Position.Y;
            c.Position = next;
            c.Yaw = MathF.Atan2(flat.X, flat.Z);
            c.Moved = true;
            return length - stopShort <= distance;
        }

        /// <summary>
        /// A player hurt a creature that wasn't fighting: it turns on them (or bolts, if harmless). Not on Combat Tactics
        /// "Do Nothing", not a Target Dummy (it only stands and swings), not an ally (allies fight for players, P4223);
        /// a neutral does (it fights only when provoked, wiki "Creature Prop"). Call inside the lock; true when it
        /// started a fight.
        /// </summary>
        private static bool Provoked(Creature c, Player attacker)
        {
            if (c.State is State.Chase or State.Flee || c.Tactics == TacticsNothing || c.Kind.Style == Behaviour.Dummy
                || c.Faction == FactionAlly)
                return false;
            c.State = c.Kind.Damage > 0 ? State.Chase : State.Flee;
            c.Target = attacker;
            c.Foe = null;
            c.Anchor = AnchorOf(c);
            return true;
        }

        /// <summary>An undamaged creature that notices a player picks its target at random within this distance (P3651).</summary>
        private const float RandomTargetRange = 40f;

        /// <summary>
        /// Counts a player's damage and keeps the creature on the highest damage dealer (26 Apr 2016, P3651: creatures
        /// go for whoever deals the most damage, which replaces their first pick once they are hurt; P3652: they still
        /// switch when the highest changes, never between targets otherwise). Call inside the lock.
        /// </summary>
        private static void NoteDamage(Creature c, Player attacker, uint amount)
        {
            if (attacker == null || amount == 0)
                return;
            c.Threat[attacker] = c.Threat.GetValueOrDefault(attacker) + amount;
            if (c.State == State.Chase && c.Tactics != TacticsNothing && c.Faction != FactionAlly)
                c.Target = c.Threat.MaxBy(k => k.Value).Key;
        }

        /// <summary>Where a fight starting now is leashed to: the spot a scripted walk stopped at, else home.</summary>
        private static Vector3 AnchorOf(Creature c) => c.WalkTo != null ? c.Position : c.Home;

        /// <summary>
        /// An idle creature looks for a fight (Combat Tactics "Do Nothing" never does): enemies the nearest living
        /// player within <see cref="AggroRange"/> (not one inside a graveyard's buffer zone, Graveyards.InSafeZone), story
        /// enemies / allies also the nearest creature of the other side; the nearer of the two wins. A player target is
        /// then picked as P3651 says. True when it engaged.
        /// </summary>
        private static bool Engage(Creature c, List<Player> players, DateTime now)
        {
            if (c.Tactics == TacticsNothing)
                return false;
            Player near = c.Faction != FactionEnemy ? null
                : players.Where(p => p.ZoneId == c.Zone && !Health.IsDead(p) && !Health.Unnoticed(p) && Dist(c, p.Position) <= AggroRange
                        && !Graveyards.InSafeZone(p.ZoneId, p.Position))
                    .OrderBy(p => Dist(c, p.Position)).FirstOrDefault(p => Sees(c, p.Position));
            Creature foe = null;
            if (c.Story && c.Kind.Damage > 0 && c.Faction != FactionNeutral && now >= c.NextFoeScan)
            {
                c.NextFoeScan = now + FoeScanInterval;
                foe = NearestFoe(c, AggroRange);
            }
            if (foe != null && (near == null || Dist(c, foe.Position) <= Dist(c, near.Position)))
            {
                lock (sync)
                {
                    c.State = State.Chase;
                    c.Foe = foe;
                    c.Target = null;
                    c.Anchor = AnchorOf(c);
                }
                StoryTools.CreatureCombat(c.Guid, true);
                return true;
            }
            if (near == null || !(c.Kind.Damage > 0 || Dist(c, near.Position) <= SkittishRange))
                return false;
            c.State = c.Kind.Damage > 0 ? State.Chase : State.Flee;
            // Undamaged: a random target within 40 m (26 Apr 2016, P3651); a skittish creature flees
            // from the one that startled it.
            if (c.State == State.Chase)
            {
                var pool = players.Where(p => p.ZoneId == c.Zone && !Health.IsDead(p) && !Health.Unnoticed(p)
                    && Dist(c, p.Position) <= RandomTargetRange).ToList();
                near = pool.Count > 0 ? pool[random.Next(pool.Count)] : near;
                c.Anchor = AnchorOf(c);
            }
            c.Target = near;
            if (c.Story && c.State == State.Chase)
                StoryTools.CreatureCombat(c.Guid, true);
            return true;
        }

        /// <summary>
        /// The fight is over (target gone, leash, out of reach): back to Idle (<paramref name="toIdle"/>, or when a
        /// scripted walk was interrupted: the walk goes on), else home to heal (Return). The spawner's "exits combat"
        /// Links run.
        /// </summary>
        private static void EndCombat(Creature c, bool toIdle)
        {
            bool was;
            lock (sync)
            {
                was = c.State == State.Chase;
                c.State = toIdle || c.WalkTo != null ? State.Idle : State.Return;
                c.Target = null;
                c.Foe = null;
                c.Anchor = null;
                c.Threat.Clear();
            }
            if (c.Story && was)
                StoryTools.CreatureCombat(c.Guid, false);
        }

        /// <summary>
        /// The Target Dummy (TASKS 6.28; P5275 / P5433 / P5445): stands where it was placed and every few seconds swings
        /// (AnimationSelection "Attack", ours: 4-8 s), hurting nobody; it never moves, never targets anyone, and no other
        /// creature attacks it (<see cref="Hostile"/>). Players can hit and kill it; left alone for
        /// <see cref="DummyMend"/> it mends to full (ours: it has no Return home to heal on).
        /// </summary>
        private static void ThinkDummy(Creature c, DateTime now)
        {
            if (c.Health < c.Kind.MaxHealth && now - c.LastHurt >= DummyMend)
            {
                lock (sync)
                    c.Health = c.Kind.MaxHealth;
                SendHitpoints(c, 0);
            }
            if (now < c.NextSwing)
                return;
            c.NextSwing = now.AddSeconds(4 + random.NextDouble() * 4);
            if (CanAct(c))
                PlayNpcSwing(c, c.Position + new Vector3(MathF.Sin(c.Yaw), 0f, MathF.Cos(c.Yaw)));
        }

        /// <summary>Can it attack (Burn, Freeze, Electrocute, Crush stop it, except on <see cref="IgnoresControl"/>)?</summary>
        private static bool CanAct(Creature c) => IgnoresControl(c) || Combat.Statuses.CanAct(c.Guid);

        /// <summary>Can it move (Freeze, Electrocute, Crush, Condemn stop it, except on <see cref="IgnoresControl"/>)?</summary>
        private static bool CanMove(Creature c) => IgnoresControl(c) || Combat.Statuses.CanMove(c.Guid);

        /// <summary>Its speed factor (Cripple halves it, except on <see cref="IgnoresControl"/>).</summary>
        private static float MoveFactor(Creature c) => IgnoresControl(c) ? 1f : Combat.Statuses.Speed(c.Guid);
    }
}
