// WeaponCombat.ChargedAttacks.cs: part of the partial class WeaponCombat (main file: WeaponCombat.cs).
//
// Charged attacks: the client's charged kind and charge times, which cast ids charge or block, the charge from the cast
// to FinishChargedCast or CancelCast, and charges nobody let go of.

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class WeaponCombat
    {
        // ---- Charged attacks ---------------------------------------------------------------------------------------

        /// <summary>The client's charged ability kind (FUN_142d71800 sets the charging state for it).</summary>
        public const uint ChargedKind = 0xF7150354;
        /// <summary>Hold this long for a full charge; the client won't release sooner than the minimum.</summary>
        public const float MaxChargeSeconds = 1.2f, MinChargeSeconds = 0.15f;

        private sealed record Charging(AbilityCastAttempt Attempt, ItemDefinitionManager.ItemDefinition Weapon, uint Damage,
            DateTime Start, WeaponAttacks.Animation? Animation, Vector3 Facing, float FullCharge);

        /// <summary>The attack a cast id runs with this weapon (Basic, Power or Special), or null.</summary>
        private static Attack AttackOf(ItemDefinitionManager.ItemDefinition weapon, uint ability)
        {
            Kit kit = KitOf(weapon);
            if (kit == null)
                return null;
            return AttackFor(kit, WeaponAttacks.KindOf(ability));
        }

        /// <summary>Seconds to a full charge for this attack (its own, e.g. Tidal Burst's longer charge, else the default).</summary>
        private static float FullChargeOf(Attack a) => a?.ChargeSeconds > 0 ? a.ChargeSeconds : MaxChargeSeconds;

        /// <summary>Is this cast id a charged attack of this weapon?</summary>
        public static bool IsCharged(ItemDefinitionManager.ItemDefinition weapon, uint ability)
            => AttackOf(weapon, ability)?.Charged == true;

        /// <summary>
        /// Is this cast id a blocking stance of this weapon (<see cref="Shape.Block"/>: Molten Rebuke, Corrupting Revenge)?
        /// Such a cast hits nothing when it is used; <see cref="Use"/> returns false for it, which is not a miss.
        /// </summary>
        public static bool IsBlock(ItemDefinitionManager.ItemDefinition weapon, uint ability)
            => AttackOf(weapon, ability)?.Shape == Shape.Block;

        /// <summary>
        /// A charged attack's cast: remembered until FinishChargedCast (or CancelCast); others see the wind-up. False
        /// when the cast isn't a charged attack (it runs at once).
        /// </summary>
        public static bool BeginCharge(Player p, AbilityCastAttempt attempt, ItemDefinitionManager.ItemDefinition weapon, uint damage,
            WeaponAttacks.Animation? animation, Vector3 facing)
        {
            if (!IsCharged(weapon, attempt.AbilityId) || Health.IsDead(p))
                return false;
            Charging old;
            lock (sync)
            {
                charging.Remove(p, out old);
                charging[p] = new Charging(attempt, weapon, damage, GameClock.UtcNow, animation, facing,
                    FullChargeOf(AttackOf(weapon, attempt.AbilityId)));
            }
            if (old != null)
                Abilities.AnswerCharged(p, old.Attempt, 0);
            if (animation is { } a)
                Emotes.ShowWeaponAttack(p, a.Enter, 0, 0, facing);
            log.Debug($"{p.CharacterName} charging {attempt.AbilityId}.");
            return true;
        }

        /// <summary>The charge was let go: the attack runs (charge share of the damage), then the cast is answered.</summary>
        public static void FinishCharge(Player p, AbilityFinishChargedCast finish)
        {
            Charging c;
            lock (sync)
            {
                if (!charging.TryGetValue(p, out c) || (finish != null && !finish.Names(c.Attempt.AbilityId)))
                    return;
                charging.Remove(p);
            }
            double held = (GameClock.UtcNow - c.Start).TotalSeconds;
            float fraction = (float)Math.Clamp(held / c.FullCharge, 0, 1);
            bool full = held >= c.FullCharge * 0.95;
            uint damage = (uint)Math.Round(c.Damage * (0.6 + 0.4 * fraction));
            AbilityCastAttempt a = c.Attempt;
            // Aimed where the player looks when letting go (FinishChargedCast carries the camera ray), else at the press.
            var ray = finish?.Aim ?? a.AimRay(p.Position);
            bool hit = Use(p, ray, new Vector3(a.TargetX, a.TargetY, a.TargetZ), c.Weapon, a.AbilityId, damage, full);
            uint release = c.Animation?.Release ?? 0;
            if (release != 0)
                Emotes.ShowWeaponAttack(p, release, 0, 0, c.Facing);
            Abilities.AnswerCharged(p, a, release != 0 ? release : c.Animation?.Enter ?? 0);
            log.Info($"{p.CharacterName} released {a.AbilityId} after {held:0.00} s ({(full ? "full" : $"{fraction:P0}")}): {(hit ? "hit" : "missed")}.");
        }

        /// <summary>The player gave the charge up: nothing happens, the cast is closed.</summary>
        public static void CancelCharge(Player p)
        {
            Charging c;
            lock (sync)
                if (!charging.Remove(p, out c))
                    return;
            Abilities.AnswerCharged(p, c.Attempt, 0);
        }

        /// <summary>A charge nobody let go of (lost packet, disconnect): released after the full charge plus 5 s.</summary>
        private static void ExpireCharges(DateTime now)
        {
            List<Player> stale;
            lock (sync)
                stale = charging.Where(c => (now - c.Value.Start).TotalSeconds > c.Value.FullCharge + 5).Select(c => c.Key).ToList();
            foreach (Player p in stale)
                if (p.Disconnected)
                    lock (sync) charging.Remove(p);
                else
                    FinishCharge(p, null);
        }
    }
}
