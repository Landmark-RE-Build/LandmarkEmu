// PlayerUpdateRequestGoldenTests.cs: the request goldens of the PlayerUpdate 0x26 subs the client sends and lane L10's
// handler file reads (Network/Handlers/Characters/PlayerUpdateHandler.cs), recorded on the code before the subs moved
// onto their models (rewrite Phase 4 lane L10, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// PlayerUpdate 0x26 (u32 sub) client requests fed through the receive path: each
    /// <c>Golden/Packets/PlayerUpdate/L10-World-Request-&lt;case&gt;.hex</c> holds what the sender is sent, and
    /// <c>L10-World-Request-&lt;case&gt;-Observer.hex</c> what another player on the landscape is sent. Cases per sub: a
    /// well-formed body, and where the old reader went on with a short or longer body, those too: RemoveTemporaryAppearance
    /// 0x0A (with and without a temporary look), RequestStripEffect 0x18, PreferredLanguages 0x1A, ReadyToReviveResponse
    /// 0x3D, SafeEject 0x4C, FullCharacterDataRequest 0x5E (another player, self, unknown), InteractionInfoRequest 0x69,
    /// Loading 0x6C (up, down, empty), BindingCustomization 0x71, EmoteStringById 0x77 (a relayed text and another),
    /// SetPlayerBio 0x80.
    /// </summary>
    public sealed class PlayerUpdateRequestGoldenTests
    {
        private const ulong SenderGuid = 0x7D80_0A01, ObserverGuid = 0x7D80_0A02;

        public static IEnumerable<object[]> Requests => new[]
        {
            "RemoveTemporaryAppearance", "RemoveTemporaryAppearanceNone", "RemoveTemporaryAppearanceEmpty",
            "StripEffect", "StripEffectShort", "StripEffectTrailing",
            "Languages", "LanguagesShort", "LanguagesTrailing",
            "ReviveResponse", "ReviveResponseEmpty",
            "SafeEject", "SafeEjectEmpty", "SafeEjectTrailing",
            "FullData", "FullDataSelf", "FullDataUnknown", "FullDataTrailing",
            "InteractionInfo", "InteractionInfoNone", "InteractionInfoShortList",
            "LoadingUp", "LoadingDown", "LoadingEmpty", "LoadingTrailing",
            "Bindings", "BindingsEmpty",
            "EmoteText", "EmoteTextOther", "EmoteTextShort",
            "Bio", "BioTrailing",
        }.Select(c => new object[] { c });

        private static byte[] Wire(uint sub, byte[] body)
            => new byte[] { 0x26, 0x00 }.Concat(BitConverter.GetBytes(sub)).Concat(body).ToArray();

        private static byte[] Bytes(params object[] values)
        {
            var w = new GamePacketWriter();
            foreach (object v in values)
                switch (v)
                {
                    case byte b: w.Write(b); break;
                    case uint u: w.Write(u); break;
                    case ulong l: w.Write(l); break;
                    case string s: w.Write(s); break;
                    case byte[] raw: foreach (byte r in raw) w.Write(r); break;
                }
            return w.ToArray();
        }

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            // FullCharacterDataRequest's LightweightToFullPc asks for the guild tag, which loads the guild list from the
            // test database once; it goes back to unloaded afterwards, so later tests see it as before.
            object guilds = LandmarkEmulator.WorldServer.Game.Social.Guilds.GuildsForTests;
            WorldSession sender = world.Session(SenderGuid, "Sender");
            WorldSession observer = world.Session(ObserverGuid, "Observer");
            PlayerManager.PlayersForTests.Add(sender.Player);
            PlayerManager.PlayersForTests.Add(observer.Player);
            if (name is "RemoveTemporaryAppearance" or "RemoveTemporaryAppearanceEmpty")
                sender.Player.TemporaryAppearanceModel = 0x7D0A;
            byte[] trailing = { 0xEE, 0xEE };
            try
            {
                byte[] wire = name switch
                {
                    "RemoveTemporaryAppearance" or "RemoveTemporaryAppearanceNone" => Wire(0x0A, Bytes(SenderGuid)),
                    "RemoveTemporaryAppearanceEmpty" => Wire(0x0A, Array.Empty<byte>()),
                    "StripEffect" => Wire(0x18, Bytes(0x7D18u)),
                    "StripEffectShort" => Wire(0x18, new byte[] { 0x18, 0x7D }),
                    "StripEffectTrailing" => Wire(0x18, Bytes(0x7D18u, trailing)),
                    "Languages" => Wire(0x1A, Bytes(SenderGuid, 0x5u)),
                    "LanguagesShort" => Wire(0x1A, Bytes(SenderGuid, (byte)5)),
                    "LanguagesTrailing" => Wire(0x1A, Bytes(SenderGuid, 0x3u, trailing)),
                    "ReviveResponse" => Wire(0x3D, Bytes((byte)1, SenderGuid)),
                    "ReviveResponseEmpty" => Wire(0x3D, Array.Empty<byte>()),
                    "SafeEject" => Wire(0x4C, new byte[] { 1 }),
                    "SafeEjectEmpty" => Wire(0x4C, Array.Empty<byte>()),
                    "SafeEjectTrailing" => Wire(0x4C, new byte[] { 1, 0xEE }),
                    "FullData" => Wire(0x5E, Bytes(ObserverGuid)),
                    "FullDataSelf" => Wire(0x5E, Bytes(SenderGuid)),
                    "FullDataUnknown" => Wire(0x5E, Bytes(0x7D80_0AFFul)),
                    "FullDataTrailing" => Wire(0x5E, Bytes(ObserverGuid, trailing)),
                    "InteractionInfo" => Wire(0x69, Bytes(2u, ObserverGuid, 0x7D80_0AFFul)),
                    "InteractionInfoNone" => Wire(0x69, Bytes(0u)),
                    "InteractionInfoShortList" => Wire(0x69, Bytes(3u, ObserverGuid, (byte)1)),
                    "LoadingUp" => Wire(0x6C, new byte[] { 1 }),
                    "LoadingDown" => Wire(0x6C, new byte[] { 0 }),
                    "LoadingEmpty" => Wire(0x6C, Array.Empty<byte>()),
                    "LoadingTrailing" => Wire(0x6C, new byte[] { 1, 0xEE }),
                    "Bindings" => Wire(0x71, Bytes(1u, 0x20u, 0x41u)),
                    "BindingsEmpty" => Wire(0x71, Array.Empty<byte>()),
                    "EmoteText" => Wire(0x77, Bytes(SenderGuid, 572086u)),
                    "EmoteTextOther" => Wire(0x77, Bytes(SenderGuid, 0x7D77u)),
                    "EmoteTextShort" => Wire(0x77, new byte[] { 0x77, 0x7D }),
                    "Bio" => Wire(0x80, Bytes("Builder of bridges.")),
                    _ => Wire(0x80, Bytes("Builder of bridges.", trailing)),
                };
                FakeWorld.FeedUnchecked(sender, wire);
                Golden.MatchPackets($"Packets/PlayerUpdate/L10-World-Request-{name}", FakeWorld.Drain(sender),
                    "PlayerUpdate 0x26 client request fed through the receive path: what the sender is sent (PlayerUpdateRequestGoldenTests).");
                Golden.MatchPackets($"Packets/PlayerUpdate/L10-World-Request-{name}-Observer", FakeWorld.Drain(observer),
                    "The same request: what another player on the landscape is sent (PlayerUpdateRequestGoldenTests).");
                // The state the request changed, where it keeps one.
                if (name.StartsWith("Languages"))
                    Assert.Equal(name switch { "Languages" => 5u, "LanguagesTrailing" => 3u, _ => 0u }, sender.Player.PreferredLanguages);
                if (name.StartsWith("RemoveTemporaryAppearance"))
                    Assert.Equal(0u, sender.Player.TemporaryAppearanceModel);
            }
            finally
            {
                PlayerManager.PlayersForTests.Remove(sender.Player);
                PlayerManager.PlayersForTests.Remove(observer.Player);
                LandmarkEmulator.WorldServer.Game.Social.Guilds.GuildsForTests = guilds;
            }
        }
    }
}
