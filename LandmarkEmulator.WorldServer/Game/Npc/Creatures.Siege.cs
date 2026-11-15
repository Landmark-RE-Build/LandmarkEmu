// Creatures.Siege.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// The Highfall Catapult: its placed heading and field of fire, the think step that lobs rocks at distant targets, and
// where a rock lands.

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        // ---- Highfall Catapult (TASKS 3.13) -----------------------------------------------------------------------------
        // 7 Jun 2016 (P5728): the catapult faces one way and only hits distant enemies, never close ones [P]. Wiki
        // "Highfall Catapult": Elite, Fire Essence affinity, throws burning rocks in a straight line at a target about
        // 60 blocks away, and they hurt and knock down players in an area where they land [P]. Client data
        // (audit-outposts-695.md fact 5) [P]: prop 2941 (the only catapult prop), model
        // Char_WarMachine_Catapult_Fantasy01 on WarMachineAnimationNetwork.mrn, whose messages are only Activate_01,
        // Ouch and Death (no walk, no turn, no "Attack": strings of the .mrn); composites 12825
        // PFX_Combat_Fire_Catapult_Release_01 and 12826 PFX_Combat_Fire_Catapult_Explosion_Impact_01.
        //
        // So it never moves and never turns: its heading is the placed prop's rotation (PlacedHeading). It shoots only at
        // players (and, for story factions, creatures of the other side) inside a cone in front of it between
        // SiegeMinRange and SiegeMaxRange; the rock flies in a straight line to the point it aimed at (it does not home)
        // and on landing hurts and knocks down (Crush, as the Proximity Mine's "knocking them down") everyone of the
        // other side within SiegeBlastRadius. A "block" is one 0.4 m voxel (docs/terrain.md), so 60 blocks ≈ 24 m [I].
        // Cone, ranges, interval, flight speed, radius, health and damage are ours (OPEN-LEADS L119).

        private const float SiegeMinRange = 10f, SiegeMaxRange = 28f, SiegeHalfAngle = 30f, SiegeMaxHeight = 15f;
        private const float SiegeBlastRadius = 4f, SiegeRockSpeed = 16f;

        /// <summary>
        /// ProjectileDefinitions row of the catapult's rock: 41 FX_Projectiles_Rocks_CatapultRock_Firey, leaving from the
        /// Projectile1 bone [P row]. Sent with <see cref="SiegeRockSpeed"/> as the velocity (the row's own 75 m/s would
        /// arrive long before the server lands it) [I].
        /// </summary>
        private const uint CatapultRockProjectile = 41;
        private const uint CatapultRelease = 12825, CatapultImpact = 12826;
        /// <summary>
        /// AnimationSelection 272 "Activate_01" (the first of the five rows with that MESSAGE: 272, 283, 346, 404, 410): the
        /// war machine network's fire animation [P that the network takes the message; I that any row with it plays it].
        /// </summary>
        private const uint AnimActivate = 272;
        public const uint HighfallCatapultProp = 2941;

        /// <summary>
        /// The heading of the placed prop a story creature stands on (its spawner, within 2 m of its home): the prop's
        /// rotation quaternion turns +Z (the creatures' forward, as <see cref="MovementBody"/> writes yaw) into its facing.
        /// Null when no such prop is found.
        /// </summary>
        private static float? PlacedHeading(Creature c, uint propId)
        {
            var spot = Props.PlacedOf(c.Zone, new HashSet<uint> { propId })
                .Where(p => Geometry.Flat(p.Position, c.Home) <= 2f).OrderBy(p => Geometry.Flat(p.Position, c.Home)).Select(p => p.Guid).FirstOrDefault();
            return spot == 0 || Props.Find(spot) is not { } prop ? null : HeadingOf(prop.Spawn.Rotation);
        }

        /// <summary>
        /// The heading (yaw about +Y, radians, as <see cref="MovementBody"/> writes it) a placed prop's rotation gives a
        /// creature: the quaternion turns +Z, the creatures' forward, into the facing. Null for a zero / straight-up turn.
        /// </summary>
        public static float? HeadingOf(Vector4 rotation)
        {
            var q = new Quaternion(rotation.X, rotation.Y, rotation.Z, rotation.W);
            if (q.LengthSquared() < 1e-6f)
                return null;
            Vector3 forward = Vector3.Transform(Vector3.UnitZ, Quaternion.Normalize(q));
            return new Vector2(forward.X, forward.Z).LengthSquared() < 1e-6f ? null : MathF.Atan2(forward.X, forward.Z);
        }

        /// <summary>A point a little ahead of a creature along its heading (what a siege engine "faces" when it plays an animation).</summary>
        private static Vector3 Ahead(Creature c) => c.Position + new Vector3(MathF.Sin(c.Yaw), 0f, MathF.Cos(c.Yaw)) * 5f;

        /// <summary>Is a point inside a siege engine's field of fire (cone in front, between the ranges, not far above / below)?</summary>
        private static bool InFieldOfFire(Creature c, Vector3 p)
        {
            Vector3 to = new(p.X - c.Position.X, 0f, p.Z - c.Position.Z);
            float d = to.Length();
            if (d < SiegeMinRange || d > SiegeMaxRange || MathF.Abs(p.Y - c.Position.Y) > SiegeMaxHeight)
                return false;
            Vector3 forward = new(MathF.Sin(c.Yaw), 0f, MathF.Cos(c.Yaw));
            return Vector3.Dot(to / d, forward) >= MathF.Cos(SiegeHalfAngle * MathF.PI / 180f);
        }

        /// <summary>
        /// One AI step of a siege engine (Idle or Chase; see the notes above). It takes its heading once, lands a rock in
        /// flight when due, keeps its current target while that is still in its field of fire (else the highest damage
        /// dealer there, P3651, else the nearest), fires every <see cref="SiegeInterval"/>, and calms down
        /// <see cref="SiegeCalm"/> after it last had a target or was hurt. Nothing moves, so no movement packets are sent
        /// except the one that turns it to its heading.
        /// </summary>
        private static void ThinkSiege(Creature c, List<Player> players, DateTime now)
        {
            if (c.HomeYaw == null)
            {
                // First step: face the way the builder placed it (once).
                float yaw = PlacedHeading(c, HighfallCatapultProp) ?? c.Yaw;
                c.HomeYaw = yaw;
                if (MathF.Abs(yaw - c.Yaw) > 0.01f)
                {
                    c.Yaw = yaw;
                    c.Velocity = Vector3.Zero;
                    SendMovement(c);
                }
                c.NextAttack = now;
            }
            if (c.ShotLandsAt != default && now >= c.ShotLandsAt)
                LandRock(c);
            if (c.Tactics == TacticsNothing)
                return;
            // Its target: kept while still valid; else the highest damage dealer in its field (P3651), else the nearest
            // player or (story) creature of the other side there.
            bool PlayerOk(Player p) => p != null && players.Contains(p) && p.ZoneId == c.Zone && !Health.IsDead(p)
                && !Health.Unnoticed(p) && MayFight(c, p) && InFieldOfFire(c, p.Position);
            Player t = PlayerOk(c.Target) ? c.Target : null;
            Creature f = t == null && c.Foe != null && Hostile(c, c.Foe) && InFieldOfFire(c, c.Foe.Position) ? c.Foe : null;
            if (t == null && f == null)
            {
                lock (sync)
                    t = c.Threat.Where(k => PlayerOk(k.Key)).OrderByDescending(k => k.Value).Select(k => k.Key).FirstOrDefault();
                t ??= c.Faction == FactionEnemy || c.Faction == FactionNeutral
                    ? players.Where(PlayerOk).OrderBy(p => Geometry.Flat(p.Position, c.Position)).FirstOrDefault() : null;
                if (t == null && c.Story && c.Faction != FactionNeutral)
                    lock (sync)
                        f = Nearby(c.Zone, c.Position, SiegeMaxRange).Where(x => Hostile(c, x) && InFieldOfFire(c, x.Position))
                            .OrderBy(x => Geometry.Flat(x.Position, c.Position)).FirstOrDefault();
            }
            bool engaged = false;
            lock (sync)
            {
                c.Target = t;
                c.Foe = f;
                if ((t != null || f != null) && c.State != State.Chase)
                {
                    c.State = State.Chase;
                    c.Anchor = c.Home;
                    engaged = true;
                }
                if (t != null || f != null)
                    c.BusyUntil = now + SiegeCalm;
            }
            if (engaged && c.Story)
                StoryTools.CreatureCombat(c.Guid, true);
            if (t == null && f == null)
            {
                // Nobody in its field: it calms down once a while has passed since its last target or hit (a close attacker
                // it can't shoot keeps it "in combat" only while it keeps hitting).
                if (c.State == State.Chase && now >= c.BusyUntil && now - c.LastHurt >= SiegeCalm)
                    EndCombat(c, toIdle: true);
                return;
            }
            if (now < c.NextAttack || c.ShotLandsAt != default || !CanAct(c))
                return;
            // Fire: the throw animation and release on the catapult, the rock lands where the target stood.
            Vector3 aim = t != null ? t.Position : f.Position;
            c.NextAttack = now + SiegeInterval;
            c.ShotAt = aim;
            c.ShotLandsAt = now + TimeSpan.FromSeconds(Geometry.Flat(aim, c.Position) / SiegeRockSpeed);
            PlayAnim(c, AnimActivate, Ahead(c));
            List<Player> viewers = ViewersOf(c);
            HitEffects.PlayOn(c.Guid, CatapultRelease, viewers);
            // The rock in flight (the client starts it at the catapult's Projectile1 bone when the catapult is full there).
            Vector3 from = c.Position + new Vector3(0f, 3f, 0f), to = aim + new Vector3(0f, 0.5f, 0f);
            c.ShotProjectile = Projectiles.NewId();
            Projectiles.Create(viewers, c.ShotProjectile, CatapultRockProjectile, from, to - from, c.Guid, to, t?.PlayerGuid ?? 0,
                speed: Vector3.Distance(from, to) / Math.Max(0.1f, Geometry.Flat(aim, c.Position) / SiegeRockSpeed));
        }

        /// <summary>
        /// A siege rock lands at <see cref="Creature.ShotAt"/>: the impact plays there, and every player (unless the engine
        /// is an ally) and every creature of the other side within <see cref="SiegeBlastRadius"/> takes its damage and is
        /// knocked down (Crush).
        /// </summary>
        private static void LandRock(Creature c)
        {
            Vector3 at = c.ShotAt;
            c.ShotLandsAt = default;
            List<Player> viewers = ViewersOf(c);
            if (c.ShotProjectile != 0)
            {
                Projectiles.Delete(viewers, c.ShotProjectile, at, true, 0);
                c.ShotProjectile = 0;
            }
            HitEffects.PlayAt(at, CatapultImpact, viewers);
            if (c.Faction != FactionAlly)
                foreach (Player p in PlayerManager.Snapshot().Where(p => p.ZoneId == c.Zone && !Health.IsDead(p)
                             && Vector3.Distance(p.Position, at) <= SiegeBlastRadius))
                {
                    HurtPlayer(c, p, c.Kind.Damage);
                    if (!Health.IsDead(p))
                        Combat.Statuses.Apply(p.PlayerGuid, Combat.Status.Crush, null, viewers: viewers);
                }
            if (!c.Story)
                return;
            List<Creature> caught;
            lock (sync)
                caught = Nearby(c.Zone, at, SiegeBlastRadius)
                    .Where(x => Hostile(c, x) && MathF.Abs(x.Position.Y - at.Y) <= SiegeBlastRadius).ToList();
            foreach (Creature x in caught)
            {
                HurtCreature(c, x, c.Kind.Damage);
                if (Alive(x))
                    Combat.Statuses.Apply(x.Guid, Combat.Status.Crush, null, viewers: ViewersOf(x));
            }
        }
    }
}
