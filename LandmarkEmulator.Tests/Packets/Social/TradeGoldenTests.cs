// TradeGoldenTests.cs: the goldens of Trade 0x3E (u8 sub), recorded on the code before the family got its new-form models
// (rewrite Phase 4 lane L1b, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Player trades in process (Game/Social/Trades.cs; the World-channel subs through the in-process world-channel seam),
    /// fed through the receive path as two players on one landscape send them: each case is a script of requests, and
    /// <c>Golden/Packets/Trade/World-&lt;case&gt;-&lt;A|B&gt;.hex</c> records what the inviter (A) and the invited player
    /// (B) were sent. Cases: a completed trade (an item and coins offered, both accept), a declined invitation, a cancel
    /// after the start, an invitation to someone not online here, and the malformed bodies (short, empty, over-long, an
    /// unknown sub).
    /// </summary>
    public sealed class TradeGoldenTests
    {
        private const uint Plank = 32;
        private const uint Zone = 934;   // a landscape no other test uses
        private const ulong GuidA = 0x7D80_03E1, GuidB = 0x7D80_03E2, Offline = 0x7D80_03E9, PlankItem = 0x7D80_3E00_0001;

        public static IEnumerable<object[]> Cases => new[]
        {
            "Completed", "Declined", "Canceled", "NotOnline", "ShortReply", "ShortOffer", "EmptyInitiate", "TrailingAccept",
            "UnknownSub",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Cases))]
        public void World_Trade_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Plank, MaxStack = 100 });
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Inventory.CurrencyItem, MaxStack = 1_000_000 });
            CharacterItemModel planks = FakeWorld.Item(Plank, 10, slot: 1);
            planks.Id = PlankItem;
            WorldSession a = world.Session(GuidA, "Trader", FakeWorld.Item(3253), planks);
            WorldSession b = world.Session(GuidB, "Partner", FakeWorld.Item(3253));
            var online = new List<WorldSession> { a, b };
            try
            {
                foreach (WorldSession s in online)
                {
                    s.CharacterForTests.ZoneId = Zone;
                    s.Player.LoadingScreenDown = true;
                    PlayerManager.PlayersForTests.Add(s.Player);
                    FakeWorld.Drain(s);
                }
                switch (name)
                {
                    case "Completed":
                        Feed(a, 1, w => w.Write(GuidB));
                        Feed(b, 3, w => { w.Write(1u); w.Write(true); });
                        Feed(a, 8, w => { w.Write(1u); w.Write(PlankItem); w.Write(4u); });
                        Feed(a, 9, w => { w.Write(1u); w.Write(0u); });
                        Feed(a, 6, w => w.Write(1u));
                        Feed(b, 6, w => w.Write(1u));
                        break;
                    case "Declined":
                        Feed(a, 1, w => w.Write(GuidB));
                        Feed(b, 3, w => { w.Write(1u); w.Write(false); });
                        break;
                    case "Canceled":
                        Feed(a, 1, w => w.Write(GuidB));
                        Feed(b, 3, w => { w.Write(1u); w.Write(true); });
                        Feed(b, 7, w => w.Write(1u));
                        break;
                    case "NotOnline":
                        Feed(a, 1, w => w.Write(Offline));
                        break;
                    case "ShortReply":
                        Feed(a, 1, w => w.Write(GuidB));
                        Feed(b, 3, w => w.Write(1u));
                        break;
                    case "ShortOffer":
                        Feed(a, 1, w => w.Write(GuidB));
                        Feed(b, 3, w => { w.Write(1u); w.Write(true); });
                        Feed(a, 8, w => { w.Write(1u); w.Write(PlankItem); });
                        break;
                    case "EmptyInitiate":
                        Feed(a, 1, _ => { });
                        break;
                    case "TrailingAccept":
                        Feed(a, 1, w => w.Write(GuidB));
                        Feed(b, 3, w => { w.Write(1u); w.Write(true); w.Write((byte)7); });
                        Feed(a, 6, w => { w.Write(1u); w.Write(0xABCDu); });
                        break;
                    default:
                        Feed(a, 0x20, w => w.Write(5u));
                        break;
                }
                Golden.MatchPackets($"Packets/Trade/World-{name}-A", FakeWorld.Drain(a),
                    "Trade 0x3E fed through the receive path: the packets the inviter was sent (TradeGoldenTests).");
                Golden.MatchPackets($"Packets/Trade/World-{name}-B", FakeWorld.Drain(b),
                    "Trade 0x3E fed through the receive path: the packets the invited player was sent (TradeGoldenTests).");
            }
            finally
            {
                foreach (WorldSession s in online)
                    PlayerManager.PlayersForTests.Remove(s.Player);
            }
        }

        /// <summary>One TradeBase request {u8 sub, body} from <paramref name="from"/>, through the receive path.</summary>
        private static void Feed(WorldSession from, byte sub, Action<GamePacketWriter> body)
            => FakeWorld.FeedUnchecked(from, ZoneWire.Of(ZoneMessageOpcode.TradeBase, new[] { sub }.Concat(Wire.Write(body)).ToArray()));
    }
}
