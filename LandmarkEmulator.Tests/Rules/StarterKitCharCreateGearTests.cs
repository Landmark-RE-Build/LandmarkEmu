using LandmarkEmulator.AuthServer.Game;
using LandmarkEmulator.WorldServer.Game.Inventory;
using Xunit;

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>Create gear-set persist rules and starter equipped rows (no DB).</summary>
    public class StarterKitCharCreateGearTests
    {
        [Theory]
        [InlineData(1u, 1u)]
        [InlineData(2u, 2u)]
        [InlineData(3u, 3u)]
        public void Normalize_KeepsKnownSets(uint input, uint expected) =>
            Assert.Equal(expected, CreateGearSet.Normalize(input));

        [Theory]
        [InlineData(0u)]
        [InlineData(4u)]
        [InlineData(99u)]
        public void Normalize_UnknownBecomesUnset(uint input) =>
            Assert.Equal(CreateGearSet.Unset, CreateGearSet.Normalize(input));

        [Fact]
        public void Udp9Default_IsWestern() =>
            Assert.Equal(CreateGearSet.Western, CreateGearSet.Western);

        [Theory]
        [InlineData(0u)]
        [InlineData(4u)]
        public void EquippedStarterRows_UnsetOrUnknown_AreEmpty(uint outfit) =>
            Assert.Empty(CharCreateGear.EquippedStarterRows(outfit));

        [Theory]
        [InlineData(CharCreateGear.Western, 3040u, 1537u)]
        [InlineData(CharCreateGear.Fantasy, 3763u, 1495u)]
        [InlineData(CharCreateGear.SciFi, 3036u, 1535u)]
        public void EquippedStarterRows_KnownSets_EquipWeaponAndArmour(uint set, uint weapon, uint armour)
        {
            var rows = CharCreateGear.EquippedStarterRows(set);
            Assert.Equal(2, rows.Count);
            Assert.Contains(rows, r => r.DefinitionId == armour
                && r.Container == Inventory.EquippedContainer
                && r.Slot == CharCreateGear.ArmourContainerSlot);
            Assert.Contains(rows, r => r.DefinitionId == weapon
                && r.Container == Inventory.EquippedContainer
                && r.Slot == CharCreateGear.WeaponContainerSlot);
        }
    }
}
