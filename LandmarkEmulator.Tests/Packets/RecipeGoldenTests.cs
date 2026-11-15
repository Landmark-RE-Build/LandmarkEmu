// RecipeGoldenTests.cs: the send-site and request goldens of the Recipe family (RecipeBase 0x42, u32 sub: crafting,
// stations, repair, salvage, the recipe book) and of KnownProp 0x115 (the prop a recipe item teaches), recorded on the
// code before the families got their models (rewrite Phase 4 lane L5, commit A of the per-family recipe,
// docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The Recipe family's packets as whole wire packets (<c>Golden/Packets/Recipe/</c>):
    /// <list type="bullet">
    ///   <item><c>Send-&lt;case&gt;.hex</c>: each server send called directly: the station window opened
    ///     (CraftWindowEnableResponse 7) and closed by the server (ZoneCraftingWindow 0x24), the start / cancel / complete
    ///     responses (2 / 4 / 5, with and without a message), the recipe book's AddRecipe 8 and Hide / Unhide 0x1F / 0x20.</item>
    ///   <item><c>Request-&lt;case&gt;.hex</c>: what the player is sent for each request fed through the receive path, with
    ///     the game tables empty (no recipe, station or repair set known): start (1, valid and over-long, short), cancel
    ///     (3), the window closed (6), the component image sets (0x1C), a UI station opened (0x23, the Lumen shop and
    ///     another), a repair (0x21) without a station, salvage add-item (0x19) and start (0x18), short bodies of the subs
    ///     that read one, and an unknown sub (0x11).</item>
    /// </list>
    /// <c>Golden/Packets/KnownProp/AddProp.hex</c>: KnownProp 0x115 sub 1 AddPropResponse {u32 prop, u32 name}
    /// (RecipeBook.SendKnownProp), for a prop with a name text and one without a definition.
    /// </summary>
    public sealed class RecipeGoldenTests
    {
        private const ulong Me = 0x7A42_0001;

        private static WorldSession Player(FakeWorld world)
        {
            WorldSession player = world.Session(Me, "Crafter");
            FakeWorld.Drain(player);
            return player;
        }

        public static IEnumerable<object[]> Sends => new[]
        {
            "OpenWindow", "CloseWindow", "CloseWindowNotOpen", "StartOk", "StartError", "CancelOk", "CancelNone", "Complete",
            "AddRecipe", "Hide", "Unhide",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Sends))]
        public void Send_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = Player(world);
            switch (name)
            {
                case "OpenWindow":
                    CraftingStations.OpenWindow(player.Player, 12, 0);
                    break;
                case "CloseWindow":
                    Crafting.StationOpened(player.Player, 12, 0);
                    Crafting.CloseWindow(player.Player, "test");
                    break;
                case "CloseWindowNotOpen":
                    Crafting.CloseWindow(player.Player);
                    break;
                case "StartOk":
                    Crafting.SendStartResponse(player.Player, null);
                    break;
                case "StartError":
                    Crafting.SendStartResponse(player.Player, "Unknown recipe.");
                    break;
                case "CancelOk":
                    Private.Call(typeof(Crafting), "SendCancelResponse", player, true, "Crafting cancelled.");
                    break;
                case "CancelNone":
                    Private.Call(typeof(Crafting), "SendCancelResponse", player, false, "");
                    break;
                case "Complete":
                    Private.Call(typeof(Crafting), "SendCompleteResponse", player, 0x1234u);
                    break;
                case "AddRecipe":
                {
                    // The name text is the first recipe's output item's (Recipes.txt row → item definition NameId).
                    // The row stands in both in GameTableManager (RecipeBook still reads it there) and in the shared GameTables
                    // facade (Phase 4 core step 2), so the case stays the same when RecipeBook moves to the facade.
                    GameTableManager tables = GameTableManager.Instance;
                    var before = tables.RecipesForTests;
                    IReadOnlyDictionary<Type, object> facade = GameTables.SnapshotForTests();
                    world.Define(new ItemDefinitionManager.ItemDefinition { Id = 0x7A10, NameId = 0x7A1A });
                    tables.RecipesForTests = PlayerGoldenWorld.Table(new RecipeEntry { Id = 0x7A01, ItemDefinitionId = 0x7A10 });
                    GameTables.UseForTests(new KeyedClientTable<RecipesRow>(new[] { new RecipesRow { Id = 0x7A01, ItemDefinitionId = 0x7A10 } }));
                    try
                    {
                        Private.Call(typeof(RecipeBook), "AddRecipes", player, new uint[] { 0x7A01, 0x7A02 });
                    }
                    finally
                    {
                        tables.RecipesForTests = before;
                        GameTables.RestoreForTests(facade);
                    }
                    break;
                }
                case "Hide":
                    Private.Call(typeof(RecipeBook), "SendHide", player, 0x1Fu, 0x7A03u);
                    break;
                case "Unhide":
                    Private.Call(typeof(RecipeBook), "SendHide", player, 0x20u, 0x7A03u);
                    break;
                default:
                    throw new ArgumentException(name);
            }
            Golden.MatchPackets($"Packets/Recipe/Send-{name}", FakeWorld.Drain(player),
                $"RecipeBase 0x42 send, case {name} (RecipeGoldenTests).");
        }

        public static IEnumerable<object[]> Requests => new[]
        {
            "Start", "StartTrailing", "StartShort", "Cancel", "WindowClosed", "ImageSets", "ImageSetsTrailing", "UiStation",
            "UiStationOther", "UiStationShort", "Repair", "RepairShort", "SalvageAdd", "SalvageAddShort", "SalvageStart",
            "SalvageStartShort", "UnknownSub",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = Player(world);
            (uint sub, byte[] body) = name switch
            {
                "Start" => (0x1u, U32(0x7A01).Concat(U32(2)).Concat(U64(0)).ToArray()),
                "StartTrailing" => (0x1u, U32(0x7A01).Concat(U32(2)).Concat(U64(0)).Concat(new byte[] { 5, 6 }).ToArray()),
                "StartShort" => (0x1u, U32(0x7A01)),
                "Cancel" => (0x3u, Array.Empty<byte>()),
                "WindowClosed" => (0x6u, U64(0x7A00_0000_0012).Concat(new byte[] { 0 }).ToArray()),
                "ImageSets" => (0x1Cu, Array.Empty<byte>()),
                "ImageSetsTrailing" => (0x1Cu, new byte[] { 1, 2, 3 }),
                "UiStation" => (0x23u, U32(55)),
                "UiStationOther" => (0x23u, U32(12)),
                "UiStationShort" => (0x23u, new byte[] { 55 }),
                "Repair" => (0x21u, U64(0x7A00_0000_0001).Concat(U32(1)).Concat(U32(10)).ToArray()),
                "RepairShort" => (0x21u, new byte[] { 1, 2, 3 }),
                "SalvageAdd" => (0x19u, U32(0x7A05).Concat(U32(1)).Concat(U64(0x7A00_0000_0002)).ToArray()),
                "SalvageAddShort" => (0x19u, U32(0x7A05)),
                "SalvageStart" => (0x18u, U32(0x7A05).Concat(U32(1)).Concat(U32(0)).ToArray()),
                "SalvageStartShort" => (0x18u, new byte[] { 5 }),
                "UnknownSub" => (0x11u, U32(1)),
                _ => throw new ArgumentException(name),
            };
            FakeWorld.FeedUnchecked(player, ZoneWire.Of(ZoneMessageOpcode.RecipeBase, U32(sub).Concat(body).ToArray()));
            Golden.MatchPackets($"Packets/Recipe/Request-{name}", FakeWorld.Drain(player),
                $"What the player is sent for RecipeBase 0x42 sub 0x{sub:X}, case {name}, empty game tables (RecipeGoldenTests).");
        }

        [Fact]
        public void KnownProp_AddProp_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = Player(world);
            // RecipeBook reads PropDefs through the GameTables facade (step S10): one row stands in for this test.
            GameTables.UseForTests(new KeyedClientTable<PropDefsRow>(new[] { new PropDefsRow { Id = 0x7A0F, NameStringId = 0x7A1F } }));
            try
            {
                Private.Call(typeof(RecipeBook), "SendKnownProp", player, 0x7A0Fu);
                Private.Call(typeof(RecipeBook), "SendKnownProp", player, 0x7A0Eu);
            }
            finally
            {
                GameTables.ResetForTests();
            }
            Golden.MatchPackets("Packets/KnownProp/AddProp", FakeWorld.Drain(player),
                "KnownProp 0x115 sub 1 AddPropResponse for a prop with a name and one without a definition (RecipeGoldenTests).");
        }

        private static byte[] U32(uint v) => BitConverter.GetBytes(v);

        private static byte[] U64(ulong v) => BitConverter.GetBytes(v);
    }
}
