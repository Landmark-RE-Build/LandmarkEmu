using LandmarkEmulator.WorldServer.Game.Inventory;
using Xunit;

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>CharCreateGearSetMapping.txt ids the starter kit grants with a create gear set.</summary>
    public class CharCreateGearTests
    {
        [Theory]
        [InlineData(CharCreateGear.Western, 3040u, 1537u)]
        [InlineData(CharCreateGear.Fantasy, 3763u, 1495u)]
        [InlineData(CharCreateGear.SciFi, 3036u, 1535u)]
        public void Items_KnownSets(uint set, uint weapon, uint armour)
        {
            Assert.Equal((weapon, armour), CharCreateGear.Items(set));
        }

        [Theory]
        [InlineData(0u)]
        [InlineData(4u)]
        [InlineData(99u)]
        public void Items_UnknownSetsAreNull(uint set) => Assert.Null(CharCreateGear.Items(set));
    }
}
