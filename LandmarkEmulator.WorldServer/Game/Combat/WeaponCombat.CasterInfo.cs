// WeaponCombat.CasterInfo.cs: part of the partial class WeaponCombat (main file: WeaponCombat.cs).
//
// States that change the attacks' caster info (Frenzy, Supercharge, Energize, Exalt, Flow, Block), the Energy cost
// factor, filling a weapon attack's caster info, and sending it again when the held weapon or a state changes.

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class WeaponCombat
    {
        // ---- States changing the attacks' caster info ----------------------------------------------------------------

        /// <summary>
        /// A player's state started or ended. Frenzy and Supercharge change the attacks' cast time / Energy cost, which
        /// the client reads from the caster info, so it is sent again; Frenzy and Exalt arm the "first Power Attack
        /// after …" armour effects.
        /// </summary>
        public static void StatusChanged(Player p, Status s, bool started)
        {
            if (started && s == Status.Frenzy)
                lock (sync) PaceOf(p).FirstPowerAfterFrenzy = true;
            if (started && s == Status.Exalt)
                lock (sync) PaceOf(p).FirstPowerWhileExalted = true;
            if (s is Status.Frenzy or Status.Supercharge or Status.Energize)
                SendAttackInfo(p);
            // Flow over (expired, death): the Energy maximum drops back to the table's (WeaponAttacks.EnergyCap).
            if (!started && s == Status.Flow)
                WeaponAttacks.EnergyCapChanged(p);
            // A held blocking stance that came down by itself (the block caught a hit, it ran out): its channel ends.
            if (!started && s == Status.Block)
                StanceEnded(p);
        }

        /// <summary>Is this the player's first Power Attack since Exalt started (Lightbringer's Oath)?</summary>
        public static bool FirstPowerWhileExalted(Player p) { lock (sync) return PaceOf(p).FirstPowerWhileExalted; }

        /// <summary>Energy cost factor for a cast: Supercharge ×1.5 on Power Attacks, Forsaken Band of Power −25 % at max Energize.</summary>
        public static double CostFactor(Player p, uint ability)
        {
            WeaponAttacks.Kind k = WeaponAttacks.KindOf(ability);
            bool power = k is WeaponAttacks.Kind.Power or WeaponAttacks.Kind.PowerCombo or WeaponAttacks.Kind.Special;
            double f = 1;
            if (power && Statuses.Has(p.PlayerGuid, Status.Supercharge)) f *= 1.5;
            if (power && Gear.Has(p, Gear.ForsakenBandOfPower) && Statuses.AtMax(p.PlayerGuid, Status.Energize)) f *= 0.75;
            return f;
        }

        /// <summary>
        /// Fills a weapon attack's caster info from the held weapon: the attack's own name and description (Basic / Power
        /// / Special by the cast's button), cast time (Frenzy: 40 % faster) and Energy cost (<see cref="CostFactor"/>).
        /// </summary>
        public static void Describe(Player p, ItemDefinitionManager.ItemDefinition weapon, uint ability, AbilityCasterInfoReply reply)
        {
            Kit kit = KitOf(weapon);
            if (kit == null)
                return;
            Attack a = AttackFor(kit, WeaponAttacks.KindOf(ability));
            reply.NameId = a.Name;
            reply.DescriptionId = a.Description;
            // The weapon's own Power Attack cost (WeaponAttacks.Balance: wiki tooltip values, 25 May 2016 pass).
            if (reply.CostAmount > 0 || WeaponAttacks.KindOf(ability) is WeaponAttacks.Kind.Power or WeaponAttacks.Kind.PowerCombo)
            {
                reply.CostAmount = WeaponAttacks.ShownEnergyCost(weapon, ability);
                reply.CostResource = 2;
            }
            if (Statuses.Has(p.PlayerGuid, Status.Frenzy))
            {
                reply.CastTime *= 0.6f;
                reply.RecoveryTime *= 0.6f;
            }
            if (reply.CostAmount > 0)
                reply.CostAmount = (uint)Math.Round(reply.CostAmount * CostFactor(p, ability));
            reply.MaxRange = Math.Max(reply.MaxRange, a.Shape is Shape.Around or Shape.Block ? 4f : Math.Min(a.Range, 40f));
            if (a.Charged)
            {
                reply.KindHash = ChargedKind;
                float full = FullChargeOf(a);
                reply.MaxCharge = full;
                reply.MinCharge = MinChargeSeconds * full / MaxChargeSeconds;
            }
            else if (a.Channel)
                // Held while the button is down, CancelCast on release (see the channel section).
                reply.KindHash = MovementEffects.ChannelledKind;
            // A melee swing: the client runs it as a Sweep targeter and reports the opponents it hits (L170).
            if (SweepOf(weapon, ability) is ClientExecutedTargeter sweep)
                reply.ExecutedTargeters.Add(sweep);
        }

        /// <summary>
        /// Sends the caster info of the held weapon's casts again (weapon changed, Frenzy / Supercharge / Energize started or
        /// ended): only the ids its own buttons send (<see cref="WeaponInputs"/>: 2-4 replies, e.g. 1043 / 1044 / 1045 for
        /// the Staff of Frozen Sorrow), not every weapon cast id in the input table (≈120 replies of ~300 bytes before
        /// 2026-10-18). Every id in the table only when the weapon's chain can't be read (missing tables).
        /// </summary>
        public static void SendAttackInfo(Player p)
        {
            var weapon = Abilities.HeldWeapon(p);
            if (weapon == null)
                return;
            var ids = WeaponInputs.CastIdsOf(weapon).ToList();
            foreach (uint id in ids.Count > 0 ? ids : WeaponAttacks.CastIds)
                p.Send(CasterInfo.WeaponAttackInfo(p, weapon, id));
            lock (sync)
                PaceOf(p).InfoFor = weapon;
        }

        /// <summary>The held weapon changed since the attack info was last sent?</summary>
        public static void CheckWeapon(Player p)
        {
            // Equip / unequip: the armour's maximum life and damage (sent only when they changed).
            GearStats.Refresh(p);
            var weapon = Abilities.HeldWeapon(p);
            ItemDefinitionManager.ItemDefinition last;
            lock (sync)
                last = PaceOf(p).InfoFor;
            if (weapon != null && weapon != last)
                SendAttackInfo(p);
        }
    }
}
