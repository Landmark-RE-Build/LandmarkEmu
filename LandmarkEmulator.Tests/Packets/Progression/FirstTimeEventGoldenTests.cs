// FirstTimeEventGoldenTests.cs: the send-site and request goldens of the FirstTimeEvent family (FirstTimeEventBase 0x6D,
// u8 sub, both directions), recorded on the code before the family got its models (rewrite Phase 4 lane L4, commit A of
// the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The FirstTimeEvent family as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/FirstTimeEvent/World-Trigger.hex</c>: the world's sends of
    ///     <see cref="FirstTimeEvents.Trigger"/>: an event with a help page (ScriptPacket, sub 5: function, params, event,
    ///     clear), a Large page, an event without a page (StatePacket, sub 2: event, clear), an event already seen
    ///     (nothing), and the UI-event and equip paths that end in it.</item>
    ///   <item><c>World-Request-&lt;case&gt;.hex</c>: what the player is sent for each client request fed through the
    ///     receive path: TriggerRequest (sub 1 {u32 event}; with a page, without one, an over-long body, a short and an
    ///     empty one), ClearRequest (sub 3 {u32 event, -1 = all}; one event, all, short), EnablePacket (sub 4 {bool}; off
    ///     then a trigger, on, empty), a sub the server does not handle, and a packet with no sub byte.</item>
    /// </list>
    /// The character database is the empty stand-in (<see cref="PlayerGoldenDatabase"/>), so the seen set starts empty and
    /// nothing is stored.
    /// </summary>
    public sealed class FirstTimeEventGoldenTests
    {
        private const ulong Guid = 0x7D60_0001;

        private static byte[] Packet(byte sub, params byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.FirstTimeEventBase, new[] { sub }.Concat(body).ToArray());

        private static byte[] U32(uint value) => BitConverter.GetBytes(value);

        [Fact]
        public void World_Trigger_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Guid, "Newcomer");
            FirstTimeEvents.Trigger(player.Player, FirstTimeEvents.InventoryOpen);        // a Small page
            FirstTimeEvents.Trigger(player.Player, FirstTimeEvents.MeshTabHelp);          // a Large page
            FirstTimeEvents.Trigger(player.Player, FirstTimeEvents.GrapplingHookRecipe);  // no page: the seen mark only
            FirstTimeEvents.Trigger(player.Player, FirstTimeEvents.InventoryOpen);        // seen already: nothing
            FirstTimeEvents.UiEvent(player.Player, 28);                                   // the inbox → Mailbox
            FirstTimeEvents.UiEvent(player.Player, 9999);                                 // no event: nothing
            FirstTimeEvents.Trigger(player.Player, uint.MaxValue);                        // an id without a page
            Golden.MatchPackets("Packets/FirstTimeEvent/World-Trigger", FakeWorld.Drain(player),
                "FirstTimeEventBase 0x6D from the world: Trigger with a page (sub 5), a Large page, no page (sub 2), seen, UI events (FirstTimeEventGoldenTests).");
        }

        public static IEnumerable<object[]> Requests => new[]
        {
            "Trigger", "TriggerNoPage", "TriggerTrailing", "TriggerShort", "TriggerEmpty",
            "Clear", "ClearAll", "ClearShort",
            "EnableOff", "EnableOn", "EnableEmpty",
            "Unknown", "NoSub",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Guid, "Newcomer");
            void Unchecked(byte[] wire) => FakeWorld.FeedUnchecked(player, wire);
            switch (name)
            {
                case "Trigger": FakeWorld.Feed(player, Packet(1, U32(FirstTimeEvents.Journal))); break;
                case "TriggerNoPage": FakeWorld.Feed(player, Packet(1, U32(FirstTimeEvents.PulverizerRecipe))); break;
                case "TriggerTrailing": Unchecked(Packet(1, U32(FirstTimeEvents.Mailbox).Concat(new byte[] { 1, 2, 3 }).ToArray())); break;
                case "TriggerShort": Unchecked(Packet(1, 0x19, 0x00)); break;
                case "TriggerEmpty": Unchecked(Packet(1)); break;
                case "Clear":
                    FirstTimeEvents.Trigger(player.Player, FirstTimeEvents.Journal);
                    FakeWorld.Feed(player, Packet(3, U32(FirstTimeEvents.Journal)));
                    FirstTimeEvents.Trigger(player.Player, FirstTimeEvents.Journal);       // unseen again: shown again
                    break;
                case "ClearAll":
                    FirstTimeEvents.Trigger(player.Player, FirstTimeEvents.Journal);
                    FakeWorld.Feed(player, Packet(3, U32(uint.MaxValue)));
                    break;
                case "ClearShort": Unchecked(Packet(3, 0xFF, 0xFF, 0xFF)); break;
                case "EnableOff":
                    FakeWorld.Feed(player, Packet(4, 0));
                    FakeWorld.Feed(player, Packet(1, U32(FirstTimeEvents.Journal)));   // off: nothing
                    break;
                case "EnableOn":
                    FakeWorld.Feed(player, Packet(4, 0));
                    FakeWorld.Feed(player, Packet(4, 1));
                    FakeWorld.Feed(player, Packet(1, U32(FirstTimeEvents.Journal)));   // on again: shown
                    break;
                case "EnableEmpty": Unchecked(Packet(4)); break;
                case "Unknown": Unchecked(Packet(7, U32(FirstTimeEvents.Journal))); break;
                case "NoSub": Unchecked(ZoneWire.Of(ZoneMessageOpcode.FirstTimeEventBase, Array.Empty<byte>())); break;
                default: throw new ArgumentException(name);
            }
            Golden.MatchPackets($"Packets/FirstTimeEvent/World-Request-{name}", FakeWorld.Drain(player),
                $"What the player is sent for FirstTimeEventBase 0x6D from the client, case {name} (FirstTimeEventGoldenTests).");
        }
    }
}
