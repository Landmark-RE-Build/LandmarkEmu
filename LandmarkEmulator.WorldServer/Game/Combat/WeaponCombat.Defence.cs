// WeaponCombat.Defence.cs: part of the partial class WeaponCombat (main file: WeaponCombat.cs).
//
// Taking hits: a creature attack on a player before it lands (Immune, blocks and the shield bash, Consecrate, Harden,
// Bulwark, the armour effects, shields), Plate of Unrelenting Vengeance, the player's facing, revenge damage and
// bursts.

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class WeaponCombat
    {
        // ---- Taking hits ---------------------------------------------------------------------------------------------

        /// <summary>
        /// A creature's attack on a player, before it lands: Immune (Nightfall), a block from the front (stops it and
        /// counters with a shield bash), Consecrate, Harden, Bulwark, the armour's defensive Maximum Affinity Effects
        /// (less damage, revenge damage, states on attackers) and Illuminate's shield. Returns the damage that gets through.
        /// </summary>
        public static uint Incoming(Player victim, uint amount, ulong attacker, Vector3 attackerAt)
        {
            ulong g = victim.PlayerGuid;
            if (Statuses.Has(g, Status.Immune))
                return 0;
            if (Statuses.Has(g, Status.Block))
            {
                Vector3 to = attackerAt - victim.Position;
                to.Y = 0;
                // "the next attack that hits you head on": the attacker is in the half the player faces.
                if (to.LengthSquared() < 0.01f || Vector3.Dot(Vector3.Normalize(to), Facing(victim)) > 0.2f)
                {
                    // Hotfix notes 11 May 2016: the Flame Bound Bastion's Molten Rebuke keeps blocking and no longer
                    // stops to counter projectiles.
                    // A shot (attacker further than ProjectileDistance [I]) is stopped and the stance stays up.
                    var held = KitOf(Abilities.HeldWeapon(victim));
                    if (held?.Power.Name == MoltenRebukeName && to.Length() > ProjectileDistance)
                        return 0;
                    Statuses.Remove(g, Status.Block);
                    ShieldBash(victim);
                    return 0;
                }
            }
            float f = 1f;
            // 25 May 2016: melee weapons give their wielders a little more passive damage resistance.
            if (IsMelee(Abilities.HeldWeapon(victim)))
                f *= MeleeResistance;
            if (Statuses.Has(g, Status.Consecrated))
            {
                f *= 0.7f;
                if (!Recently(victim, "consecrate-shield", TimeSpan.FromSeconds(3)))
                {
                    Mark(victim, "consecrate-shield");
                    Statuses.Apply(g, Status.Illuminate, victim, power: Health.Max(victim) * IlluminateShare);
                }
            }
            if (Statuses.Has(g, Status.Bulwark)) f *= 0.8f;
            // Harden is used up by this hit; the armour effects that react to it (Armored Brawler's Doublet,
            // Unflinching Embodiment of Stone) get the flag, as Statuses no longer has it.
            bool hardened = Statuses.Has(g, Status.Harden);
            if (hardened)
            {
                Statuses.Remove(g, Status.Harden);
                f *= Gear.Wields(victim, Gear.UnflinchingEmbodimentOfStone, Affinity.Earth) ? 0f : 0.5f;
            }
            f *= Gear.OnHurt(victim, attacker, hardened);
            uint through = (uint)Math.Round(amount * f);
            return Statuses.Absorb(g, through);
        }

        /// <summary>Molten Rebuke's name text (the Flame Bound Bastion's Power Attack).</summary>
        private const uint MoltenRebukeName = 573125;

        /// <summary>
        /// Plate of Unrelenting Vengeance (text 575660: "opponents that attack you suffer revenge damage. When this
        /// happens Siphon also briefly converts significantly more damage to life"). Hotfix notes 26 April 2016,
        /// "Armor Passive: Unrelenting Vengeance": no longer needs low life or a Tormented opponent, more damage when
        /// it triggers, a much stronger Siphon for a while, no new trigger until that Siphon buff ends, and no benefit
        /// from Siphon itself (revenge damage is not a weapon hit, so it never heals),
        /// "No longer reduces incoming damage at low life". True when it fires now (and starts the Siphon window).
        /// </summary>
        public static bool TryVengeance(Player p)
        {
            Pace pace = PaceOf(p);
            lock (sync)
            {
                if (pace.Marks.TryGetValue("revenge", out DateTime at) && GameClock.UtcNow - at <= VengeanceSiphon)
                    return false;
                pace.Marks["revenge"] = GameClock.UtcNow;
                return true;
            }
        }

        /// <summary>The way the player faces (their last movement rotation, flattened), else +Z.</summary>
        private static Vector3 Facing(Player p)
        {
            Vector3 f = Vector3.Transform(Vector3.UnitZ, p.Facing);
            f.Y = 0f;
            return f.LengthSquared() > 0.01f ? Vector3.Normalize(f) : Vector3.UnitZ;
        }

        /// <summary>A block caught a hit: shield bash on everyone directly in front, with the kit's counter state.</summary>
        private static void ShieldBash(Player p)
        {
            var weapon = Abilities.HeldWeapon(p);
            Kit kit = KitOf(weapon);
            if (kit == null)
                return;
            var s = new Swing
            {
                Player = p, Kit = kit, Attack = kit.Power, Power = true, Charged = true, Origin = p.Position,
                Forward = Facing(p), Aim = p.Position,
                // The counter is the Power Attack: the weapon's Power factor (Flame Bound Bastion 25 May 2016: more
                // power attack damage, WeaponAttacks.Balance).
                Damage = (uint)Math.Round(Abilities.WeaponDamageFor(p) * WeaponAttacks.DamageFactor(weapon, power: true))
            };
            HitEffects.PlayOn(p.PlayerGuid, 11356, Statuses.Viewers(p.PlayerGuid));   // PFX_Combat_Physical_Sword_SpecialAttack_Release
            foreach (ulong t in Creatures.InCone(p.ZoneId, p.Position, s.Forward, kit.Power.Range, kit.Power.Size))
                Strike(s, t, s.Damage, h => { if (kit.Power.Counter is Status st) Apply(h, st); });
        }

        /// <summary>Revenge damage (share of the player's weapon damage) to an attacking creature.</summary>
        public static void Revenge(Player p, ulong attacker, float share = RevengeShare)
        {
            if (attacker != 0)
                Creatures.Damage(p, attacker, (uint)Math.Max(1, Abilities.WeaponDamageFor(p) * share), false, impact: true);
        }

        /// <summary>Damage and a state on every creature within <paramref name="radius"/> of a point (armour bursts, shockwaves).</summary>
        public static void Burst(Player p, Vector3 at, float radius, float share, Status? st, uint effect)
        {
            var kit = KitOf(Abilities.HeldWeapon(p));
            var s = new Swing
            {
                Player = p, Kit = kit ?? new Kit(Affinity.None, null, null, 0), Attack = kit?.Basic, Origin = p.Position,
                Forward = Facing(p), Aim = at, Damage = (uint)(Abilities.WeaponDamageFor(p) * share)
            };
            foreach (ulong t in Creatures.InSight(p.ZoneId, at, radius))
            {
                if (effect != 0)
                    HitEffects.PlayOn(t, effect, Statuses.Viewers(t, p));
                var (dealt, killed) = Creatures.Damage(p, t, s.Damage, true, impact: false);
                if (st is Status state && !killed)
                    Statuses.Apply(t, state, p, power: state == Status.Burn ? s.Damage * BurnPerSecond
                        : state == Status.Rot ? s.Damage * RotPerSecond : 0f);
            }
        }
    }
}
