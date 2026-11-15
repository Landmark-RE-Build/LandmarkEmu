// PlayerUpdatePropTextGoldenTests.cs: the send-site goldens of two PlayerUpdate 0x26 subs the Fixtures lane owns,
// DisplayPropText 0x79 and UpdatePropName 0x7C, recorded on the code before they got their models (Phase 4 lane L3,
// commit A of the per-family recipe, docs/packets/recipe.md).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// PlayerUpdate 0x26 subs of Game/Fixtures/Props, as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/PlayerUpdate/L3-DisplayPropText-To.hex</c>: DisplayPropText (0x79) to one player
    ///     (Props.DisplayTextTo): plain text, a question (mode 4, Yes / No), an empty text (nothing sent);</item>
    ///   <item><c>L3-DisplayPropText-By.hex</c>: DisplayPropText to the players near a spot (Props.DisplayTextBy): a
    ///     player in range gets it, one out of range and one on another landscape do not (each player's packets in
    ///     turn);</item>
    ///   <item><c>L3-UpdatePropName.txt</c>: the UpdatePropName (0x7C) bodies (hex, one per line) {u64 prop, str name} of Props' builder
    ///     (a name, an empty one, none), as bodies: the builder is private and its senders need the build menu's state.</item>
    /// </list>
    /// </summary>
    public sealed class PlayerUpdatePropTextGoldenTests
    {
        private const ulong Near = 0x7D70_0001, Away = 0x7D70_0002, Elsewhere = 0x7D70_0003;
        private const ulong Speaker = 0x7D7F_0001;

        [Fact]
        public void DisplayTextTo_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Near, "Reader");
            Props.DisplayTextTo(player.Player, Speaker, "Hello <b>there</b>", 4, 6);
            Props.DisplayTextTo(player.Player, Speaker, "Open the gate?", 4, 0, questionId: 0x7D7E_0001);
            Props.DisplayTextTo(player.Player, Speaker, "", 2, 3);
            Golden.MatchPackets("Packets/PlayerUpdate/L3-DisplayPropText-To", FakeWorld.Drain(player),
                "PlayerUpdate 0x26 sub 0x79 DisplayPropText to one player: plain, a question, empty (PlayerUpdatePropTextGoldenTests).");
        }

        [Fact]
        public void DisplayTextBy_MatchesTheGolden()
        {
            using var scene = new TickScene();
            Vector3 at = TickScene.GroundCentre;
            WorldSession near = scene.AddPlayer(Near, "Near", at + new Vector3(10f, 0f, 0f));
            WorldSession away = scene.AddPlayer(Away, "Away", at + new Vector3(80f, 0f, 0f));
            WorldSession elsewhere = scene.World.Session(Elsewhere, "Elsewhere");
            WorldSession[] players = { near, away, elsewhere };
            foreach (WorldSession p in players)
                FakeWorld.Drain(p);
            Props.DisplayTextBy(Speaker, TickScene.Zone, at, "Welcome", 5, 8);
            Golden.MatchPackets("Packets/PlayerUpdate/L3-DisplayPropText-By", players.SelectMany(FakeWorld.Drain).ToList(),
                "PlayerUpdate 0x26 sub 0x79 DisplayPropText to the players near a spot (PlayerUpdatePropTextGoldenTests).");
        }

        /// <summary>The builder's body; it returns bytes before the family's move and a model after it.</summary>
        private static byte[] NameBody(ulong guid, string name)
            => Private.Call(typeof(Props), "PropNameUpdate", guid, name) switch
            {
                byte[] body => body,
                IWritable model => Wire.Write(model),
                var other => throw new InvalidOperationException($"PropNameUpdate returned {other?.GetType().Name ?? "null"}"),
            };

        [Fact]
        public void UpdatePropName_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            string bodies = string.Join("\n", new[] { NameBody(Speaker, "My Fine Chair"), NameBody(Speaker, ""), NameBody(Speaker, null) }
                .Select(Convert.ToHexString)) + "\n";
            Golden.MatchText("Packets/PlayerUpdate/L3-UpdatePropName", bodies,
                "PlayerUpdate 0x26 sub 0x7C UpdatePropName bodies of Props' builder: a name, empty, none (PlayerUpdatePropTextGoldenTests).");
        }
    }
}
