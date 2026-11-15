// TerrainCellGoldenTests.cs: the send-site and request goldens of TerrainCell 0xEC (u32 sub), recorded on the code
// before the family got its models (Phase 4 lane L7, commit A of the per-family recipe, docs/packets/recipe.md).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// TerrainCell 0xEC (u32 sub) of Network/Handlers/Terrain/TerrainHandler, Game/Terrain/ZoneTerrain and VeinOverlay, as whole
    /// wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/TerrainCell/World-Manifest.hex</c>: ModifiedCellManifest (0xA) at zone-in (the Environment
    ///     Server's body) and one ModifiedCellManifestUpdate (0xB) {u64 cell, u32 layer code, u32 version, u8 flag};</item>
    ///   <item><c>World-Veins.hex</c>: DetectVeins (0x10) of the veins around the player and EndDetectVeins (0x11)
    ///     {u32 overlay};</item>
    ///   <item><c>World-Request-&lt;case&gt;.hex</c>: what the sender is sent for client packets fed through the receive
    ///     path: ClientCellRequest (1) {u64 context, u32 n × (u64 cell, 4 × u32 versions)} for a cell the client holds no
    ///     copy of (UpToDateCells 4), one whose stale copy the server does not hold (an empty CellsUpdate 5), two cells and
    ///     none; PendingRequestTimeout (2) {u64 context, u64 cell}.</item>
    /// </list>
    /// </summary>
    public sealed class TerrainCellGoldenTests
    {
        private const ulong Player = 0x7D74_0001;
        private static readonly ulong Cell = TerrainStore.CellId(TerrainEdits.Level, 3000, 1000, 3000);
        private static readonly ulong Other = TerrainStore.CellId(TerrainEdits.Level, 3001, 1000, 3000);

        private static byte[] CellRequest(params (ulong Cell, uint Version)[] cells)
            => ZoneWire.Of(ZoneMessageOpcode.TerrainCellClientCellRequest, global::LandmarkEmulator.Tests.Support.Wire.Write(w =>
            {
                w.WriteBytes(new byte[2]);   // the high half of the u32 sub
                w.Write(0ul);                // context
                w.Write((uint)cells.Length);
                foreach ((ulong cell, uint version) in cells)
                {
                    w.Write(cell);
                    for (int layer = 0; layer < 4; layer++)
                        w.Write(layer == 1 ? version : 0u);
                }
            }));

        [Fact]
        public void World_Manifest_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable terrain = ConstructionTerrain.Use();
            WorldSession player = ConstructionTerrain.Session(world, Player, "Player");
            FakeWorld.Drain(player);
            ZoneTerrain.SendManifest(player.Player);
            ZoneTerrain.SendManifestEntry(player.Player, Cell, TerrainEdits.BuildLayer, 0x1234, 1);
            Golden.MatchPackets("Packets/TerrainCell/World-Manifest", FakeWorld.Drain(player),
                "TerrainCell 0xEC sub 0xA ModifiedCellManifest and sub 0xB ModifiedCellManifestUpdate (TerrainCellGoldenTests).");
        }

        [Fact]
        public void World_Veins_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable terrain = ConstructionTerrain.Use();
            WorldSession player = ConstructionTerrain.Session(world, Player, "Player");
            FakeWorld.Drain(player);
            VeinOverlay.Send(player.Player, VeinOverlay.Holoseeker, 40f);
            VeinOverlay.End(player.Player, VeinOverlay.Prospecting);
            Golden.MatchPackets("Packets/TerrainCell/World-Veins", FakeWorld.Drain(player),
                "TerrainCell 0xEC sub 0x10 DetectVeins and sub 0x11 EndDetectVeins (TerrainCellGoldenTests).");
        }

        public static IEnumerable<object[]> Requests
            => new[] { "NoCopy", "StaleCopy", "TwoCells", "None", "Timeout" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            byte[] wire = name switch
            {
                "NoCopy" => CellRequest((Cell, 0u)),
                "StaleCopy" => CellRequest((Cell, 0x55u)),
                "TwoCells" => CellRequest((Cell, 0u), (Other, 0x66u)),
                "None" => CellRequest(),
                "Timeout" => ZoneWire.Of(ZoneMessageOpcode.TerrainCellPendingRequestTimeout,
                    new byte[2].Concat(BitConverter.GetBytes(0ul)).Concat(BitConverter.GetBytes(Cell)).ToArray()),
                _ => throw new ArgumentException(name),
            };
            using var world = new FakeWorld(deterministic: true);
            using IDisposable terrain = ConstructionTerrain.Use();
            WorldSession player = ConstructionTerrain.Session(world, Player, "Player");
            FakeWorld.Drain(player);
            FakeWorld.Feed(player, wire);
            Golden.MatchPackets($"Packets/TerrainCell/World-Request-{name}", FakeWorld.Drain(player),
                $"What the sender is sent for a TerrainCell 0xEC request, case {name} (TerrainCellGoldenTests).");
        }
    }
}
