// GameScriptingGoldenTests.cs: the request goldens of the GameScripting family (0x111, u8 sub, ObjectScripting: the
// Links of the story tools), recorded on the code before the family got its new-form models (rewrite Phase 4 lane L6,
// commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The GameScripting family (<see cref="StoryTools"/>) as whole wire packets: <c>Golden/Packets/GameScripting/
    /// World-Request-&lt;case&gt;.hex</c>, what the player is sent for each client request fed through the receive path.
    /// Every reply (subs 1-11) is the answer to a request (subs 0x0C-0x16), so the requests cover the sends: the linkable
    /// props (0x0C), a prop's events / actions / both (0x0D-0x0F, for a prop with a kind and one without), adding a Link
    /// (0x10: accepted, a duplicate, refused), a prop's Links (0x11, none and one), removing one (0x12), removing all /
    /// restoring defaults (0x13 / 0x14), may this prop be a target (0x15), replacing a Link (0x16: accepted, unknown), a
    /// sub the server does not read, short / empty / over-long bodies and a packet without a sub.
    /// Two placed props of the player's own (Logic Filters, prop 2325, which have events and actions) and one without a
    /// kind; the Links' saves go to the stand-in database, which refuses them in the background.
    /// </summary>
    public sealed class GameScriptingGoldenTests
    {
        private const ulong Guid = 0x1110_0001;
        private const ulong PropA = 0x1110_00A1, PropB = 0x1110_00B1, Plain = 0x1110_00C1, Missing = 0x1110_00F1;
        private const uint LogicFilter = 2325, PlainProp = 4242;
        /// <summary>A Logic Filter's first event and first action (the kindsById table).</summary>
        private const uint Event = 572953, Action = 572961;

        private static byte[] Packet(byte sub, Action<GamePacketWriter> body = null)
            => Wire.Write(w =>
            {
                w.Write((ushort)0x111);
                w.Write(sub);
                body?.Invoke(w);
            });

        private static byte[] Prop(byte sub, ulong prop) => Packet(sub, w => w.Write(prop));

        private static byte[] AddLink(ulong source, ulong target, uint eventId = Event, uint actionId = Action)
            => Packet(0x10, w => { w.Write(source); w.Write(target); w.Write(eventId); w.Write(actionId); });

        public static IEnumerable<object[]> Requests => new[]
        {
            "Objects", "Events", "EventsPlain", "Actions", "ActionsMissing", "Defaults", "DefaultsPlain",
            "Add", "AddDuplicate", "AddRefused", "AddShort", "List", "ListEmpty", "Remove", "RemoveUnknown",
            "RemoveAll", "RestoreDefaults", "RemoveAllRefused", "Potential", "PotentialPlain",
            "Replace", "ReplaceUnknown", "ReplaceShort", "EventsTrailing", "EventsEmpty", "Unknown", "Reply", "NoSub",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            bool wasLoaded = StoryTools.LoadedForTests;
            StoryTools.LoadedForTests = true;
            WorldSession player = world.Session(Guid, "Storyteller");
            var placed = new List<Props.PlacedProp>
            {
                PlacedProps.PlaceOwned(PropA, LogicFilter, Guid, new Vector3(10, 20, 30), player.Player.ZoneId),
                PlacedProps.PlaceOwned(PropB, LogicFilter, Guid, new Vector3(12, 20, 30), player.Player.ZoneId),
                PlacedProps.PlaceOwned(Plain, PlainProp, Guid, new Vector3(14, 20, 30), player.Player.ZoneId),
            };
            try
            {
                lock (StoryTools.KindCacheForTests)
                    StoryTools.KindCacheForTests[PlainProp] = null;
                void Unchecked(byte[] wire) => FakeWorld.FeedUnchecked(player, wire);
                void Linked()
                {
                    FakeWorld.Feed(player, AddLink(PropA, PropB));
                    FakeWorld.Drain(player);
                }
                switch (name)
                {
                    case "Objects": FakeWorld.Feed(player, Packet(0x0C)); break;
                    case "Events": FakeWorld.Feed(player, Prop(0x0D, PropA)); break;
                    case "EventsPlain": FakeWorld.Feed(player, Prop(0x0D, Plain)); break;
                    case "Actions": FakeWorld.Feed(player, Prop(0x0E, PropB)); break;
                    case "ActionsMissing": FakeWorld.Feed(player, Prop(0x0E, Missing)); break;
                    case "Defaults": FakeWorld.Feed(player, Prop(0x0F, PropA)); break;
                    case "DefaultsPlain": FakeWorld.Feed(player, Prop(0x0F, Plain)); break;
                    case "Add": FakeWorld.Feed(player, AddLink(PropA, PropB)); break;
                    case "AddDuplicate":
                        Linked();
                        FakeWorld.Feed(player, AddLink(PropA, PropB));
                        break;
                    case "AddRefused": FakeWorld.Feed(player, AddLink(PropA, Plain)); break;
                    case "AddShort": Unchecked(Packet(0x10, w => w.Write(PropA))); break;
                    case "List":
                        Linked();
                        FakeWorld.Feed(player, Prop(0x11, PropB));
                        break;
                    case "ListEmpty": FakeWorld.Feed(player, Prop(0x11, PropA)); break;
                    case "Remove":
                        Linked();
                        FakeWorld.Feed(player, Packet(0x12, w => w.Write(1ul)));
                        FakeWorld.Feed(player, Prop(0x11, PropA));
                        break;
                    case "RemoveUnknown": FakeWorld.Feed(player, Packet(0x12, w => w.Write(0x55ul))); break;
                    case "RemoveAll":
                        Linked();
                        FakeWorld.Feed(player, Prop(0x13, PropA));
                        FakeWorld.Feed(player, Prop(0x11, PropA));
                        break;
                    case "RestoreDefaults":
                        Linked();
                        FakeWorld.Feed(player, Prop(0x14, PropA));
                        break;
                    case "RemoveAllRefused": FakeWorld.Feed(player, Prop(0x13, Missing)); break;
                    case "Potential": FakeWorld.Feed(player, Prop(0x15, PropB)); break;
                    case "PotentialPlain": FakeWorld.Feed(player, Prop(0x15, Plain)); break;
                    case "Replace":
                        Linked();
                        FakeWorld.Feed(player, Packet(0x16, w =>
                        {
                            w.Write(1ul); w.Write(PropB); w.Write(PropA); w.Write(Event); w.Write(Action);
                        }));
                        FakeWorld.Feed(player, Prop(0x11, PropA));
                        break;
                    case "ReplaceUnknown":
                        FakeWorld.Feed(player, Packet(0x16, w =>
                        {
                            w.Write(0x55ul); w.Write(PropA); w.Write(PropB); w.Write(Event); w.Write(Action);
                        }));
                        break;
                    case "ReplaceShort": Unchecked(Packet(0x16, w => { w.Write(1ul); w.Write(PropA); })); break;
                    case "EventsTrailing": Unchecked(Packet(0x0D, w => { w.Write(PropA); w.Write(0xABCDu); })); break;
                    case "EventsEmpty": Unchecked(Packet(0x0D)); break;
                    case "Unknown": Unchecked(Packet(0x20, w => w.Write(7u))); break;
                    case "Reply": Unchecked(Packet(0x05, w => w.Write(PropA))); break;
                    case "NoSub": Unchecked(new byte[] { 0x11, 0x01 }); break;
                    default: throw new ArgumentException(name);
                }
                Golden.MatchPackets($"Packets/GameScripting/World-Request-{name}", FakeWorld.Drain(player),
                    $"What the player is sent for GameScripting 0x111 from the client, case {name} (GameScriptingGoldenTests).");
            }
            finally
            {
                PlacedProps.Remove(placed);
                StoryTools.LoadedForTests = wasLoaded;
            }
        }
    }
}
