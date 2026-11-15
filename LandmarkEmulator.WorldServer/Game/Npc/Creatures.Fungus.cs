// Creatures.Fungus.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// Exploders (Fiery Fungus and the Proximity Mines): the think step that inflates and goes off, arming the fuse, and the
// fungus that died nearby.

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        /// <summary>
        /// A Fiery Fungus or a Proximity Mine (<see cref="Behaviour.Exploder"/>): still until something it would go off for
        /// comes within <see cref="FuseRange"/>; then it arms — fungus: <see cref="FungusExplosion"/> (buildup for
        /// <see cref="FuseTime"/> then boom, plus WeaponIdle 1 for mesh swell); mine: warning — and after the fuse
        /// detonates: everyone in <see cref="BlastRadius"/> it would hurt takes its damage (a mine also knocks them down:
        /// Crush), it drops its loot for the player who set it off (fungi only) and is gone a moment later. A hit arms
        /// the same way (<see cref="Hit"/>).
        ///
        /// Factions (story fungi and mines: "the same faction and respawn settings as other non-pathing creatures like
        /// fiery fungi", P5269; P4223 for what each faction does): world fungi and Enemy ones go off for players and for
        /// ally creatures, Ally ones for enemy creatures only and never hurt players, Neutral ones for nobody (they still
        /// go off when hit, and that blast hurts players). Combat Tactics "Do Nothing" makes one decoration (never goes
        /// off by itself). A story one that went off is a death for its spawner ("dies" Links, its respawn time), the
        /// player who set it off as the triggering player.
        /// </summary>
        private static void ThinkFungus(Creature c, List<Player> players, DateTime now)
        {
            if (c.FuseAt == default)
            {
                if (c.Tactics == TacticsNothing)
                    return;
                Player near = c.Faction != FactionEnemy ? null
                    : players.FirstOrDefault(p => p.ZoneId == c.Zone && !Health.IsDead(p) && Dist(c, p.Position) <= FuseRange);
                Vector3 at;
                if (near != null)
                    at = near.Position;
                else if (NearestFoe(c, FuseRange) is Creature foe)
                    at = foe.Position;
                else
                {
                    // Start Stand_Break → AttackIdle before the fuse so swell is on when 10918 / damage fire.
                    if (!c.Kind.Mine && !c.FungusAgro && c.Faction == FactionEnemy)
                    {
                        Player swell = players.FirstOrDefault(p =>
                            p.ZoneId == c.Zone && !Health.IsDead(p) && Dist(c, p.Position) <= FungusSwellRange);
                        if (swell != null)
                        {
                            c.FungusAgro = true;
                            foreach (Player s in ViewersOf(c))
                                if (!s.FullNpcs.ContainsKey(c.Guid))
                                    SendFull(s, c.Guid);
                            PlayFungusInflate(c, swell.Position);
                        }
                    }
                    return;
                }
                c.Target = near;
                ArmExploder(c, near, at, now);
                return;
            }
            if (now < c.FuseAt)
                return;
            c.FuseAt = default;
            // A Combat Node's "Grow-splode Dud" (Combat.CreatureAbilities.Role.Fizzle): it goes off, but harms nobody [I].
            bool dud = c.Dud;
            c.Dud = false;
            List<Player> viewers = ViewersOf(c);
            // Mines: blast composite here. Fungus mesh Explode/Dud was started at arm (with 10918); damage/loot only here.
            if (c.Kind.Mine)
                HitEffects.PlayOn(c.Guid, MineExplosion, viewers);
            if (c.Faction != FactionAlly && !dud)
                foreach (Player p in players.Where(p => p.ZoneId == c.Zone && !Health.IsDead(p) && Dist(c, p.Position) <= BlastRadius))
                {
                    if (!c.Kind.Mine)
                        HitEffects.PlayOn(p.PlayerGuid, FungusImpact, viewers);
                    HurtPlayer(c, p, c.Kind.Damage);
                    if (c.Kind.Mine && !Health.IsDead(p))
                        Combat.Statuses.Apply(p.PlayerGuid, Combat.Status.Crush, null, viewers: viewers);
                }
            // A story fungus / mine on a site in Play Mode damages its terrain (2.15) when its spawner allows it.
            if (c.Story && c.DamagesTerrain && !dud)
                VoxelDestruction.CreatureBlast(c.Zone, c.Position);
            if (c.Story && !dud)
            {
                // Creatures of the other side caught in the blast (6.20): hurt as by any creature, no killer.
                List<Creature> caught;
                lock (sync)
                    caught = Nearby(c.Zone, c.Position, BlastRadius)
                        .Where(x => Hostile(c, x) && MathF.Abs(x.Position.Y - c.Position.Y) <= BlastRadius).ToList();
                foreach (Creature x in caught)
                {
                    HurtCreature(c, x, c.Kind.Damage, c.Kind.Mine ? 0 : FungusImpact);
                    if (c.Kind.Mine && Alive(x))
                        Combat.Statuses.Apply(x.Guid, Combat.Status.Crush, null, viewers: ViewersOf(x));
                }
            }
            Player trigger = c.Target;
            if (!c.Kind.Mine)
                FungusDiedNear(c, viewers);
            lock (sync)
            {
                c.State = State.Dead;
                c.Target = null;
                c.RespawnAt = now + RespawnDelay(c);
                c.RemoveAt = now + BlastLinger;
            }
            bool byPlayer = trigger != null && players.Contains(trigger);
            // The blast's destroyed-terrain loot (P4533) is the one drop of the 0.695 era no player earned: it spawns
            // ownerless for everyone near, and the first to reach it takes it (LootPinatas.SpawnOwnerless; the rule is
            // inferred from the client and patch notes, trace/0695/agent-loot-rule.md, OPEN-LEADS L141).
            if (byPlayer && !c.Kind.Mine && !c.StrengthChanged)
                LootPinatas.SpawnOwnerless(viewers, c.Position + new Vector3(0f, 0.5f, 0f), ExplodeLoot(c, trigger));
            if (c.Story)
                StoryTools.CreatureDied(c.Guid, byPlayer ? trigger : null);
            log.Debug($"A {c.Kind.Name} exploded at {c.Position}.");
        }

        /// <summary>
        /// Lights an exploder's fuse and starts its arming visuals. Fiery Fungus: <see cref="FungusExplosion"/> (or
        /// <see cref="FungusDud"/>) for particles, plus MESSAGE Release (<see cref="AnimFungusExplode"/> /
        /// <see cref="AnimFungusDud"/>) at arm so Explode_01 / Dud_01 grow-then-pop runs during the fuse with 10918 —
        /// not after loot (FINDINGS.md). Approach pre-swell may already have started Agro; Release leaves Stand for
        /// Explode. Mines: warning only; blast on detonate.
        /// </summary>
        private static void ArmExploder(Creature c, Player trigger, Vector3 face, DateTime now)
        {
            bool dud = c.Dud;
            // Fuse before Full: SendFull → SendNpcAnimState must send Explode/Dud (not idle 353).
            c.FuseAt = now + (dud && !c.Kind.Mine ? DudFuseTime : FuseTime);
            if (trigger != null)
                c.Target = trigger;
            List<Player> viewers = ViewersOf(c);
            if (c.Kind.Mine)
                HitEffects.PlayOn(c.Guid, MineWarning, viewers);
            else
            {
                // Buildup particles (11188–11191, 11112) attach to FieryFungi bones (Top, B, D1, G, Spine05). On a
                // lightweight-only entity those bones are missing → glow/light only, no expanding cloud. Full data first.
                foreach (Player s in viewers)
                    if (!s.FullNpcs.ContainsKey(c.Guid))
                        SendFull(s, c.Guid);
                uint fx = dud ? FungusDud : FungusExplosion;
                HitEffects.PlayOn(c.Guid, fx, viewers);
                HitEffects.PlayAt(c.Position + new Vector3(0f, 0.8f, 0f), fx, viewers);
                PlayFungusBurst(c, face, dud);
                c.FungusAgro = true;
                // Full attach is async; re-assert Release after the network exists (live often doubles selections around Full).
                ulong guid = c.Guid;
                GameClock.Delay(300).ContinueWith(_ =>
                {
                    if (Find(guid) is not Creature still || still.FuseAt == default || still.State == State.Dead)
                        return;
                    PlaySelection(still, still.Dud ? AnimFungusDud : AnimFungusExplode);
                });
            }
        }

        /// <summary>
        /// A Fiery Fungus died (exploded or killed): "You Can Kill Those Things" counts for every living player near it.
        /// "Near" isn't given by any source: ours, the players who can see it.
        /// </summary>
        private static void FungusDiedNear(Creature c, List<Player> viewers)
        {
            foreach (Player p in viewers)
                if (!Health.IsDead(p))
                    Achievements.FungusDied(p);
        }
    }
}
