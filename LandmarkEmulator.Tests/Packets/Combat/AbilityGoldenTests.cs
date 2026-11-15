// AbilityGoldenTests.cs: the request and send-site goldens of the Ability family (Ability 0x27, u16 sub, both
// directions), recorded on the code before the family got its models (rewrite Phase 4 lane L9, commit A of the
// per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/Ability/</c> (the L9 slice, files <c>L9-*</c>):
    /// <list type="bullet">
    ///   <item><c>L9-World-Cast-&lt;case&gt;.hex</c>: what the caster is sent for the cast replies of
    ///     <see cref="Abilities"/> (CastSuccess 7, CastFail 6, AbilityEnd 5): a plain confirm, a tool swing (Enter, then
    ///     the Release 350 ms later), a weapon attack's Enter / Release pair, a charged release, a refusal, and an
    ///     unknown ability's cast fed through the receive path. The delayed sends are drained after the clock moved on.</item>
    ///   <item><c>L9-World-CasterInfo-&lt;case&gt;.hex</c>: CasterInfoReply 3 for a CasterInfoRequest 2 fed through the
    ///     receive path (<see cref="CasterInfo.Answer"/>): a captured reply (1098, 326's own branch, the travel 185), a weapon
    ///     combo id, an unknown id (the generic layout), and the unasked travel / friend-teleport replies.</item>
    ///   <item><c>L9-World-Buffs-&lt;case&gt;.hex</c>: EffectEnd 0xD, EffectStart 0xC and EffectInitialized 0x1C of
    ///     <see cref="Buffs"/>: a status icon shown and hidden, a client effect started and ended, the effect list a
    ///     zone load asks for (EffectUpdatesRequest 0x16) and the buff bar's cancel (RequestCancelEffect 0x1E).</item>
    ///   <item><c>L9-World-Block-&lt;case&gt;.hex</c>: what a viewer is sent for a player's block stance
    ///     (<see cref="BlockStance"/>): introduced while blocking, the refresh, the end.</item>
    ///   <item><c>L9-Model-CastContinue.hex</c>: a CastContinue 8 body (MovementEffects / WeaponCombat channels).</item>
    ///   <item><c>L9-World-Request-&lt;case&gt;.hex</c>: what the player is sent for the other requests fed through the
    ///     receive path: DefaultInfoRequest 0x13, DelayedTargetInfo 0x17, CollisionReport 0x18, AbilityLanding 0x1D,
    ///     ClientTargeterEnd 0x23, ClientTargeterFindTarget 0x24, FinishChargedCast 0xE and CancelCast 0xF with no cast
    ///     running.</item>
    /// </list>
    /// </summary>
    public sealed class AbilityGoldenTests
    {
        private const ulong Guid = 0x7D90_0501;
        private const ulong Viewer = 0x7D90_0502;

        private static byte[] Packet(ZoneMessageOpcode opcode, Action<GamePacketWriter> body = null)
            => ZoneWire.Of(opcode, body == null ? Array.Empty<byte>() : Wire.Write(body));

        private static byte[] CastBody(uint ability) => Wire.Write(w =>
        {
            w.Write(0xC0FFEE01ul); w.Write(0xABCD1234u); w.Write(7u); w.Write(ability);
            w.Write(1f); w.Write(2f); w.Write(3f); w.Write(0u);
        });

        private static AbilityCastAttempt Attempt(uint ability)
        {
            var attempt = new AbilityCastAttempt();
            attempt.Read(new GamePacketReader(CastBody(ability)));
            return attempt;
        }

        public static IEnumerable<object[]> Casts => new[]
        {
            "Confirm", "Swing", "WeaponPair", "Charged", "Refuse", "FedUnknown",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Casts))]
        public void World_Cast_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Caster");
            // The delayed sends (GameClock.Delay(...).ContinueWith) run on the test thread, inside Advance.
            Determinism.Inline(() =>
            {
                switch (name)
                {
                    case "Confirm": Abilities.Answer(player.Player, Attempt(1098)); break;
                    case "Swing": Abilities.Answer(player.Player, Attempt(1036), swung: true); break;
                    case "WeaponPair": Abilities.Answer(player.Player, Attempt(760), animation: new WeaponAttacks.Animation(500, 501, 200)); break;
                    case "Charged": Abilities.AnswerCharged(player.Player, Attempt(770), 777); break;
                    case "Refuse": Abilities.Refuse(player.Player, Attempt(4321)); break;
                    case "FedUnknown": FakeWorld.FeedUnchecked(player, ZoneWire.Of(ZoneMessageOpcode.AbilityCastAttempt, CastBody(4321))); break;
                }
                world.Advance(5000);
            });
            Golden.MatchPackets($"Packets/Ability/L9-World-Cast-{name}", FakeWorld.Drain(player),
                "Ability 0x27 cast replies (CastSuccess 7, CastFail 6, AbilityEnd 5), the delayed ones after 5 s (AbilityGoldenTests).");
        }

        public static IEnumerable<object[]> CasterInfos => new[]
        {
            "Captured1098", "Heroic326", "Travel185", "Combo760", "Generic", "TravelUnasked", "FriendTeleport",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(CasterInfos))]
        public void World_CasterInfo_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Caster");
            void Ask(uint ability) => FakeWorld.FeedUnchecked(player, Packet(ZoneMessageOpcode.AbilityCasterInfoRequest, w => w.Write(ability)));
            switch (name)
            {
                case "Captured1098": Ask(1098); break;
                case "Heroic326": Ask(Abilities.HeroicMovementAbility); break;
                case "Travel185": Ask(185); break;
                case "Combo760": Ask(760); break;
                case "Generic": Ask(987654); break;
                case "TravelUnasked": CasterInfo.SendTravelCasterInfo(player.Player); break;
                case "FriendTeleport": CasterInfo.SendFriendTeleportCasterInfo(player.Player); break;
            }
            Golden.MatchPackets($"Packets/Ability/L9-World-CasterInfo-{name}", FakeWorld.Drain(player),
                "Ability 0x27 CasterInfoReply 3 for a CasterInfoRequest 2 and the unasked travel replies (AbilityGoldenTests).");
        }

        public static IEnumerable<object[]> BuffCases => new[]
        {
            "ShowStatus", "HideStatus", "ClientEffect", "EffectUpdates", "Cancel",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(BuffCases))]
        public void World_Buffs_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Buffed");
            switch (name)
            {
                case "ShowStatus": Buffs.ShowStatus(player.Player, "frenzy", 1234, 5678, TimeSpan.FromSeconds(12), 3); break;
                case "HideStatus": Buffs.HideStatus(player.Player, "frenzy"); break;
                case "ClientEffect":
                    Buffs.StartClientEffect(player.Player, "detect-cave", 0x6EB699A5, 2f, 0.5f, TimeSpan.FromSeconds(10));
                    Buffs.EndClientEffect(player.Player, "detect-cave");
                    break;
                case "EffectUpdates":
                    Buffs.AddStat(player.Player, "haste", 5, 1f, 10f, TimeSpan.FromSeconds(30));
                    FakeWorld.Drain(player);
                    FakeWorld.FeedUnchecked(player, Packet(ZoneMessageOpcode.AbilityEffectUpdatesRequest));
                    break;
                case "Cancel":
                    Buffs.AddStat(player.Player, "haste", 5, 1f, 10f, TimeSpan.FromSeconds(30));
                    FakeWorld.Drain(player);
                    FakeWorld.FeedUnchecked(player, Packet(ZoneMessageOpcode.AbilityRequestCancelEffect, w => { w.Write(0u); w.Write(Buffs.EffectId("haste")); }));
                    break;
            }
            Golden.MatchPackets($"Packets/Ability/L9-World-Buffs-{name}", FakeWorld.Drain(player),
                "Ability 0x27 EffectEnd 0xD, EffectStart 0xC, EffectInitialized 0x1C of the buff bar and client effects (AbilityGoldenTests).");
        }

        public static IEnumerable<object[]> BlockCases => new[] { "Introduce", "Refresh", "End" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(BlockCases))]
        public void World_Block_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Blocker");
            WorldSession viewer = world.Session(Viewer, "Watcher");
            BlockStance.PlayerBlocked(Guid, 4f);
            BlockStance.Introduce(viewer.Player, Guid);
            FakeWorld.Drain(player);
            if (name != "Introduce")
                FakeWorld.Drain(viewer);
            if (name == "Refresh")
                BlockStance.PlayerBlocked(Guid, 6f);
            if (name == "End")
                BlockStance.PlayerUnblocked(Guid);
            Golden.MatchPackets($"Packets/Ability/L9-World-Block-{name}", FakeWorld.Drain(viewer),
                "Ability 0x27 EffectStart 0xC / EffectEnd 0xD and the state delta a viewer gets for a block stance (AbilityGoldenTests).");
        }

        [Fact]
        public void Model_CastContinue_MatchesTheGolden()
            => Golden.Match("Packets/Ability/L9-Model-CastContinue", Wire.Write(new AbilityCastContinue
            {
                CasterGuid = Guid, CastGuid = 0xC0FFEE01, CastHash = 0xABCD1234, AbilityId = 326, AnimationId = 12, EffectId = 34,
                U50 = 56, SkipOwn = true,
            }), "Ability 0x27 CastContinue 8 body as MovementEffects and WeaponCombat channels write it (AbilityGoldenTests).");

        public static IEnumerable<object[]> Requests => new[]
        {
            "DefaultInfo", "DelayedTargetInfo", "CollisionReport", "CollisionShort", "Landing", "LandingShort",
            "TargeterEnd", "TargeterFind", "FinishCharged", "CancelCast",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Asker");
            void Feed(ZoneMessageOpcode opcode, Action<GamePacketWriter> body = null) => FakeWorld.FeedUnchecked(player, Packet(opcode, body));
            switch (name)
            {
                case "DefaultInfo": Feed(ZoneMessageOpcode.AbilityDefaultInfoRequest); break;
                case "DelayedTargetInfo": Feed(ZoneMessageOpcode.AbilityDelayedTargetInfo, w => { w.Write(799u); w.Write(1f); }); break;
                case "CollisionReport":
                    Feed(ZoneMessageOpcode.AbilityCollisionReport, w =>
                    {
                        w.Write(Guid); w.Write(2u); w.Write(Viewer); w.Write(0x1234ul);
                        w.Write(1u); w.Write(1f); w.Write(2f); w.Write(3f); w.Write(1f);
                    });
                    break;
                case "CollisionShort": Feed(ZoneMessageOpcode.AbilityCollisionReport, w => { w.Write(Guid); w.Write(5u); w.Write(Viewer); w.Write(0u); }); break;
                case "Landing": Feed(ZoneMessageOpcode.AbilityAbilityLanding, w => { w.Write(Guid); w.Write(0x55ul); }); break;
                case "LandingShort": Feed(ZoneMessageOpcode.AbilityAbilityLanding, w => w.Write(Guid)); break;
                case "TargeterEnd": Feed(ZoneMessageOpcode.AbilityClientTargeterEnd, w => { w.Write(0xC0FFEE01ul); w.Write(0xABCD1234u); w.Write(1u); }); break;
                case "TargeterFind":
                    Feed(ZoneMessageOpcode.AbilityClientTargeterFindTarget, w => { w.Write(Viewer); w.Write(0xC0FFEE01ul); w.Write(0xABCD1234u); w.Write(1u); w.Write(9u); });
                    break;
                case "FinishCharged": Feed(ZoneMessageOpcode.AbilityFinishChargedCast, w => { w.Write(0xC0FFEE01ul); w.Write(770u); }); break;
                case "CancelCast": Feed(ZoneMessageOpcode.AbilityCancelCast, w => { w.Write(0u); w.Write(true); }); break;
            }
            Golden.MatchPackets($"Packets/Ability/L9-World-Request-{name}", FakeWorld.Drain(player),
                "Ability 0x27 requests fed through the receive path with no cast running (AbilityGoldenTests).");
        }
    }
}
