// PreferencePacketGoldenTests.cs: PreferencePacket 0x03 (the client's preference document): the server's send at login
// and what the server keeps from the client's document, recorded on the code before the family moved onto its models
// (rewrite Phase 5 wave D, lane L10, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// PreferencePacket 0x03: <c>Golden/Packets/PreferencePacket/World-Send-&lt;case&gt;.hex</c> holds what the player is
    /// sent at login (the live default, a stored document). The client's document is fed through the receive path; the
    /// server answers nothing, so those cases check what it keeps on the player (Game.Characters.Preferences.Handle).
    /// </summary>
    public sealed class PreferencePacketGoldenTests
    {
        private const ulong PlayerGuid = 0x7D80_0E01;

        private static readonly byte[] Document = Encoding.ASCII.GetBytes(
            "<Root Version=\"1.0\"><World/><Zone/><Client><UI><Chat><ChatWindows IsList=\"1\"><ChatWindow Top=\"10\" Left=\"20\" " +
            "Width=\"300\" Height=\"200\"/></ChatWindows></Chat><ActionBar AreActionBarsLocked=\"1\"/></UI></Client></Root>");

        public static IEnumerable<object[]> Sends => new[] { "Default", "Stored" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Sends))]
        public void World_Send_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(PlayerGuid, "Prefs");
            if (name == "Stored")
                player.Player.PreferenceXml = Document;
            Preferences.SendOwn(player.Player);
            Golden.MatchPackets($"Packets/PreferencePacket/World-Send-{name}", FakeWorld.Drain(player),
                "PreferencePacket 0x03 at login: what the player is sent (PreferencePacketGoldenTests).");
        }

        /// <summary>The client's document: {u32 kind, u32 length, characters}.</summary>
        private static byte[] Body(uint kind, int length, byte[] xml)
            => BitConverter.GetBytes(kind).Concat(BitConverter.GetBytes(length)).Concat(xml).ToArray();

        private static byte[] Wire(byte[] body) => ZoneWire.Of(ZoneMessageOpcode.PreferencePacket, body);

        /// <summary>
        /// The client's document fed through the receive path; the server answers nothing. A document that fails a check
        /// (kind, length field, size, the "&lt;Root" start), or a body too short for the kind and the length, leaves the
        /// player without one. A well-formed document equal to the one the player has is taken as it is (no save; a new
        /// document would start the background save, which needs a database).
        /// </summary>
        [Theory]
        [InlineData("Same")]
        [InlineData("WrongKind")]
        [InlineData("LengthTooLong")]
        [InlineData("LengthTooShort")]
        [InlineData("NegativeLength")]
        [InlineData("NotRoot")]
        [InlineData("TooSmall")]
        [InlineData("Oversized")]
        [InlineData("Short")]
        [InlineData("Empty")]
        public void World_Request_KeepsOnlyAWellFormedDocument(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(PlayerGuid, "Prefs");
            byte[] oversized = Encoding.ASCII.GetBytes("<Root>" + new string('x', Preferences.MaxLength));
            byte[] notRoot = Encoding.ASCII.GetBytes("<Toor Version=\"1.0\"/>");
            byte[] wire = name switch
            {
                "Same" => Wire(Body(Preferences.Kind, Document.Length, Document)),
                "WrongKind" => Wire(Body(2, Document.Length, Document)),
                "LengthTooLong" => Wire(Body(Preferences.Kind, Document.Length + 1, Document)),
                "LengthTooShort" => Wire(Body(Preferences.Kind, Document.Length - 1, Document)),
                "NegativeLength" => Wire(Body(Preferences.Kind, -1, Document)),
                "NotRoot" => Wire(Body(Preferences.Kind, notRoot.Length, notRoot)),
                "TooSmall" => Wire(Body(Preferences.Kind, 3, Encoding.ASCII.GetBytes("<Ro"))),
                "Oversized" => Wire(Body(Preferences.Kind, oversized.Length, oversized)),
                "Short" => Wire(new byte[] { 1, 0, 0, 0, 5, 0, 0 }),
                _ => Wire(Array.Empty<byte>()),
            };
            byte[] stored = name == "Same" ? (byte[])Document.Clone() : null;
            player.Player.PreferenceXml = stored;
            if (name is "Short" or "Empty")
                FakeWorld.FeedUnchecked(player, wire);
            else
                FakeWorld.Feed(player, wire);
            Assert.Same(stored, player.Player.PreferenceXml);
            Assert.Empty(FakeWorld.Drain(player));
        }
    }
}
