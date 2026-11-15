// StoryToolsPropStateGoldenTests.cs: the send-site goldens of the story tools' prop states (UpdatePropInteractionState
// 0xFD, behaviour 2: Logic Filter lights, Counting Node / Scoreboard numbers), recorded on the code before its sends used
// the family's model (rewrite Phase 4 lane L6, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <see cref="StoryTools"/>' prop states as whole wire packets, in <c>Golden/Packets/UpdatePropInteractionState/</c>:
    /// <list type="bullet">
    ///   <item><c>L6-World-Flush.hex</c>: the queued states sent once per tick (FlushStates) to the viewers in range, the
    ///     first viewer's packets, then the second's (both near the props), then a third's (500 away, by the last state
    ///     only): a Counting Node's setting change outside Play Mode (SettingChanged: its Starting Count within its
    ///     Max), a key the story tools do not show (nothing), a state queued twice (the later value), one queued next to
    ///     the third viewer, and a second flush with nothing queued.</item>
    ///   <item><c>L6-World-SendStateTo.hex</c>: a prop coming into a player's view (SendStateTo): a Counting Node and a
    ///     Scoreboard whose site is not playing (their Starting Count), a Logic Filter and an unknown prop then (nothing);
    ///     in Play Mode a Counting Node (its running count), a Logic Filter (its two lights) and another prop
    ///     (nothing).</item>
    /// </list>
    /// </summary>
    public sealed class StoryToolsPropStateGoldenTests
    {
        private const ulong First = 0xFD60_0001, Second = 0xFD60_0002, Distant = 0xFD60_0003;
        private const ulong Counter = 0xFD6F_0001, Board = 0xFD6F_0002, Filter = 0xFD6F_0003, Missing = 0xFD6F_0099;
        private const ulong Queued = 0xFD6F_0010, Far = 0xFD6F_0011;
        private const ulong RunningCounter = 0xFD6F_0021, RunningFilter = 0xFD6F_0022, RunningPlain = 0xFD6F_0023;
        private const uint PlainProp = 0xFD64;

        /// <summary>A saved prop setting (PropSettings' private values, as a player's window saves them).</summary>
        private static IDictionary SavedValues => (IDictionary)Private.Field(typeof(PropSettings), "values");

        [Fact]
        public void World_Flush_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession first = world.Session(First, "First"), second = world.Session(Second, "Second"),
                distant = world.Session(Distant, "Distant");
            Vector3 at = new(10f, 20f, 30f);
            first.LastPositionForTests = at;
            second.LastPositionForTests = at + new Vector3(2f, 0f, 0f);
            distant.LastPositionForTests = at + new Vector3(500f, 0f, 0f);
            // The tick sends to the online players in the prop's zone (PlayerManager's list; FakeWorld resets it).
            foreach (WorldSession s in new[] { first, second, distant })
                PlayerManager.PlayersForTests.Add(s.Player);
            Dictionary<uint, PropSettings.Definition> settings = PropSettings.DefinitionsForTests;
            PropSettings.DefinitionsForTests ??= new Dictionary<uint, PropSettings.Definition>();
            uint zone = first.Player.ZoneId;
            var placed = new List<Props.PlacedProp> { PlacedProps.PlaceOwned(Counter, StoryTools.CountingNodeProp, First, at, zone) };
            try
            {
                SavedValues[(Counter, StoryTools.CounterCurrent)] = 5f;
                SavedValues[(Counter, StoryTools.CounterMax)] = 9f;
                StoryTools.SettingChanged(Counter, StoryTools.CounterCurrent);
                StoryTools.SettingChanged(Counter, PropSettings.IfValue);
                Private.Call(typeof(StoryTools), "QueueState", zone, at, Queued, StoryTools.LogicGateA, 1u);
                Private.Call(typeof(StoryTools), "QueueState", zone, at, Queued, StoryTools.LogicGateA, 0u);
                Private.Call(typeof(StoryTools), "QueueState", zone, at, Queued, StoryTools.LogicGateB, 1u);
                Private.Call(typeof(StoryTools), "QueueState", zone, at + new Vector3(500f, 0f, 0f), Far, StoryTools.LogicGateA, 1u);
                Private.Call(typeof(StoryTools), "FlushStates");
                Private.Call(typeof(StoryTools), "FlushStates");
                Golden.MatchPackets("Packets/UpdatePropInteractionState/L6-World-Flush",
                    FakeWorld.Drain(first).Concat(FakeWorld.Drain(second)).Concat(FakeWorld.Drain(distant)).ToList(),
                    "UpdatePropInteractionState 0xFD behaviour 2, the story tools' queued prop states for three viewers (StoryToolsPropStateGoldenTests).");
            }
            finally
            {
                SavedValues.Remove((Counter, StoryTools.CounterCurrent));
                SavedValues.Remove((Counter, StoryTools.CounterMax));
                PlacedProps.Remove(placed);
                PropSettings.DefinitionsForTests = settings;
            }
        }

        [Fact]
        public void World_SendStateTo_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession viewer = world.Session(First, "Viewer");
            Dictionary<uint, PropSettings.Definition> settings = PropSettings.DefinitionsForTests;
            PropSettings.DefinitionsForTests ??= new Dictionary<uint, PropSettings.Definition>();
            Vector3 at = viewer.Player.Position;
            var placed = new List<Props.PlacedProp>
            {
                PlacedProps.PlaceOwned(Counter, StoryTools.CountingNodeProp, First, at, viewer.Player.ZoneId),
                PlacedProps.PlaceOwned(Board, StoryTools.ScoreboardProp, First, at, viewer.Player.ZoneId),
                PlacedProps.PlaceOwned(Filter, StoryTools.LogicFilterProp, First, at, viewer.Player.ZoneId),
            };
            // The running props' animation sets (none: the client tables are not in the tests).
            lock (PropAnimations.SetByPropForTests)
            {
                PropAnimations.SetByPropForTests[StoryTools.LogicFilterProp] = 0;
                PropAnimations.SetByPropForTests[PlainProp] = 0;
            }
            IDictionary sites = (IDictionary)Private.Field(typeof(StoryTools), "sites");
            object sync = Private.Field(typeof(StoryTools), "sync");
            const ulong claim = 0xFD6C_0001;
            try
            {
                SavedValues[(Counter, StoryTools.CounterCurrent)] = 12f;
                SavedValues[(Counter, StoryTools.CounterMax)] = 30f;
                StoryTools.SendStateTo(viewer.Player, Counter);
                StoryTools.SendStateTo(viewer.Player, Board);
                StoryTools.SendStateTo(viewer.Player, Filter);
                StoryTools.SendStateTo(viewer.Player, Missing);

                object site = Activator.CreateInstance(Private.Nested(typeof(StoryTools), "Site"), nonPublic: true)!;
                Set(site, "ClaimId", claim);
                Set(site, "Zone", viewer.Player.ZoneId);
                var props = (IDictionary)site.GetType().GetField("Props")!.GetValue(site)!;
                props[RunningCounter] = Running(RunningCounter, StoryTools.CountingNodeProp, r => Set(r, "Count", 7));
                props[RunningFilter] = Running(RunningFilter, StoryTools.LogicFilterProp, r => { Set(r, "Cog1", true); Set(r, "Cog2", false); });
                props[RunningPlain] = Running(RunningPlain, PlainProp, _ => { });
                lock (sync)
                    sites[claim] = site;
                StoryTools.SendStateTo(viewer.Player, RunningCounter);
                StoryTools.SendStateTo(viewer.Player, RunningFilter);
                StoryTools.SendStateTo(viewer.Player, RunningPlain);
                Golden.MatchPackets("Packets/UpdatePropInteractionState/L6-World-SendStateTo", FakeWorld.Drain(viewer),
                    "UpdatePropInteractionState 0xFD behaviour 2, a prop's story state for a player it comes into view of (StoryToolsPropStateGoldenTests).");
            }
            finally
            {
                lock (sync)
                    sites.Remove(claim);
                lock (PropAnimations.SetByPropForTests)
                {
                    PropAnimations.SetByPropForTests.Remove(StoryTools.LogicFilterProp);
                    PropAnimations.SetByPropForTests.Remove(PlainProp);
                }
                SavedValues.Remove((Counter, StoryTools.CounterCurrent));
                SavedValues.Remove((Counter, StoryTools.CounterMax));
                PlacedProps.Remove(placed);
                PropSettings.DefinitionsForTests = settings;
            }
        }

        /// <summary>A prop's Play Mode state (StoryTools' private Running), off, with <paramref name="setup"/> applied.</summary>
        private static object Running(ulong guid, uint propId, Action<object> setup)
        {
            object r = Activator.CreateInstance(Private.Nested(typeof(StoryTools), "Running"), nonPublic: true)!;
            Set(r, "Guid", guid);
            Set(r, "PropId", propId);
            setup(r);
            return r;
        }

        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public)!.SetValue(target, value);
    }
}
