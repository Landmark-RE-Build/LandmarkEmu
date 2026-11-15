// ShowSystemMessageGoldenTests.cs: the send-site goldens of ShowSystemMessage 0x69, the first pilot family of the packet
// models (rewrite step W0.7, commit A: recorded on the code before the family got its model; docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Every send site of ShowSystemMessage 0x69 (the client's own system line: text id or key, [*name*] parameters),
    /// as whole wire packets, so the header counts too:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/ShowSystemMessage/World.hex</c>: the world's <see cref="SystemMessages"/> for each layout
    ///     branch (no parameter, one, several with a null name, a null value and empty strings; a key instead of a text id,
    ///     a null key) and <see cref="Chat.System"/>'s plain line (empty, null and non-ASCII text).</item>
    ///   <item><c>Golden/Packets/ShowSystemMessage/Social.hex</c>: the social service's builders (SocialServer
    ///     <c>ClientPackets.SystemMessage</c> / <c>SystemLine</c>), which hand the packet to the gateway whole.</item>
    /// </list>
    /// The world and the social service wrote the same layout by hand; <see cref="WorldAndSocialService_WriteTheSameLine"/>
    /// pins that they agree.
    /// </summary>
    public sealed class ShowSystemMessageGoldenTests
    {
        private const ulong Guid = 0x7D20_0001;

        [Fact]
        public void World_SendSites_MatchTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Systemist");
            SystemMessages.Show(player.Player, 560744);
            SystemMessages.Show(player.Player, 560713, ("player", "Robin"));
            SystemMessages.Show(player.Player, 9503, ("player", "Robin"), (null, "value only"), ("name only", null), ("", ""));
            SystemMessages.ShowKey(player.Player, "UI.FriendRequestInvalidName");
            SystemMessages.ShowKey(player.Player, null, ("player", "Marian"));
            SystemMessages.ShowKey(player.Player, "UI.SomeKey", ("a", "1"), ("b", "2"));
            Chat.System(player.Player, "There is no player named Nobody.");
            Chat.System(player.Player, "");
            Chat.System(player.Player, null);
            Chat.System(player.Player, "Grüße ✓");
            Golden.MatchPackets("Packets/ShowSystemMessage/World", FakeWorld.Drain(player),
                "ShowSystemMessage 0x69 from the world (SystemMessages.Show / ShowKey, Chat.System), one packet per call (ShowSystemMessageGoldenTests).");
        }

        [Fact]
        public void SocialService_SendSites_MatchTheGolden()
        {
            var packets = new List<byte[]>
            {
                Social.SystemMessage(ClientPackets.FriendYourselfText),
                Social.SystemMessage(ClientPackets.FriendRemovedText, ("player", "Marian")),
                Social.SystemMessage(9503, ("player", "Marian"), (null, "value only"), ("name only", null), ("", "")),
                Social.SystemLine("Your friends list is full."),
                Social.SystemLine(""),
                Social.SystemLine(null),
                Social.SystemLine("Grüße ✓"),
            };
            Golden.MatchPackets("Packets/ShowSystemMessage/Social", packets,
                "ShowSystemMessage 0x69 from the social service (ClientPackets.SystemMessage / SystemLine), whole packets (ShowSystemMessageGoldenTests).");
        }

        /// <summary>Both processes write the same line for the same text and parameters.</summary>
        [Fact]
        public void WorldAndSocialService_WriteTheSameLine()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Systemist");
            Chat.System(player.Player, "The same line.");
            SystemMessages.Show(player.Player, ClientPackets.FriendRemovedText, ("player", "Marian"));
            List<byte[]> fromWorld = FakeWorld.Drain(player);
            Assert.Equal(2, fromWorld.Count);
            Assert.Equal(Social.SystemLine("The same line."), fromWorld[0]);
            Assert.Equal(Social.SystemMessage(ClientPackets.FriendRemovedText, ("player", "Marian")), fromWorld[1]);
        }

        /// <summary>
        /// The model's packet keeps the legacy opcode as its name (ZonePacket.Opcode: the send path's opcode checks and log
        /// lines), and FakeWorld.Outgoing shows it as the legacy send queued it.
        /// </summary>
        [Fact]
        public void TheModelsPacket_KeepsItsLegacyOpcode()
        {
            ZonePacket packet = ZonePacket.Of(ShowSystemMessage.Of(558682, "", ("message", "x")));
            Assert.Equal(ZoneMessageOpcode.ShowSystemMessage, packet.Opcode);
            Assert.Equal(new byte[] { 0x69, 0x00 }, packet.Header);

            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Systemist");
            Chat.System(player.Player, "x");
            (ZoneMessageOpcode opcode, byte[] body) = Assert.Single(FakeWorld.Outgoing(player));
            Assert.Equal(ZoneMessageOpcode.ShowSystemMessage, opcode);
            Assert.Equal(packet.Data, body);
        }

        /// <summary>The social service's packets as the gateway gets them (SocialHub.SendTo: the model's whole wire packet).</summary>
        private static class Social
        {
            public static byte[] SystemMessage(uint textId, params (string Name, string Value)[] parameters)
                => LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(ClientPackets.SystemMessage(textId, parameters));

            public static byte[] SystemLine(string message) => LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(ClientPackets.SystemLine(message));
        }
    }
}
