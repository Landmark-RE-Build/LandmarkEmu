// WeaponCombat.Dev.cs: part of the partial class WeaponCombat (main file: WeaponCombat.cs).
//
// Dev helpers: the fire and attack commands and the description of a player's channel and combat states.

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class WeaponCombat
    {
        /// <summary>Dev "fire": the held weapon's Basic (cast 760) or Power (761) attack straight ahead, as a cast would run it.</summary>
        public static bool DevFire(Player player, bool power)
            => Use(player, null, player.Position + Facing(player) * 20f, Abilities.HeldWeapon(player), power ? 761u : 760u, 50);

        /// <summary>Dev: the player's open weapon channel, or null.</summary>
        public static string DevChannel(Player p)
        {
            lock (sync)
                return channels.TryGetValue(p, out WeaponChannel c)
                    ? $"weapon channel {c.Cast.AbilityId}{(c.Block ? " (stance)" : "")} for {(GameClock.UtcNow - c.Started).TotalSeconds:0.0} s"
                    : null;
        }

        /// <summary>
        /// Dev / test: an attack aimed at the nearest creature within 20 m (or straight ahead); <paramref name="special"/>
        /// runs an E cast (the kit's Special attack, else its Power attack).
        /// </summary>
        public static bool DevAttack(Player player, bool power, bool charged = false, bool special = false)
        {
            var weapon = Abilities.HeldWeapon(player);
            WeaponAttacks.Kind wanted = special ? WeaponAttacks.Kind.Special : power ? WeaponAttacks.Kind.Power : WeaponAttacks.Kind.Basic;
            // The held weapon's own cast for that button (WeaponInputs), else the first id of that kind in the table.
            uint ability = WeaponInputs.CastOf(weapon, special ? WeaponInputs.Button.Tertiary : power ? WeaponInputs.Button.Secondary
                : WeaponInputs.Button.Primary);
            if (ability == 0)
                ability = WeaponAttacks.CastIds.FirstOrDefault(id => WeaponAttacks.KindOf(id) == wanted);
            Vector3 eye = player.Position + new Vector3(0f, 1.6f, 0f);
            ulong near = Creatures.InSight(player.ZoneId, player.Position, 20f).FirstOrDefault();
            Vector3 dir = near != 0 && Creatures.PositionOfGuid(near) is Vector3 at ? Vector3.Normalize(at + new Vector3(0f, 1f, 0f) - eye) : Facing(player);
            uint damage = (uint)Math.Round(Abilities.WeaponDamageFor(player) * WeaponAttacks.DamageMultiplier(weapon, ability));
            bool hit = Use(player, (eye, dir), eye + dir * 10f, weapon, ability, damage, charged ? true : null);
            log.Info($"{player.CharacterName} dev {(special ? "special" : power ? "power" : charged ? "charged basic" : "basic")} attack ({ability}) with {weapon?.Id}: {(hit ? "hit" : "missed")}"
                + $" (nearest {(near == 0 ? "none" : $"{Vector3.Distance(Creatures.PositionOfGuid(near) ?? player.Position, player.Position):0.0} m")}).");
            return hit;
        }

        /// <summary>Dev: the combat states on a player and on the creatures around them.</summary>
        public static string DevStates(Player player)
        {
            var parts = new List<string>();
            string Of(ulong g) => string.Join(",", Enum.GetValues<Status>().Where(s => Statuses.Has(g, s))
                .Select(s => Statuses.Stacks(g, s) > 1 ? $"{s}x{Statuses.Stacks(g, s)}" : s.ToString()));
            parts.Add($"self [{Of(player.PlayerGuid)}] Energy {WeaponAttacks.EnergyOf(player)}/{WeaponAttacks.EnergyCap(player):0}");
            if (DevChannel(player) is string held)
                parts.Add(held);
            foreach (ulong c in Creatures.InSight(player.ZoneId, player.Position, 25f))
                parts.Add($"0x{c:X} {Creatures.HealthFraction(c):P0} [{Of(c)}]");
            return string.Join("; ", parts);
        }
    }
}
