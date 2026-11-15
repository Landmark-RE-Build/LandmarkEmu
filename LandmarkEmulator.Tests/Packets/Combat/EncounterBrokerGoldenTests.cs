// EncounterBrokerGoldenTests.cs: the request and send-site goldens of the Encounter family (EncounterBase 0x2C) on the
// world-channel service's back end (LandmarkEmulator.WorldChannel/EncounterBroker.cs), recorded on the code before the
// family got its models (rewrite Phase 4 lane L9, commit A of the per-family recipe, docs/packets/recipe.md; the
// service side of a forwarded family, H6).
using LandmarkEmulator.Internal.WorldChannel;
using Broker = LandmarkEmulator.WorldChannel.EncounterBroker;

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/Encounter/Broker-&lt;case&gt;.hex</c>: the client packets the world-channel broker sends to the
    /// gateway (both duellists, in order), and whether it took each request: a duel the zone created (EncounterCreateDuel)
    /// and the challenged accepted with DuelInvitationResponse 0x69 (DetailsResponse 0x72, ZoneIsReady 0x6B), declined, a
    /// response without the accept byte; RequestEntrance 0x6C by one and by both (PlayerEnter 2, State 0x6A); RequestExit
    /// 0x6D (Terminate 0x79, Shutdown 6 to both); InvitationResponse 0x67 declined; CancelPending 0x7C; an unknown sub of
    /// the broker's range; a body too short for the header; a forfeit from the zone. The broker's state is cleared before
    /// each case (no other test uses it) and its links are this test's.
    /// </summary>
    public sealed class EncounterBrokerGoldenTests
    {
        private const ulong Red = 0x7D90_0601, Blue = 0x7D90_0602;
        private const ulong RedConnection = 0x11, BlueConnection = 0x22;

        private static byte[] Request(ushort sub, uint encounter, Action<GamePacketWriter> body = null)
            => new byte[] { 0x2C, 0x00 }.Concat(Wire.Write(w => { w.WriteUShort(sub); w.Write(encounter); w.Write(encounter); body?.Invoke(w); })).ToArray();

        public static IEnumerable<object[]> Cases => new[]
        {
            "DuelAccept", "DuelDecline", "DuelShort", "EnterOne", "EnterBoth", "Exit", "InvitationDecline", "CancelPending",
            "Unknown", "Short", "Forfeit",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Cases))]
        public void Broker_Encounter_MatchesTheGolden(string name)
        {
            var sent = new List<byte[]>();
            var taken = new List<string>();
            Reset();
            Broker.Start(m =>
            {
                if (m is TunnelToExternal t)
                    sent.Add(t.Packet);
                return true;
            }, _ => true);
            try
            {
                bool Take(ulong character, byte[] packet)
                {
                    bool took = Broker.TryTake(new TunnelFromExternal
                    {
                        ConnectionId = character == Red ? RedConnection : BlueConnection, CharacterGuid = character,
                        Channel = GatewayChannel.World, Packet = packet,
                    });
                    taken.Add($"0x{packet[2]:X2} {(took ? "taken" : "passed on")}");
                    return took;
                }
                void Challenge() => Broker.FromZone(new EncounterCreateDuel
                {
                    Challenger = Red, Target = Blue, ChallengerConnection = RedConnection, ChallengerName = "Red",
                    TargetConnection = BlueConnection, TargetName = "Blue",
                }.ToPacket());
                uint Duel()
                {
                    Challenge();
                    Take(Blue, Request(0x69, 0, w => { w.Write(Red); w.Write((byte)1); }));
                    return EncounterMessages.FirstBrokerEncounterId;
                }
                switch (name)
                {
                    case "DuelAccept": Duel(); break;
                    case "DuelDecline":
                        Challenge();
                        Take(Blue, Request(0x69, 0, w => { w.Write(Red); w.Write((byte)0); }));
                        break;
                    case "DuelShort":
                        Challenge();
                        Take(Blue, Request(0x69, 0, w => w.Write(Red)));
                        break;
                    case "EnterOne": Take(Red, Request(0x6C, Duel(), w => w.Write(0ul))); break;
                    case "EnterBoth":
                    {
                        uint id = Duel();
                        Take(Red, Request(0x6C, id, w => w.Write(0ul)));
                        Take(Blue, Request(0x6C, id, w => w.Write(0ul)));
                        break;
                    }
                    case "Exit":
                    {
                        uint id = Duel();
                        Take(Red, Request(0x6C, id, w => w.Write(0ul)));
                        Take(Blue, Request(0x6C, id, w => w.Write(0ul)));
                        Take(Red, Request(0x6D, id));
                        break;
                    }
                    case "InvitationDecline":
                    {
                        uint id = Duel();
                        Take(Blue, Request(0x67, id, w => { w.Write(Red); w.Write((byte)0); }));
                        break;
                    }
                    case "CancelPending":
                        Challenge();
                        Take(Blue, Request(0x7C, 0));
                        Take(Blue, Request(0x69, 0, w => { w.Write(Red); w.Write((byte)1); }));
                        break;
                    case "Unknown": Take(Red, Request(0x70, EncounterMessages.FirstBrokerEncounterId + 5, w => w.Write(5u))); break;
                    case "Short": Take(Red, new byte[] { 0x2C, 0x00, 0x6C, 0x00, 1, 2, 3, 4, 5, 6, 7 }); break;
                    case "Forfeit":
                    {
                        uint id = Duel();
                        Broker.FromZone(new EncounterForfeit { EncounterId = id, Character = Red, Reason = EncounterMessages.ReasonLeft }.ToPacket());
                        break;
                    }
                }
                Golden.MatchPackets($"Packets/Encounter/Broker-{name}", sent,
                    $"EncounterBase 0x2C on the world-channel broker: what it sends to the gateway; requests {string.Join(", ", taken)} (EncounterBrokerGoldenTests).");
            }
            finally
            {
                Broker.Start(null, null);
                Reset();
            }
        }

        /// <summary>The broker's encounters, challenges and id counter back to their start state.</summary>
        private static void Reset()
        {
            foreach (string field in new[] { "encounters", "encounterOf", "challenges" })
                ((System.Collections.IDictionary)typeof(Broker).GetField(field, BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!).Clear();
            typeof(Broker).GetField("nextId", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, EncounterMessages.FirstBrokerEncounterId - 1);
        }
    }
}
