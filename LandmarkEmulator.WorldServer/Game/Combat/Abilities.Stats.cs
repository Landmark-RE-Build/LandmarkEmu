// Abilities.Stats.cs: part of the partial class Abilities (main file: Abilities.cs).
//
// The player's calculated stats (defaults, the held tool's harvesting stats, the worn armour), for the player and for
// other clients.

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class Abilities
    {
        /// <summary>
        /// The player's calculated stats: the defaults plus the held tool's harvesting stats and the worn armour's life
        /// and damage. The client sizes the mining ring from cStatTypeHarvestingArea (stat 3, metres; FUN_142dbf9c0 →
        /// ActionStateMining SetParam 0), so a pick needs a non-zero area for the ring to show. Stat 1 (text "Life",
        /// hidden from the UI) carries the maximum life and stat 10 (Damage) 70 × the armour factor: the client's attack
        /// parameters multiply stat 10 (AbilityParameterDefinitions StatMultiplier, ParameterCalculator FUN_1435079e0),
        /// so its attack numbers follow the armour as the server's damage does (Combat.GearStats).
        /// </summary>
        public static IEnumerable<(uint StatId, float Value)> CalculatedStats(Player session)
            => CalculatedStats(session, withTemporary: true);

        /// <summary>
        /// The calculated stats other players' clients get with this character (the full character's nested
        /// UpdateCalculatedStats): the same list without the consumables' and buffs' temporary changes (OPEN-LEADS L196
        /// OL-3). CalculatedStatDefinitions marks no stat SEND_TO_OTHERS [P, gear-stats-695.md §2], so live sent observers
        /// no stat updates; the full character's list is applied with its side effects on any character (FUN_142e5d990:
        /// stat 4 → the character's self-light FUN_142ec5a40, stat 5 → +0x740), so a buffed snapshot — Bottled Moonlight's
        /// light radius — stayed on an observer who met the player during the buff, after it ended [I: no update follows].
        /// </summary>
        public static IEnumerable<(uint StatId, float Value)> CalculatedStatsForOthers(Player session)
            => CalculatedStats(session, withTemporary: false);

        private static IEnumerable<(uint StatId, float Value)> CalculatedStats(Player session, bool withTemporary)
        {
            var held = session.Inventory.Items.FirstOrDefault(i => i.Container == Inventory.Inventory.EquippedContainer
                && ItemDefinitionManager.Get(i.ItemDefinitionId)?.Abilities.Any(a => MiningAbilities.Contains(a.AbilityId)
                    || IsPulverizer(a.AbilityId) || ExtractorAbilities.Contains(a.AbilityId)) == true);
            double radius = held != null ? DigRadius(held.ItemDefinitionId) : 0;
            // Swing pace comes from whichever gathering tool is held (pick, axe, sickle…).
            var tool = session.Inventory.Items.FirstOrDefault(i => i.Container == Inventory.Inventory.EquippedContainer
                && ItemDefinitionManager.Get(i.ItemDefinitionId)?.Abilities.Any(a => IsHarvestAbility(a.AbilityId)) == true);
            float speed = tool != null ? StatsOf(tool.ItemDefinitionId).Speed : DefaultTool.Speed;
            int tier = held == null ? 0 : (int)Math.Round((radius - 10) + 1);
            foreach ((uint id, float value) in DefaultCalculatedStats.Player)
                yield return (id, withTemporary ? Buffs.Apply(session, id, Consumables.Apply(session, id, BaseStat(id, value)))
                    : BaseStat(id, value));

            // The stat before buffs: defaults, plus the held tool's harvesting stats.
            float BaseStat(uint id, float value) => id switch
                {
                    // Harvesting area is a volume: the client's ring radius = 0.233 × area^(1/3) (measured: 1.2→0.248,
                    // 4.8→0.394, 9.6→0.496), so send the area whose ring matches the dig radius (m).
                    3 when held != null => (float)Math.Pow(radius / 10 * HarvestAreaScale / 0.233, 3),
                    5 when AdminCommands.RunSpeedOf(session) is float adminSpeed => adminSpeed,   // admin /runspeed

                    11 when held != null => tier,                      // mining harvest tier
                    12 when held != null => HarvestDamagePerSwing,     // harvesting damage
                    13 => speed,                                       // harvest speed: held-button swing interval = 50 / speed s (FUN_142d77f20)
                    Combat.GearStats.LifeStat => Combat.GearStats.MaxHealth(session),     // maximum life (900 + armour)
                    Combat.GearStats.DamageStatId => Combat.GearStats.DamageStat(session), // 70 × armour damage factor
                    _ => value
                };
        }
    }
}
