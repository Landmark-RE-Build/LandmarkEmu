using System;
using System.Collections.Generic;

namespace LandmarkEmulator.WorldServer.Game.Inventory
{
    /// <summary>
    /// Character-create gear sets from the client's CharCreateGearSet.txt / CharCreateGearSetMapping.txt: Western,
    /// Fantasy, Sci-fi. Auth stores the set id on the character; the starter kit grants the matching weapon + armour.
    /// </summary>
    public static class CharCreateGear
    {
        public const uint Western = 1, Fantasy = 2, SciFi = 3;

        /// <summary>Main hand (InventoryDefinition SLOT_ID 2 → SLOT_NUMBER 2).</summary>
        public const uint WeaponEquipSlot = 2;
        /// <summary>Chest armour (InventoryDefinition SLOT_ID 8 → SLOT_NUMBER 9).</summary>
        public const uint ArmourEquipSlot = 8;
        /// <summary>Equipped-container slot numbers for those equipment ids (docs/gameplay.md).</summary>
        public const uint WeaponContainerSlot = 2, ArmourContainerSlot = 9;

        /// <summary>Action bar the create mapping puts the weapon on (HOT_BAR_ID / HOT_BAR_SLOT; slot 0 has no default).</summary>
        public const uint WeaponHotbar = 0, WeaponHotbarSlot = 0;

        /// <summary>Weapon and chest armour item ids for a gear set, or null when the id is unknown / unset.</summary>
        public static (uint Weapon, uint Armour)? Items(uint gearSetId) => sets.TryGetValue(gearSetId, out var pair) ? pair : null;

        /// <summary>
        /// Equipped-container rows the starter kit adds for a stored create gear set, or empty when unset / unknown
        /// (outfit 0 and out-of-range ids skip create gear).
        /// </summary>
        public static IReadOnlyList<(uint DefinitionId, uint Container, uint Slot)> EquippedStarterRows(uint gearSetId)
        {
            (uint Weapon, uint Armour)? pair = Items(gearSetId);
            if (pair == null)
                return Array.Empty<(uint, uint, uint)>();
            (uint weapon, uint armour) = pair.Value;
            return new[]
            {
                (armour, Inventory.EquippedContainer, ArmourContainerSlot),
                (weapon, Inventory.EquippedContainer, WeaponContainerSlot),
            };
        }

        // CharCreateGearSetMapping.txt: ITEM_ID / GEAR_SET_ID; armour DEFAULT_EQUIPPED, weapon ADD_TO_HOTBAR.
        private static readonly Dictionary<uint, (uint Weapon, uint Armour)> sets = new()
        {
            [Western] = (3040, 1537), // Gunslinger's Six Shooters / Gunslinger's Last Resort
            [Fantasy] = (3763, 1495), // Falchion of the Inner Spark / Manifestation of the Inner Spark
            [SciFi] = (3036, 1535),   // Supercooled Power Cannon / Supercooled Power Armor
        };
    }
}
