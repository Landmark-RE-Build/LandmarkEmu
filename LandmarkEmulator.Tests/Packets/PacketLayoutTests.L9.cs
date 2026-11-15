// PacketLayoutTests.L9.cs: part of the partial class PacketLayoutTests (main file: PacketLayoutTests.cs).
// The layouts of the packets the L9 lane (Combat) owns (tools/refactor/packet-owners.tsv), moved here
// unchanged in the pre-Phase-4 fixups so the lane edits only its own test file.

namespace LandmarkEmulator.Tests.Packets
{
    public partial class PacketLayoutTests
    {
        // ---- Ability 0x27 sub 1 AbilityCastAttempt (new form since rewrite Phase 5 wave D1) -------------------------------

        /// <summary>The cast's client layout: {u64 cast guid, u32 hash, u32 sequence, u32 ability, vec3 target, tail}.</summary>
        private static byte[] CastAttemptBody(byte[] tail) => new Layout().U64(0xC0FFEE01).U32(0xABCD1234).U32(7).U32(1098)
            .F32(1f).F32(2f).F32(3f).Raw(tail).ToArray();

        [Fact]
        public void AbilityCastAttempt_ReadsTheClientLayout()
        {
            var cast = new AbilityCastAttempt();
            cast.Read(new GamePacketReader(CastAttemptBody(new byte[] { 9, 8, 7 })));
            Assert.Equal(0xC0FFEE01ul, cast.CastGuid);
            Assert.Equal(0xABCD1234u, cast.CastHash);
            Assert.Equal(7u, cast.Sequence);
            Assert.Equal(1098u, cast.AbilityId);
            Assert.Equal((1f, 2f, 3f), (cast.TargetX, cast.TargetY, cast.TargetZ));
            Assert.Equal(new byte[] { 9, 8, 7 }, cast.Tail);
            Assert.Equal(CastAttemptBody(new byte[] { 9, 8, 7 }), Wire.Write(cast));
        }

        /// <summary>The new-form model's wire header is the bytes the legacy opcode wrote: the dispatcher reads the same packets.</summary>
        [Fact]
        public void AbilityCastAttempt_HeaderIsTheLegacyOpcodesBytes()
            => Assert.Equal(ZoneWire.Of(ZoneMessageOpcode.AbilityCastAttempt, CastAttemptBody(Array.Empty<byte>())),
                ZoneWire.Of<AbilityCastAttempt>(CastAttemptBody(Array.Empty<byte>())));

        /// <summary>Strict, as the legacy reader was: a body without the whole start throws (the dispatcher drops it).</summary>
        [Fact]
        public void AbilityCastAttempt_ShortBody_Throws()
            => Assert.Throws<ArgumentException>(() => new AbilityCastAttempt().Read(new GamePacketReader(new Layout().U64(1).U32(2).ToArray())));

        /// <summary>The tool ring's point is tail bytes 44-55 (x, y, z); a shorter tail or a zero point has none.</summary>
        [Fact]
        public void AbilityCastAttempt_RingPointIsInTheTail()
        {
            var cast = new AbilityCastAttempt { Tail = new Layout().Raw(new byte[44]).F32(4f).F32(5f).F32(6f).ToArray() };
            Assert.Equal(new System.Numerics.Vector3(4f, 5f, 6f), cast.RingPoint);
            Assert.Null(new AbilityCastAttempt { Tail = new byte[55] }.RingPoint);
            Assert.Null(new AbilityCastAttempt { Tail = new byte[56] }.RingPoint);
        }

        /// <summary>The aim ray is a camera position (w = 1) and a unit direction somewhere in the tail, near the player.</summary>
        [Fact]
        public void AbilityCastAttempt_AimRayIsFoundNearThePlayer()
        {
            var cast = new AbilityCastAttempt { Tail = new Layout().U32(0).Vec4(10f, 2f, 3f, 1f).F32(0f).F32(1f).F32(0f).ToArray() };
            var ray = cast.AimRay(new System.Numerics.Vector3(10f, 0f, 0f));
            Assert.NotNull(ray);
            Assert.Equal(new System.Numerics.Vector3(10f, 2f, 3f), ray.Value.Origin);
            Assert.Equal(System.Numerics.Vector3.UnitY, ray.Value.Direction);
            Assert.Null(cast.AimRay(new System.Numerics.Vector3(500f, 0f, 0f)));
        }

