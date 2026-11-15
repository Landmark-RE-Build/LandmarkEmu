// PlayerTitleGoldenTests.cs: the send-site and request goldens of the PlayerTitle family (PlayerTitleBase 0x94, u8 sub)
// and of PlayerUpdate 0x26 sub 0x1C PlayerTitle, recorded on the code before the family got its models (rewrite Phase 4
// lane L4, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The title packets as whole wire packets, for a player and an observer in the same landscape:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/PlayerTitle/World-Use.hex</c>: using a title item (<see cref="Titles.TryUseItem"/>):
    ///     PlayerTitleBase sub 1 Add {u32 id, u32 type, u32 name text} and the chat line, then the same item again
    ///     (owned: the refusal).</item>
    ///   <item><c>World-Request-&lt;case&gt;-A.hex</c> / <c>-B.hex</c>: what the player (A) and the observer (B) are sent
    ///     for a client request fed through the receive path: RequestSelect (sub 4 {u32 title, 0 = none}) of an owned
    ///     title, of one not owned, of none, an over-long, a short and an empty body; another sub; no sub byte. Selecting
    ///     sends PlayerUpdate 0x26 sub 0x1C {title, u64 guid} to everyone in the landscape.</item>
    ///   <item><c>UpdateBody-None.hex</c> / <c>UpdateBody-Shown.hex</c>: <see cref="Titles.UpdateMessage"/> written as a
    ///     packet, the body the player manager sends a new viewer (the old byte member <c>Titles.UpdatePacket</c> went in
    ///     rewrite Phase 5 wave D3; the headers name the model's factory since core step 5).</item>
    /// </list>
    /// The title is made up for the test (the item table has no "Title:" items without the client's text file): item
    /// 990 451, a suffix, text 577 649. The character database is the empty stand-in (<see cref="PlayerGoldenDatabase"/>).
    /// </summary>
    public sealed class PlayerTitleGoldenTests
    {
        private const ulong Me = 0x7D61_0001, Watcher = 0x7D61_0002;
        private const uint TitleItem = 990_451, TitleText = 577_649, NotOwned = 990_452;

        private static byte[] Packet(byte sub, params byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.PlayerTitleBase, new[] { sub }.Concat(body).ToArray());

        private static byte[] U32(uint value) => BitConverter.GetBytes(value);

        /// <summary>Runs <paramref name="use"/> with the test title in the title table, and puts the table back.</summary>
        private static void WithTitle(Action use)
        {
            FieldInfo field = typeof(Titles).GetField("byItem", BindingFlags.Static | BindingFlags.NonPublic)!;
            object before = field.GetValue(null);
            field.SetValue(null, new Dictionary<uint, Titles.Title> { [TitleItem] = new Titles.Title(TitleItem, 2, TitleText) });
            try
            {
                use();
            }
            finally
            {
                field.SetValue(null, before);
            }
        }

        [Fact]
        public void World_Use_MatchesTheGolden()
        {
            WithTitle(() =>
            {
                using var world = new FakeWorld(deterministic: true);
                using IDisposable database = PlayerGoldenDatabase.Use();
                CharacterItemModel item = FakeWorld.Item(TitleItem, 2);
                WorldSession player = world.Session(Me, "Titled", item);
                Assert.True(Titles.TryUseItem(player.Player, item));
                Assert.True(Titles.TryUseItem(player.Player, item));
                Golden.MatchPackets("Packets/PlayerTitle/World-Use", FakeWorld.Drain(player),
                    "PlayerTitleBase 0x94 sub 1 Add from using a title item, then the same item again (PlayerTitleGoldenTests).");
            });
        }

        public static IEnumerable<object[]> Requests => new[]
        {
            "SelectOwned", "SelectNotOwned", "SelectNone", "SelectTrailing", "SelectShort", "SelectEmpty", "OtherSub", "NoSub",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            WithTitle(() =>
            {
                using var world = new FakeWorld(deterministic: true);
                using IDisposable database = PlayerGoldenDatabase.Use();
                CharacterItemModel item = FakeWorld.Item(TitleItem, 1);
                WorldSession player = world.Session(Me, "Titled", item);
                WorldSession watcher = world.Session(Watcher, "Watcher");
                PlayerManager.PlayersForTests.Add(player.Player);
                PlayerManager.PlayersForTests.Add(watcher.Player);
                Assert.True(Titles.TryUseItem(player.Player, item));
                FakeWorld.Drain(player);
                switch (name)
                {
                    case "SelectOwned": FakeWorld.Feed(player, Packet(4, U32(TitleItem))); break;
                    case "SelectNotOwned": FakeWorld.Feed(player, Packet(4, U32(NotOwned))); break;
                    case "SelectNone": FakeWorld.Feed(player, Packet(4, U32(0))); break;
                    case "SelectTrailing": FakeWorld.FeedUnchecked(player, Packet(4, U32(TitleItem).Concat(new byte[] { 9, 9 }).ToArray())); break;
                    case "SelectShort": FakeWorld.FeedUnchecked(player, Packet(4, 1, 2, 3)); break;
                    case "SelectEmpty": FakeWorld.FeedUnchecked(player, Packet(4)); break;
                    case "OtherSub": FakeWorld.FeedUnchecked(player, Packet(1, U32(TitleItem))); break;
                    case "NoSub": FakeWorld.FeedUnchecked(player, ZoneWire.Of(ZoneMessageOpcode.PlayerTitleBase, Array.Empty<byte>())); break;
                    default: throw new ArgumentException(name);
                }
                Golden.MatchPackets($"Packets/PlayerTitle/World-Request-{name}-A", FakeWorld.Drain(player),
                    $"What the player is sent for PlayerTitleBase 0x94 from the client, case {name} (PlayerTitleGoldenTests).");
                Golden.MatchPackets($"Packets/PlayerTitle/World-Request-{name}-B", FakeWorld.Drain(watcher),
                    $"What an observer in the landscape is sent for that request, case {name} (PlayerTitleGoldenTests).");
            });
        }

        [Fact]
        public void UpdateBody_MatchesTheGolden()
        {
            WithTitle(() =>
            {
                using var world = new FakeWorld(deterministic: true);
                using IDisposable database = PlayerGoldenDatabase.Use();
                CharacterItemModel item = FakeWorld.Item(TitleItem, 1);
                WorldSession player = world.Session(Me, "Titled", item);
                Golden.Match("Packets/PlayerTitle/UpdateBody-None", ZonePacket.Of(Titles.UpdateMessage(player.Player)).Data,
                    "Titles.UpdateMessage (PlayerUpdate 0x1C body) of a player showing no title (PlayerTitleGoldenTests).");
                Assert.True(Titles.TryUseItem(player.Player, item));
                FakeWorld.Feed(player, Packet(4, U32(TitleItem)));
                Golden.Match("Packets/PlayerTitle/UpdateBody-Shown", ZonePacket.Of(Titles.UpdateMessage(player.Player)).Data,
                    "Titles.UpdateMessage (PlayerUpdate 0x1C body) of a player showing the test title (PlayerTitleGoldenTests).");
            });
        }
    }
}
