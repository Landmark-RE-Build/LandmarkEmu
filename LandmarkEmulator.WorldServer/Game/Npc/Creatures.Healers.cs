// Creatures.Healers.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// Creature healers: who counts as the same side, the heal between attacks, and which spawner names are healers.

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        // ---- Healers (TASKS 6.21) ---------------------------------------------------------------------------------------
        // P4696 (26 Apr 2016): healers with nobody to heal chase enemies who leave their range instead of standing
        // still [P]: live had creature healers that healed and, between heals, attacked. Which
        // creatures: the 0.695 prop dump's radiance minions whose names are healer roles — 2465 / 2777 Scalewind Shaman,
        // 2521 / 2817 Ebonguard Priestess, 2606 / 2850 Stoneskin Riftmender ("landmark_v2: spawner: …: minion: scalewind
        // shaman: radiance"; the wiki "Affinity" page: Radiance is the "healer/support" archetype) [I: the role is read from
        // the name; live's NPC ability sets were server data, OPEN-LEADS L19 / L120]. The heal: <see cref="HealShare"/> of
        // the patient's life, every <see cref="HealInterval"/>, to the most hurt creature of its side within
        // <see cref="HealRange"/> (itself included) below <see cref="HealBelow"/> of its life — all numbers ours. Visuals:
        // composite 12572 PFX_Combat_Radiance_Heal_Release_01 on the healer, 12571 PFX_Combat_Radiance_Heal_Impact_01 on
        // the patient [P that they exist, ActorCompositeEffectDefinitions; I that live's NPC heal used them]. Its attack is
        // a radiance bolt: 11574 PFX_Combat_Radiance_Wand_Ability01_Release / 11649 PFX_Combat_Misc_Impact_Radiance_NonDirectional
        // (ours, the radiance wand's).

        private const uint HealRelease = 12572, HealImpact = 12571, HealerBoltRelease = 11574, HealerBoltImpact = 11649;

        /// <summary>
        /// The healer's radiance bolt in flight: ProjectileDefinitions row 112 (model Radiant_01_Small, trail 11662
        /// PFX_Combat_Radiance_Wand_Ability01_Projectile_03, collision 11649 = <see cref="HealerBoltImpact"/>, 120 m/s,
        /// bone R_Weapon) — the same Radiance Wand Ability01 family as <see cref="HealerBoltRelease"/> [P: matched by both
        /// effects]. Visual only: at 120 m/s it arrives within a frame or two of the hit.
        /// </summary>
        private const uint HealerBoltProjectile = 112;
        private const float HealerBoltSpeed = 120f;
        private const float HealRange = 15f, HealBelow = 0.75f, HealShare = 0.15f;

        /// <summary>Is <paramref name="x"/> on healer <paramref name="c"/>'s side? World / cavern creatures: every other
        /// world creature of the same cavern (or the surface); story creatures: the same faction.</summary>
        private static bool SameSide(Creature c, Creature x)
            => x.State != State.Dead && x.Zone == c.Zone && x.Kind.Style is not (Behaviour.Dummy or Behaviour.Exploder)
               && (c.Story ? x.Story && x.Faction == c.Faction : !x.Story && x.Cavern == c.Cavern);

        /// <summary>
        /// A healer's heal, if it is due and someone of its side (itself included) is hurt enough: the patient gains
        /// <see cref="HealShare"/> of its life (UpdateHitpoints to its viewers), the heal plays, and the healer's next
        /// attack waits an attack interval. True when it healed (the step is spent).
        /// </summary>
        private static bool TryHeal(Creature c, DateTime now)
        {
            if (now < c.NextHeal || !CanAct(c))
                return false;
            Creature patient;
            lock (sync)
                patient = Nearby(c.Zone, c.Position, HealRange).Where(x => x == c || SameSide(c, x))
                    .Where(x => x.Health < x.Kind.MaxHealth * HealBelow && MathF.Abs(x.Position.Y - c.Position.Y) <= HealRange)
                    .OrderBy(x => (float)x.Health / Math.Max(1u, x.Kind.MaxHealth)).FirstOrDefault();
            if (patient == null)
                return false;
            uint amount = (uint)Math.Ceiling(patient.Kind.MaxHealth * HealShare);
            lock (sync)
            {
                if (patient.State == State.Dead)
                    return false;
                patient.Health = Math.Min(patient.Kind.MaxHealth, patient.Health + amount);
            }
            c.NextHeal = now + HealInterval;
            c.NextAttack = now + AttackInterval;
            PlayNpcSwing(c, patient.Position);
            List<Player> viewers = ViewersOf(c);
            HitEffects.PlayOn(c.Guid, HealRelease, viewers);
            HitEffects.PlayOn(patient.Guid, HealImpact, viewers);
            SendHitpoints(patient, 0);
            return true;
        }

        /// <summary>A healer by its creature's name (see the notes above): Shaman, Priestess, Riftmender.</summary>
        private static bool IsHealerName(string name)
            => name.Contains("Shaman", StringComparison.OrdinalIgnoreCase) || name.Contains("Priestess", StringComparison.OrdinalIgnoreCase)
               || name.Contains("Riftmender", StringComparison.OrdinalIgnoreCase);
    }
}
