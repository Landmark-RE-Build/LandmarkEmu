// UpdatePropInteractionStateGoldenTests.cs: the send-site and request goldens of UpdatePropInteractionState 0xFD (S→C
// prop states, C→S setting changes), recorded on the code before the family got its models (Phase 4 lane L3, commit A
// of the per-family recipe, docs/packets/recipe.md).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// UpdatePropInteractionState 0xFD (no sub), as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/UpdatePropInteractionState/World-Animation.hex</c>: a simple animation (behaviour 0) to
    ///     open and to close a prop (Game/Fixtures/PropAnimations.Send), and nothing for a prop without a set;</item>
    ///   <item><c>World-Effect.hex</c>: a composite effect (behaviour 1) on and off for one viewer (PropEffects.Send), and
    ///     nothing for a prop without an effect;</item>
    ///   <item><c>World-Launch.hex</c>: a Fireworks Emitter launched twice for two viewers (PropEffects.Launch; the value
    ///     flips 0 / 1), the first viewer's packets then the second's;</item>
    ///   <item><c>Request.txt</c>: settings changes (behaviour 2 {u64 prop, u32 behaviour, i32 key hash, i32 value,
    ///     state rest}) fed through the receive path (PropSettings.Change): another behaviour, a prop that is not placed,
    ///     an exactly 20-byte and an over-long body, a short and an empty body; per case the packets the sender is sent
    ///     (none) and the lines PropSettings logs (what it read). A placed prop needs the client's site-game tables,
    ///     which the tests do not ship.</item>
    /// </list>
    /// </summary>
    public sealed class UpdatePropInteractionStateGoldenTests
    {
        private const ulong Owner = 0x7D40_0001, Stranger = 0x7D40_0002;
        private const ulong Prop = 0x7D4F_0001, Missing = 0x7D4F_0099;
        private const uint AnimatedProp = 0x7D41, StillProp = 0x7D42, LitProp = 0x7D43, DarkProp = 0x7D44, Emitter = 0x7D45;

        [Fact]
        public void World_Animation_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession viewer = world.Session(Owner, "Viewer");
            lock (PropAnimations.SetByPropForTests)
            {
                PropAnimations.SetByPropForTests[AnimatedProp] = 3;
                PropAnimations.SetByPropForTests[StillProp] = 0;
            }
            try
            {
                Assert.True(PropAnimations.Send(viewer.Player, AnimatedProp, Prop, PropAnimations.Open));
                Assert.True(PropAnimations.Send(viewer.Player, AnimatedProp, Prop, PropAnimations.Close));
                Assert.False(PropAnimations.Send(viewer.Player, StillProp, Prop, PropAnimations.Open));
                Golden.MatchPackets("Packets/UpdatePropInteractionState/World-Animation", FakeWorld.Drain(viewer),
                    "UpdatePropInteractionState 0xFD behaviour 0 (simple animation) open and close (UpdatePropInteractionStateGoldenTests).");
            }
            finally
            {
                lock (PropAnimations.SetByPropForTests)
                {
                    PropAnimations.SetByPropForTests.Remove(AnimatedProp);
                    PropAnimations.SetByPropForTests.Remove(StillProp);
                }
            }
        }

        [Fact]
        public void World_Effect_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession viewer = world.Session(Owner, "Viewer");
            Dictionary<uint, (uint Set, int On)> before = PropEffects.ByPropForTests;
            PropEffects.ByPropForTests = new Dictionary<uint, (uint Set, int On)> { [LitProp] = (3, 1) };
            try
            {
                PropEffects.Send(viewer.Player, LitProp, Prop);
                PropEffects.Send(viewer.Player, LitProp, Prop, on: false);
                PropEffects.Send(viewer.Player, DarkProp, Prop);
                Golden.MatchPackets("Packets/UpdatePropInteractionState/World-Effect", FakeWorld.Drain(viewer),
                    "UpdatePropInteractionState 0xFD behaviour 1 (composite effect) on and off (UpdatePropInteractionStateGoldenTests).");
            }
            finally
            {
                PropEffects.ByPropForTests = before;
            }
        }

        [Fact]
        public void World_Launch_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession first = world.Session(Owner, "First"), second = world.Session(Stranger, "Second");
            Dictionary<uint, uint> before = PropEffects.OneShotsForTests;
            PropEffects.OneShotsForTests = new Dictionary<uint, uint> { [Emitter] = 129 };
            try
            {
                PropEffects.Launch(new[] { first.Player, second.Player }, Emitter, Prop);
                PropEffects.Launch(new[] { first.Player, second.Player }, Emitter, Prop);
                PropEffects.Launch(new[] { first.Player, second.Player }, DarkProp, Prop);
                Golden.MatchPackets("Packets/UpdatePropInteractionState/World-Launch",
                    FakeWorld.Drain(first).Concat(FakeWorld.Drain(second)).ToList(),
                    "UpdatePropInteractionState 0xFD behaviour 1, a Fireworks Emitter launched twice for two viewers (UpdatePropInteractionStateGoldenTests).");
            }
            finally
            {
                PropEffects.OneShotsForTests = before;
            }
        }

        /// <summary>A settings change {u64 prop, u32 behaviour, i32 key hash, i32 value, state rest} as the client sends it.</summary>
        private static byte[] Change(ulong prop, uint behaviour, string key, int value, int extra = 17)
        {
            byte[] body = Wire.Write(w =>
            {
                w.Write(prop);
                w.Write(behaviour);
                w.Write(PropSettings.KeyHash(key));
                w.Write(value);
                w.Write(uint.MaxValue);
                w.Write(0ul);
                w.Write(0u);
                w.Write(0u);
                w.Write((byte)0);
            });
            return body.Take(Math.Min(body.Length, 20 + extra)).ToArray();
        }

        [Fact]
        public void Request_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession owner = world.Session(Owner, "Owner");
            var log = new StringBuilder();
            void Case(string name, byte[] body, bool dropped = false)
            {
                byte[] wire = ZoneWire.Of(ZoneMessageOpcode.UpdatePropInteractionState, body);
                List<string> lines = LogLines.During(typeof(PropSettings).FullName, () =>
                {
                    if (dropped)
                        FakeWorld.FeedUnchecked(owner, wire);
                    else
                        FakeWorld.Feed(owner, wire);
                });
                List<byte[]> sent = FakeWorld.Drain(owner);
                log.Append($"{name}: sent {sent.Count}");
                foreach (byte[] p in sent)
                    log.Append(' ').Append(Convert.ToHexString(p));
                foreach (string line in lines)
                    log.Append(" | ").Append(line);
                log.Append('\n');
            }
            // A placed prop's settings need the client's site-game tables (PropSettings.SettingsOf asks InstancedGames
            // first), which the tests do not ship: the cases stop before that (another behaviour, a prop that is not
            // placed), and the lines PropSettings logs show what it read.
            Case("other-behaviour", Change(Prop, 1, PropSettings.IfValue, 7));
            Case("other-behaviour-over-long", Change(Prop, 5, PropSettings.IfValue, 8).Concat(new byte[] { 1, 2, 3, 4, 5 }).ToArray());
            Case("unknown-prop", Change(Missing, 2, PropSettings.IfValue, 7));
            Case("zero-prop", Change(0, 2, PropSettings.IfCompare, -1));
            Case("exactly-20", Change(Missing, 2, PropSettings.IfValue, 11, extra: 0));
            Case("over-long", Change(Missing, 2, PropSettings.IfValue, 12).Concat(new byte[] { 1, 2, 3, 4, 5 }).ToArray());
            Case("short", Change(Missing, 2, PropSettings.IfValue, 13).Take(19).ToArray(), dropped: true);
            Case("empty", Array.Empty<byte>(), dropped: true);
            Golden.MatchText("Packets/UpdatePropInteractionState/Request", log.ToString(),
                "UpdatePropInteractionState 0xFD settings changes through the receive path: packets sent, PropSettings' log lines (UpdatePropInteractionStateGoldenTests).");
        }

        /// <summary>
        /// The request model reads leniently (Phase 4 lane L3, commit B): the four fields and the rest as its tail; a body
        /// shorter than the fields is Truncated with every byte in the tail (the server ignores it, as the old reader did).
        /// </summary>
        [Fact]
        public void RequestModel_ReadsTheFields_AndKeepsTheRest()
        {
            byte[] full = Change(Missing, 2, PropSettings.IfValue, -5);
            Assert.True(ZoneMessage.TryRead(full, out UpdatePropInteractionStateRequest m));
            Assert.False(m.Truncated);
            Assert.Equal((Missing, 2u, PropSettings.KeyHash(PropSettings.IfValue), -5), (m.Prop, m.Behaviour, m.Key, m.Value));
            Assert.Equal(full.Skip(UpdatePropInteractionStateRequest.FieldsSize).ToArray(), m.Tail);
            Assert.Equal(full, Wire.Write(m));

            Assert.True(ZoneMessage.TryRead(full.Take(UpdatePropInteractionStateRequest.FieldsSize).ToArray(), out m));
            Assert.False(m.Truncated);
            Assert.Empty(m.Tail);

            byte[] shortBody = full.Take(UpdatePropInteractionStateRequest.FieldsSize - 1).ToArray();
            Assert.True(ZoneMessage.TryRead(shortBody, out m));
            Assert.True(m.Truncated);
            Assert.Equal((0ul, 0u, 0, 0), (m.Prop, m.Behaviour, m.Key, m.Value));
            Assert.Equal(shortBody, m.Tail);
        }

        /// <summary>The receive path hands a request to its typed handler, and a short one never reaches PropSettings.</summary>
        [Fact]
        public void Request_IsBoundToItsModel()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession owner = world.Session(Owner, "Owner");
            byte[] wire = ZoneWire.Of(ZoneMessageOpcode.UpdatePropInteractionState, Change(Missing, 9, PropSettings.IfValue, 3));
            ZoneDispatch<WorldSession> d = ZoneMessageManager.Instance.Dispatcher.Decode(owner, wire, Direction.ToServer);
            Assert.Equal(ZoneDispatchOutcome.Message, d.Outcome);
            Assert.IsType<UpdatePropInteractionStateRequest>(d.Message);
            List<string> lines = LogLines.During(typeof(PropSettings).FullName,
                () => FakeWorld.FeedUnchecked(owner, ZoneWire.Of(ZoneMessageOpcode.UpdatePropInteractionState, new byte[19])));
            Assert.Empty(lines);
        }
    }
}
