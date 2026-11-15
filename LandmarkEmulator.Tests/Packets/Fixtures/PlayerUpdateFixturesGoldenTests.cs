// PlayerUpdateFixturesGoldenTests.cs: the send-site goldens of two more PlayerUpdate 0x26 subs the Fixtures lane owns,
// InteractionInfoReply 0x6A and ManagedObject 0x4D, recorded on the code before they got their new-form models (Phase 4
// lane L3, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// PlayerUpdate 0x26 subs of Game/Fixtures/Props, as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/PlayerUpdate/L3-InteractionInfoReply.hex</c>: Props.SendInteractionInfo for a readable
    ///     sign (interactable, outlined, the interaction cursor), a placed prop that does nothing and an unknown guid
    ///     (type 0), then nothing for an empty list;</item>
    ///   <item><c>L3-ManagedObject.hex</c>: ManagedObject (0x4D) {u64 object, u64 old manager = the viewer, u64 new
    ///     manager 0} that releases a moving platform part right after its spawn (Props' private ReleaseIfServerMoved),
    ///     and nothing for a part that is not a platform.</item>
    /// </list>
    /// </summary>
    public sealed class PlayerUpdateFixturesGoldenTests
    {
        private const ulong Viewer = 0x7D90_0001;
        private const ulong Sign = 0x7D9F_0001, Plain = 0x7D9F_0002, Missing = 0x7D9F_0099, Platform = 0x7D9F_0003;
        private const uint PlainProp = 0x7D91, Spawner = 0x7D92, PlatformPart = 1193, PlatformPack = 5;

        [Fact]
        public void InteractionInfoReply_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession viewer = world.Session(Viewer, "Viewer");
            uint signProp = ((HashSet<uint>)Private.Field(typeof(Props), "textProps")).Min();
            Props.PlacedProp sign = PlacedProps.PlaceOwned(Sign, signProp, 0x7D90_0002, new Vector3(1f, 2f, 3f));
            sign.Text = "Welcome";
            Props.PlacedProp plain = PlacedProps.PlaceOwned(Plain, PlainProp, 0x7D90_0002, new Vector3(4f, 2f, 3f));
            lock (StoryTools.KindCacheForTests)
                StoryTools.KindCacheForTests[PlainProp] = null;
            Dictionary<uint, uint> chests = Chests.ChestPropsForTests;
            Chests.ChestPropsForTests = new Dictionary<uint, uint>();   // no chest props (Chests' cache of the PropDefs table)
            try
            {
                Props.SendInteractionInfo(viewer.Player, new[] { Sign, Plain, Missing });
                Props.SendInteractionInfo(viewer.Player, Array.Empty<ulong>());
                Golden.MatchPackets("Packets/PlayerUpdate/L3-InteractionInfoReply", FakeWorld.Drain(viewer),
                    "PlayerUpdate 0x26 sub 0x6A InteractionInfoReply: a sign, a plain prop, an unknown guid (PlayerUpdateFixturesGoldenTests).");
            }
            finally
            {
                PlacedProps.Remove(new[] { sign, plain });
                Chests.ChestPropsForTests = chests;
                lock (StoryTools.KindCacheForTests)
                    StoryTools.KindCacheForTests.Remove(PlainProp);
            }
        }

        [Fact]
        public void ManagedObject_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession viewer = world.Session(Viewer, "Viewer");
            GameTables.UseForTests(new KeyedClientTable<PropDefsRow>(new[] { new PropDefsRow { Id = Spawner, PlacementPackId = PlatformPack } }));
            Props.PlacedProp part = PlacedProps.PlaceOwned(Platform, PlatformPart, Viewer, new Vector3(1f, 2f, 3f));
            part.PackGroup = 0x7D93;
            part.PackSpawner = Spawner;
            Props.PlacedProp other = PlacedProps.PlaceOwned(Plain, PlainProp, Viewer, new Vector3(4f, 2f, 3f));
            try
            {
                Private.Call(typeof(Props), "ReleaseIfServerMoved", viewer, part);
                Private.Call(typeof(Props), "ReleaseIfServerMoved", viewer, other);
                Golden.MatchPackets("Packets/PlayerUpdate/L3-ManagedObject", FakeWorld.Drain(viewer),
                    "PlayerUpdate 0x26 sub 0x4D ManagedObject releasing a moving platform part (PlayerUpdateFixturesGoldenTests).");
            }
            finally
            {
                PlacedProps.Remove(new[] { part, other });
                GameTables.ResetForTests();
            }
        }
    }
}
