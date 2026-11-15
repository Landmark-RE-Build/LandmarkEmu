// InspectGoldenTests.cs: the request goldens of InspectBase 0x91 (u8 sub; C→S RequestInspectPlayer 3 and StopInspect 2,
// S→C StartInspect 1), recorded on the code before the family moved onto its models (rewrite Phase 4 lane L10, commit A
// of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// InspectBase 0x91 fed through the receive path (Game.Characters.Inspect): each
    /// <c>Golden/Packets/Inspect/World-Request-&lt;case&gt;.hex</c> holds what the inspecting player is sent. Cases: another
    /// player with a bio and one equipped item (StartInspect sub 1 {u64 character, u32 n, the blob}), one with neither, the
    /// player themself, a guid that is no player here, StopInspect, a short and an over-long request, an empty body and a
    /// sub the server does not handle.
    /// </summary>
    public sealed class InspectGoldenTests
    {
        private const ulong InspectorGuid = 0x7D80_0201, TargetGuid = 0x7D80_0202;
        private const uint Sword = 0x7D_0001;

        public static IEnumerable<object[]> Requests => new[]
        {
            "Target", "TargetBare", "Self", "Missing", "Stop", "Short", "Trailing", "Empty", "OtherSub",
        }.Select(c => new object[] { c });

        private static byte[] Wire(byte sub, byte[] body) => new byte[] { 0x91, 0x00, sub }.Concat(body).ToArray();

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Sword, EquipSlotId = 2, MaxStack = 1,
                RawData = new byte[] { 0x06, 0x00, 0x08, 0x00, 0xDE, 0xAD, 0xBE, 0xEF, 0x01, 0x02 } });
            WorldSession inspector = world.Session(InspectorGuid, "Inspector");
            WorldSession target = name == "TargetBare"
                ? world.Session(TargetGuid, "Target")
                : world.Session(TargetGuid, "Target", FakeWorld.Item(Sword, 1, LandmarkEmulator.WorldServer.Game.Inventory.Inventory.EquippedContainer, 2));
            if (name != "TargetBare")
                target.CharacterForTests.Bio = "Builder of bridges.";
            PlayerManager.PlayersForTests.Add(inspector.Player);
            PlayerManager.PlayersForTests.Add(target.Player);
            try
            {
                byte[] wire = name switch
                {
                    "Target" or "TargetBare" => Wire(3, BitConverter.GetBytes(TargetGuid)),
                    "Self" => Wire(3, BitConverter.GetBytes(InspectorGuid)),
                    "Missing" => Wire(3, BitConverter.GetBytes(0x7D80_0299ul)),
                    "Stop" => Wire(2, Array.Empty<byte>()),
                    "Short" => Wire(3, new byte[] { 0x02, 0x02, 0x80, 0x7D }),
                    "Trailing" => Wire(3, BitConverter.GetBytes(TargetGuid).Concat(new byte[] { 0xEE, 0xEE, 0xEE, 0xEE }).ToArray()),
                    "Empty" => Wire(3, Array.Empty<byte>()),
                    _ => Wire(5, BitConverter.GetBytes(TargetGuid)),
                };
                FakeWorld.FeedUnchecked(inspector, wire);
                Golden.MatchPackets($"Packets/Inspect/World-Request-{name}", FakeWorld.Drain(inspector),
                    "InspectBase 0x91 fed through the receive path: what the inspecting player is sent (InspectGoldenTests).");
            }
            finally
            {
                PlayerManager.PlayersForTests.Remove(inspector.Player);
                PlayerManager.PlayersForTests.Remove(target.Player);
            }
        }
    }
}