        // ---- PlayerUpdate 0x26 sub 0x3B Respawn (new form since rewrite Phase 5 wave D1) ----------------------------------

        [Fact]
        public void PlayerUpdateRespawn_ReadsTheTypeThenTheTail()
        {
            byte[] body = new Layout().U32(11).U32(0x1234).U32(5).ToArray();
            var respawn = new PlayerUpdateRespawn();
            respawn.Read(new GamePacketReader(body));
            Assert.Equal(11u, respawn.Type);
            Assert.Equal(new Layout().U32(0x1234).U32(5).ToArray(), respawn.Tail);
            Assert.Equal(body, Wire.Write(respawn));
        }

        /// <summary>The new-form model's wire header is the bytes the legacy opcode wrote (a u32 sub).</summary>
        [Fact]
        public void PlayerUpdateRespawn_HeaderIsTheLegacyOpcodesBytes()
            => Assert.Equal(ZoneWire.Of(ZoneMessageOpcode.PlayerUpdateRespawnWire, new Layout().U32(10).ToArray()),
                ZoneWire.Of<PlayerUpdateRespawn>(new Layout().U32(10).ToArray()));

        /// <summary>Strict, as the legacy reader was: a body shorter than the type throws.</summary>
        [Fact]
        public void PlayerUpdateRespawn_ShortBody_Throws()
            => Assert.Throws<ArgumentException>(() => new PlayerUpdateRespawn().Read(new GamePacketReader(new byte[] { 10, 0 })));

        /// <summary>docs/protocol.md 4.4: u64 guid, list of {u32 stat, f32 value}.</summary>
        [Fact]
        public void UpdateCalculatedStats_GuidThenStatList()
        {
            var stats = new ClientUpdateUpdateCalculatedStats { Guid = 9 };
            stats.Stats.Add((13, 2.5f));
            Assert.Equal(new Layout().U64(9).U32(1).U32(13).F32(2.5f).ToArray(), Wire.Write(stats));
        }

        /// <summary>
        /// PlayerUpdate 0x51 UpdateCharacterStateDelta, as BlockStance's <c>Delta</c> builds it: u64 guid, u64 source 0, u64
        /// set, u64 clear, u32 time = 36 bytes.
        /// </summary>
        [Fact]
        public void CharacterStateDelta_Is36Bytes()
        {
            byte[] body = Wire.Write(Private.Call<PlayerUpdateUpdateCharacterStateDelta>(typeof(BlockStance), "Delta", 0x99ul, BlockStance.BlockingBit, 0ul, 1234u));
            Assert.Equal(new Layout().U64(0x99).U64(0).U64(1ul << 45).U64(0).U32(1234).ToArray(), body);
        }

        /// <summary>The CoinCount model (ClientUpdate 0x29 sub 0x13) writes the body Player.ChangeCoins queues: the u32 count.</summary>
        [Fact]
        public void CoinCount_IsTheBodyChangeCoinsSends()
            => Assert.Equal(BitConverter.GetBytes(0x12345678u), Wire.Write(new ClientUpdateCoinCount { Coins = 0x12345678u }));

        /// <summary>
        /// docs/protocol.md 4.1 PlayCompositeEffect 0x0B: u8 target type 1 TargetCharacterGuid {vec4 offset, u64 guid},
        /// u64 instance, u32 effect, u32 delay ms, u32 duration ms, bool, bool, bool.
        /// </summary>
        [Fact]
        public void PlayCompositeEffect_OnACharacter()
        {
            byte[] body = Wire.Write(Private.Call<PlayerUpdatePlayCompositeEffect>(typeof(HitEffects), "Build", 0x77ul, 508u, 1500u));
            Assert.Equal(new Layout().U8(1).Vec4(0, 0, 0, 0).U64(0x77).U64(0).U32(508).U32(0).U32(1500).Bool(true).Bool(true).Bool(false).ToArray(), body);
        }

