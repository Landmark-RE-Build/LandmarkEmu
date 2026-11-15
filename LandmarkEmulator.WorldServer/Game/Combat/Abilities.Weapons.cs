// Abilities.Weapons.cs: part of the partial class Abilities (main file: Abilities.cs).
//
// Weapon attacks: Getting Started attack goals, attack and base weapon damage, the weapon's condition factor, whether
// and which weapon the player holds, and the attack look of a press.

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class Abilities
    {
        /// <summary>Melee damage per hit (the Damage stat's default, 70).</summary>
        private const uint WeaponDamage = 70;

        /// <summary>Getting Started goals for the first basic / power attack.</summary>
        private static void AttackGoal(Player session, uint ability)
        {
            switch (WeaponAttacks.KindOf(ability))
            {
                case WeaponAttacks.Kind.Basic or WeaponAttacks.Kind.BasicCombo:
                    Achievements.Progress(session, Achievements.BasicAttackUsed);
                    break;
                case WeaponAttacks.Kind.Power or WeaponAttacks.Kind.PowerCombo:
                    Achievements.Progress(session, Achievements.PowerAttackUsed);
                    break;
            }
        }

        /// <summary>
        /// A weapon cast's damage: the base weapon damage × the attack's multiplier, which includes the held weapon's own
        /// Basic / Power factor from the 26 April and 25 May 2016 balance passes (<see cref="WeaponAttacks.Balance"/>,
        /// TASKS 6.9).
        /// </summary>
        private static uint AttackDamage(Player session, uint ability)
            => (uint)Math.Round(DamageOf(session) * WeaponAttacks.DamageMultiplier(HeldWeapon(session), ability));

        /// <summary>The player's base weapon damage (revenge damage, shield bashes and bursts are shares of it).</summary>
        public static uint WeaponDamageFor(Player session) => DamageOf(session);

        /// <summary>
        /// Base weapon damage: 70 (the Damage stat's default) × the worn armour's damage factor (light ×1.30, medium
        /// ×1.20, heavy ×1.10, none ×1; Combat.GearStats, wiki "Armor Weight"), halved while the wielded weapon is at
        /// 0 % condition (<see cref="Durability"/>). Every player hit (weapon kits, PvP, bursts, revenge) scales from this.
        /// </summary>
        private static uint DamageOf(Player session)
            => (uint)Math.Round(WeaponDamage * Combat.GearStats.DamageFactor(session) * WeaponCondition(session)
                * MovementEffects.DamageFactor(session));

        /// <summary>
        /// The wielded weapon's condition factor on its damage: 0.5 at 0 % condition, else 1 (<see cref="Durability.Strength"/>).
        /// </summary>
        public static float WeaponCondition(Player session)
        {
            var weapon = session.Inventory.Items.FirstOrDefault(i => i.Container == Inventory.Inventory.EquippedContainer
                && ItemDefinitionManager.Get(i.ItemDefinitionId) is { DurabilitySet: 2 });
            return Durability.Strength(weapon);
        }

        /// <summary>Is the player wielding something that isn't a gathering tool (pick, axe, sickle)?</summary>
        private static bool HoldsWeapon(Player session) => HeldWeapon(session) != null;

        /// <summary>What the others are shown when a weapon cast is pressed (<see cref="LookAtPress"/>).</summary>
        internal enum PressLook { Nothing, Pair, Gun }

        /// <summary>
        /// The others' view of a weapon cast at the press: the weapon's Enter / Release pair for an attack that runs at once;
        /// nothing for a charged one with an animation (WeaponCombat.BeginCharge shows its wind-up, FinishCharge its strike
        /// at the let-go); the six-shooters' aim and shot (<see cref="Emotes.ShowAttack"/>) for a weapon with no animation
        /// class, charged or not.
        /// </summary>
        internal static PressLook LookAtPress(bool charged, WeaponAttacks.Animation? swing)
            => swing == null ? PressLook.Gun : charged ? PressLook.Nothing : PressLook.Pair;

        /// <summary>
        /// Whether a combat-gear ability (an ability listed on the equipped item) shows the six-shooters' aim and shot
        /// (<see cref="Emotes.ShowAttack"/>) to the others: only with a held weapon that has no animation class
        /// (WeaponAnimationClasses class 0 / not listed: the Gunslinger's Six-Shooters), as a weapon cast with it does.
        /// </summary>
        internal static bool GearAttackLook(ItemDefinitionManager.ItemDefinition held)
            => held != null && WeaponAttacks.ClassOf(held) == 0;

        /// <summary>
        /// The held item if it is a weapon: in the main hand (equipment slot 2) and not a gathering tool. Many weapons
        /// list no abilities of their own (their attacks come from the input table), so the slot decides; chest armour
        /// and accessories carry combat abilities too (1062 …) but are never the weapon.
        /// </summary>
        public static ItemDefinitionManager.ItemDefinition HeldWeapon(Player session)
            => session.Inventory.Items.Where(i => i.Container == Inventory.Inventory.EquippedContainer)
                .Select(i => ItemDefinitionManager.Get(i.ItemDefinitionId))
                .Where(d => d != null && d.EquipSlotId == MainHandSlot && !d.Abilities.Any(a => IsHarvestAbility(a.AbilityId))
                    && (d.Abilities.Count > 0 || WeaponAttacks.ClassOf(d) != 0))
                .FirstOrDefault();

        /// <summary>EquipmentSlotDefinitions: the main hand.</summary>
        private const uint MainHandSlot = 2;
    }
}
