// TradeBrokerGoldenTests.cs: the goldens of the world-channel trade broker's side of Trade 0x3E (the World-channel subs
// it answers), recorded on the code before the family got its new-form models (rewrite Phase 4 lane L1b, commit A of
// the per-family recipe, docs/packets/recipe.md).

using LandmarkEmulator.Internal.WorldChannel;
using LandmarkEmulator.WorldChannel;

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <see cref="TradeBroker"/> driven as the world-channel container runs it: client packets from the gateway
    /// (<see cref="TradeBroker.TryTake"/>), the zone's answers (<see cref="TradeBroker.FromZone"/>). Each
    /// <c>Golden/Packets/Trade/Broker-&lt;case&gt;.txt</c> records, in order, whether the broker took each client packet,
    /// what it sent each client (connection and whole packet) and which trade message it sent the zone. Cases: an
    /// accepted and a declined invitation, a cancel, an unreadable initiate and an exchange sub (the zone's).
    /// </summary>
    public sealed class TradeBrokerGoldenTests
    {
        private const ulong ConnectionA = 0xC0A, ConnectionB = 0xC0B, CharacterA = 0x7D80_03F1, CharacterB = 0x7D80_03F2;

        public static IEnumerable<object[]> Cases => new[] { "Accepted", "Declined", "Canceled", "ShortInitiate", "ExchangeSub" }
            .Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Cases))]
        public void Broker_Trade_MatchesTheGolden(string name)
        {
            var log = new StringBuilder();
            var trades = (System.Collections.IDictionary)typeof(TradeBroker).GetField("trades", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null);
            FieldInfo nextId = typeof(TradeBroker).GetField("nextId", BindingFlags.NonPublic | BindingFlags.Static)!;
            object savedId = nextId.GetValue(null);
            bool enabled = TradeBroker.Enabled;
            uint started = 0;
            try
            {
                trades.Clear();
                nextId.SetValue(null, TradeMessages.FirstBrokerTradeId - 1);
                TradeBroker.Enabled = true;
                TradeBroker.Start(m =>
                {
                    if (m is TunnelToExternal t)
                        log.Append($"client {t.Destination.ConnectionId:X}: {Convert.ToHexString(t.Packet)}\n");
                    else
                        log.Append($"gateway {m.GetType().Name}\n");
                    return true;
                }, m =>
                {
                    object parsed = m is ServicePacket p ? TradeMessages.Parse(p) : null;
                    if (parsed is TradeZoneSessionStart start)
                        started = start.TradeId;
                    log.Append($"zone {parsed?.GetType().Name ?? m.GetType().Name}\n");
                    return true;
                });
                switch (name)
                {
                    case "Accepted":
                    case "Declined":
                    case "Canceled":
                        Take(log, ConnectionA, CharacterA, 1, w => w.Write(CharacterB));
                        Ready(log, started);
                        if (name == "Canceled")
                            Take(log, ConnectionA, CharacterA, 7, w => w.Write(started));
                        else
                            Take(log, ConnectionB, CharacterB, 3, w => { w.Write(started); w.Write(name == "Accepted"); });
                        break;
                    case "ShortInitiate":
                        Take(log, ConnectionA, CharacterA, 1, w => w.Write(5u));
                        break;
                    default:
                        Take(log, ConnectionA, CharacterA, 6, w => w.Write(1u));
                        break;
                }
            }
            finally
            {
                TradeBroker.Start(null, null);
                trades.Clear();
                nextId.SetValue(null, savedId);
                TradeBroker.Enabled = enabled;
            }
            Golden.MatchText($"Packets/Trade/Broker-{name}", log.ToString(),
                "The world-channel trade broker: client packets taken, packets to the clients, trade messages to the zone (TradeBrokerGoldenTests).");
        }

        /// <summary>One TradeBase packet {3E 00, sub, body} from a client through the gateway.</summary>
        private static void Take(StringBuilder log, ulong connection, ulong character, byte sub, Action<GamePacketWriter> body)
        {
            byte[] packet = new byte[] { 0x3E, 0x00, sub }.Concat(Wire.Write(body)).ToArray();
            bool taken = TradeBroker.TryTake(new TunnelFromExternal { ConnectionId = connection, CharacterGuid = character, Packet = packet });
            log.Append($"take sub {sub} from {connection:X}: {taken}\n");
        }

        /// <summary>The zone holds the trade (TradeZoneSessionReady with both connections and names).</summary>
        private static void Ready(StringBuilder log, uint trade)
        {
            bool taken = TradeBroker.FromZone(new TradeZoneSessionReady
            {
                TradeId = trade, ConnectionA = ConnectionA, CharacterA = CharacterA, NameA = "Trader",
                ConnectionB = ConnectionB, CharacterB = CharacterB, NameB = "Partner",
            }.ToPacket());
            log.Append($"zone ready {trade}: {taken}\n");
        }
    }
}