        /// <summary>
        /// 187's caster info carries the friend teleport cooldown in u32 / f32 +0x70 (body offset 21, 0.695 reader
        /// FUN_142e016b0 → record +0x14c, FUN_142e187a0), which Ui.TeleportToFriend checks itself (L182); 0 when off. The
        /// rest of the body is the captured one: +0xa0 = 187 (the timer key, offset 79), bool +0xa4 = 1 (start the timer on
        /// CastSuccess, offset 83). 185 keeps the capture's 60 s.
        /// </summary>
        [Fact]
        public void FriendTeleportCasterInfo_CarriesTheCooldown()
        {
            using (new Support.FakeWorld(c => c.FriendTeleportCooldownSeconds = 1800))
            {
                byte[] body = LandmarkEmulator.WorldServer.Game.Combat.CasterInfo.CapturedCasterInfo(187);
                Assert.Equal(187u, BitConverter.ToUInt32(body, 0));
                Assert.Equal(1800f, BitConverter.ToSingle(body, LandmarkEmulator.WorldServer.Game.Combat.CasterInfo.CasterInfoCooldownAt));
                Assert.Equal(178, body.Length);
                Assert.Equal(187u, BitConverter.ToUInt32(body, 79));
                Assert.Equal((byte)1, body[83]);
                // Spire / My Site follow their own setting (L188), not the friend one: 0 here.
                Assert.Equal(0f, BitConverter.ToSingle(LandmarkEmulator.WorldServer.Game.Combat.CasterInfo.CapturedCasterInfo(185), 21));
            }
            using (new Support.FakeWorld())
            {
                Assert.Equal(0f, BitConverter.ToSingle(LandmarkEmulator.WorldServer.Game.Combat.CasterInfo.CapturedCasterInfo(187), 21));
                // No Spire / My Site cooldown by default (live 2016; the old 60 s was the Cozy Campfire capture's).
                Assert.Equal(0f, BitConverter.ToSingle(LandmarkEmulator.WorldServer.Game.Combat.CasterInfo.CapturedCasterInfo(185), 21));
                Assert.Equal(0f, BitConverter.ToSingle(LandmarkEmulator.WorldServer.Game.Combat.CasterInfo.CapturedCasterInfo(186), 21));
            }
            using (new Support.FakeWorld(c => c.TravelCooldownSeconds = 600))
            {
                Assert.Equal(600f, BitConverter.ToSingle(LandmarkEmulator.WorldServer.Game.Combat.CasterInfo.CapturedCasterInfo(185), 21));
                Assert.Equal(600f, BitConverter.ToSingle(LandmarkEmulator.WorldServer.Game.Combat.CasterInfo.CapturedCasterInfo(186), 21));
                Assert.Equal(0f, BitConverter.ToSingle(LandmarkEmulator.WorldServer.Game.Combat.CasterInfo.CapturedCasterInfo(187), 21));
            }
        }

        /// <summary>
        /// Abilities EffectStart (0x27/0x0C), 0.695 reader FUN_142e028b0 [P]: the header (u16 sub, u8, u32), then u64 key
        /// +0x20, u32 +0x28, u32 id +0x30, u32 +0x34, u32 type +0x38, 4 × u32, bool, u32, 4 × u32, u32, u64 +0x70, u64 +0x78,
        /// u32, 4 × u32, 4 × f32 +0xa0, u32, u64, u32, 4 × f32 +0xf0, f32 arc +0x110, f32 +0x114, f32 +0x118, u32, u32,
        /// 4 × f32 +0x100, 6 × u32, f32 duration +0xdc, u32 start +0xe0, bool, u32.
        /// </summary>
        [Fact]
        public void EffectStart_FollowsTheReader()
        {
            uint id = Buffs.EffectId("block-stance");
            byte[] body = Wire.Write(Buffs.CharacterEffectStart(0xABCDul, "block-stance", BlockStance.BlockEffectType, 157f, 4f, 2.5f, 9000u, 0.25f));
            var expected = new Layout().U16(0x0C).U8(0).U32(0)
                .U64(0xABCD).U32(0).U32(id).U32(0).U32(BlockStance.BlockEffectType)
                .U32(0).U32(0).U32(0).U32(0).Bool(false).U32(0)
                .U32(0).U32(0).U32(0).U32(0).U32(0)
                .U64(0xABCD).U64(0xABCD).U32(0)
                .U32(0).U32(0).U32(0).U32(0)
                .Vec4(0, 0, 0, 1)
                .U32(0).U64(0).U32(0)
                .Vec4(0, 0, 0, 0)
                .F32(157f).F32(4f).F32(0.25f).U32(0).U32(0)
                .Vec4(0, 0, 0, 0)
                .U32(0).U32(0).U32(0).U32(0).U32(0).U32(0)
                .F32(2.5f).U32(9000).Bool(false).U32(0);
            Assert.Equal(expected.ToArray(), body);
        }

