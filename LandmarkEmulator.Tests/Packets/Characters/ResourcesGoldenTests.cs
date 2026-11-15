// ResourcesGoldenTests.cs: send-site goldens of Resources 0xC4 (SetCharacterResource sub 2, SetCharacterResources sub 1)
// as Game/Characters/CharacterResources.cs writes them, recorded on the code before the family moved onto its models
// (rewrite Phase 5 wave D, lane L10, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Resources 0xC4 sends: each <c>Golden/Packets/Resources/World-Send-&lt;case&gt;.hex</c> holds what the player is
    /// sent. The header's u32 sequence follows the server clock, which a deterministic world fixes.
    /// </summary>
    public sealed class ResourcesGoldenTests
    {
        private const ulong PlayerGuid = 0x7D80_0D01, OtherGuid = 0x7D80_0DCC;

        public static IEnumerable<object[]> Sends => new[] { "Initial", "Own", "OtherWithMaximum", "Clear" }
            .Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Sends))]
        public void World_Send_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(PlayerGuid, "Pools");
            switch (name)
            {
                case "Initial":
                    CharacterResources.SendInitial(player.Player);
                    break;
                case "Own":
                    CharacterResources.Send(player.Player, CharacterResources.LifeId, CharacterResources.LifeType, 1234);
                    break;
                case "OtherWithMaximum":
                    CharacterResources.SendFor(player.Player, OtherGuid, CharacterResources.LifeId, CharacterResources.LifeType, 900, (1000u, 1500u));
                    world.Advance(250);
                    CharacterResources.SendFor(player.Player, OtherGuid, CharacterResources.LifeId, CharacterResources.LifeType, 950);
                    break;
                case "Clear":
                    CharacterResources.ClearFor(player.Player, OtherGuid);
                    break;
            }
            Golden.MatchPackets($"Packets/Resources/World-Send-{name}", FakeWorld.Drain(player),
                "Resources 0xC4 sends of Game/Characters/CharacterResources.cs: what the player is sent (ResourcesGoldenTests).");
        }
    }
}
