// CharacterCustomizationGoldenTests.cs: the send-site goldens of CharacterCustomization 0x11C sub 2 AddKnowledgeResponse
// (S→C, the Parlor unlockers' new options and tints), the sub of the family lane L5 owns, recorded on the code before it
// got its model (rewrite Phase 4 lane L5, commit A of the per-family recipe, docs/packets/recipe.md).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/CharacterCustomization/AddKnowledge-&lt;case&gt;.hex</c>: Game/Items/Unlockers.SendAddKnowledge as
    /// whole wire packets: options (type 3), tints (type 4) and an empty list.
    /// </summary>
    public sealed class CharacterCustomizationGoldenTests
    {
        public static IEnumerable<object[]> Cases => new[] { "Options", "Tints", "Empty" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Cases))]
        public void AddKnowledge_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(0x7A11_0001, "Parlor");
            FakeWorld.Drain(player);
            (uint type, uint[] ids) = name switch
            {
                "Options" => (3u, new uint[] { 0x7A01, 0x7A02, 0x7A03 }),
                "Tints" => (4u, new uint[] { 0x7A10 }),
                "Empty" => (3u, Array.Empty<uint>()),
                _ => throw new ArgumentException(name),
            };
            Private.Call(typeof(Unlockers), "SendAddKnowledge", player, type, (IReadOnlyCollection<uint>)ids);
            Golden.MatchPackets($"Packets/CharacterCustomization/AddKnowledge-{name}", FakeWorld.Drain(player),
                $"CharacterCustomization 0x11C sub 2 AddKnowledgeResponse, case {name} (CharacterCustomizationGoldenTests).");
        }
    }
}