        /// <summary>EffectEnd (0x27/0x0D), reader FUN_142e02440: u64, u32, u32, u32, u64, u64 target, u32, f32, u32 type, u32, u32.</summary>
        [Fact]
        public void EffectEnd_FollowsTheReader()
        {
            uint id = Buffs.EffectId("x");
            Assert.Equal(new Layout().U16(0x0D).U8(0).U32(0).U64(5).U32(0).U32(id).U32(0).U64(0).U64(5).U32(0).F32(0f).U32(6).U32(0).U32(0).ToArray(),
                Wire.Write(Buffs.CharacterEffectEnd(5, "x")));
        }

        /// <summary>The Sweep targeter element: u32 id, type, origin, follow, f32 delay (+0x14) before u32 max targets (+0x10)… [P].</summary>
        [Fact]
        public void ClientExecutedTargeter_DelayBeforeMaxTargets()
        {
            var t = new ClientExecutedTargeter { Id = 1, Type = ClientExecutedTargeter.Sweep, Origin = 1, Follow = 2, Delay = 0.2f, MaxTargets = 3,
                Duration = 0.5f, StartAngle = -60f, EndAngle = 60f, RehitSeconds = 1.5f, Radius = 5f };
            Assert.Equal(new Layout().U32(1).U32(ClientExecutedTargeter.Sweep).U32(1).U32(2).F32(0.2f).U32(3).F32(0.5f).F32(-60f).F32(60f)
                .F32(1.5f).F32(5f).U32(0).ToArray(), Wire.Write(w => t.Write(w)));
        }

        /// <summary>ItemUpdate: u64, u32 count, u32, u32, u64, u32 slot, u32 container, 2 × (5 × u32 + 2 empty lists), u32, f32 wear last.</summary>
        [Fact]
        public void ItemUpdate_EndsWithTheWear()
        {
            byte[] body = Wire.Write(new ClientUpdateItemUpdate { Guid = 3, Count = 4, Slot = 5, Container = 6, Wear = 7.5f });
            var expected = new Layout().U64(3).U32(4).U32(0).U32(0).U64(0).U32(5).U32(6);
            for (int i = 0; i < 2; i++)
                expected.U32(0).U32(0).U32(0).U32(0).U32(0).U32(0).U32(0);
            expected.U32(0).F32(7.5f);
            Assert.Equal(expected.ToArray(), body);
        }

        // ---- Client → server readers: a [P] body is read whole -----------------------------------------------------------

        /// <summary>FindTarget 0x27/0x24: u64 character, u64 cast guid, u32 cast hash, u32 targeter id, 16 zero bytes.</summary>
        [Fact]
        public void FindTarget_ReadsTheClientsBody()
        {
            byte[] body = new Layout().U64(0x11).U64(0x22).U32(0x33).U32(1).Raw(new byte[16]).ToArray();
            var (msg, left) = Wire.Read<AbilityClientTargeterFindTarget>(body);
            Assert.Equal((0x11ul, 0x22ul, 0x33u, 1u), (msg.Target, msg.CastGuid, msg.CastHash, msg.TargeterId));
            Assert.Equal(16, msg.Tail.Length);
            Assert.Equal(0u, left);
        }

        [Fact]
        public void TargeterEnd_ReadsTheClientsBody()
        {
            var (msg, left) = Wire.Read<AbilityClientTargeterEnd>(new Layout().U64(0x22).U32(0x33).U32(1).ToArray());
            Assert.Equal((0x22ul, 0x33u, 1u), (msg.CastGuid, msg.CastHash, msg.TargeterId));
            Assert.Equal(0u, left);
        }

        /// <summary>
        /// AbilityPlayAnim 0x27 sub 0x12 (core step 3, from the lane's hand-off), handler FUN_142e1b9d0: the Ability header
        /// (u16 sub, u8, u32), then u64 entity, u32 animation, f32 x, y, z of the point faced and f32 w (always 1). The
        /// creatures, the Play Mode respawn point and the emotes send this model.
        /// </summary>
        [Fact]
        public void AbilityPlayAnim_IsTheBodyTheSitesBuild()
        {
            var towards = new System.Numerics.Vector3(1.5f, -2f, 300.25f);
            byte[] model = Wire.Write(new AbilityPlayAnim { Entity = 0x1122334455667788, Animation = 0x5A, Towards = towards });
            Assert.Equal(new Layout().U16(0x12).U8(0).U32(0).U64(0x1122334455667788).U32(0x5A).F32(1.5f).F32(-2f).F32(300.25f).F32(1f).ToArray(),
                model);
            Assert.Equal(ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.AbilityPlayAnim),
                ZonePacket.Of(new AbilityPlayAnim()).Header);
        }

        /// <summary>
        /// HeroicMovement 0x105: {u8 sub, u64 entity}, then the sub's body. A sub without a model (TypeNone 0) goes to the
        /// family's fallback with the entity and the body after the sub (the legacy HeroicMovementRequest read them before
        /// core step 3 retired it).
        /// </summary>
        [Fact]
        public void HeroicMovement_HeaderThenBody()
        {
            FakeWorld.EnsureMessageTable();
            byte[] packet = Wire.Hex("05 01").Concat(new Layout().U8(0).U64(0x44).U8(0x40).F32(0.5f).ToArray()).ToArray();
            ZoneDispatch<WorldSession> result = ZoneMessageManager.Instance.Dispatcher.Decode(null, packet, Direction.ToServer);
            Assert.Equal(ZoneDispatchOutcome.Fallback, result.Outcome);
            SubMessage message = Assert.IsType<SubMessage>(result.Message);
            Assert.Equal(0u, message.Sub);
            Assert.Equal(new Layout().U64(0x44).U8(0x40).F32(0.5f).ToArray(), message.Body.ToArray());
        }

        // ---- Target 0xB5 (TargetRequest retired in rewrite Phase 5 wave D3) ----------------------------------------------

        /// <summary>
        /// TargetBase's legacy request is retired: a sub without a model (RequestRemoveAllTargets 4, an unknown 1) goes to
        /// the family class's fallback with the body after the u16 sub, as the legacy switch got it. These cases stand in
        /// for the legacy handler's opcode-table case (OpcodeCodecTests).
        /// </summary>
        [Theory]
        [InlineData(1u)]
        [InlineData(4u)]
        public void TargetRetired_OtherSubsGoToTheFallback(uint sub)
        {
            FakeWorld.EnsureMessageTable();
            ZoneFamily table = ZoneFamilies.All[ZoneBase.Target];
            Assert.Equal(SubWidth.U16, table.Width);
            byte[] packet = table.Header(sub).Concat(new byte[] { 0xAA, 0xBB }).ToArray();
            ZoneDispatch<WorldSession> result = ZoneMessageManager.Instance.Dispatcher.Decode(null, packet, Direction.ToServer);
            Assert.Equal(ZoneDispatchOutcome.Fallback, result.Outcome);
            SubMessage message = Assert.IsType<SubMessage>(result.Message);
            Assert.Equal(sub, message.Sub);
            Assert.Equal(new byte[] { 0xAA, 0xBB }, message.Body.ToArray());
        }
    }
}
