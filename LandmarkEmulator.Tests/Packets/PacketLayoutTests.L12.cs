// PacketLayoutTests.L12.cs: part of the partial class PacketLayoutTests (main file: PacketLayoutTests.cs).
// The layouts of the packets the L12 lane (Operations and client) owns (tools/refactor/packet-owners.tsv), moved here
// unchanged in the pre-Phase-4 fixups so the lane edits only its own test file.

namespace LandmarkEmulator.Tests.Packets
{
    public partial class PacketLayoutTests
    {
        /// <summary>docs/protocol.md 3: Synchronization is 6 × u64 + bool.</summary>
        [Fact]
        public void Synchronization_Is49Bytes()
        {
            var sync = new Synchronization { ClientSendTime = 1, Time2 = 2, ClientTime = 3, ServerTime = 4, ServerTime2 = 5, Time3 = 6, IsReply = true };
            Assert.Equal(new Layout().U64(1).U64(2).U64(3).U64(4).U64(5).U64(6).Bool(true).ToArray(), Wire.Write(sync));
        }

        /// <summary>docs/protocol.md 3: GameTimeSync {8-byte timestamp, f32 cycle speed, bool}.</summary>
        [Fact]
        public void GameTimeSync_Is13Bytes()
            => Assert.Equal(new Layout().F64(1234.5).F32(2f).Bool(false).ToArray(),
                Wire.Write(new GameTimeSync { Time = 1234.5, CycleSpeed = 2f }));

        [Fact]
        public void CharacterSelectSessionResponse_BoolThenString()
            => Assert.Equal(new Layout().Bool(true).Str("abc").ToArray(),
                Wire.Write(new CharacterSelectSessionResponse { Success = true, SessionId = "abc" }));

        /// <summary>
        /// The client-state models of Phase 4 lane L12 (docs/packets/recipe.md): each reads its body and writes back what it
        /// read (a body kept whole, or the lenient sub model's short body kept as its Tail). These cases stand in for
        /// the legacy models' opcode-table cases (OpcodeCodecTests) the families gave up.
        /// </summary>
        [Theory]
        [InlineData(typeof(HudManagerRadialMenuRequest), "EFCDAB896745230101000000", 0)]
        [InlineData(typeof(HudManagerRadialMenuRequest), "EFCDAB896745230101000000FF", 1)]
        [InlineData(typeof(HudManagerRadialMenuRequest), "EFCDAB89", 0)]
        [InlineData(typeof(HudManagerRadialMenuRequest), "", 0)]
        [InlineData(typeof(ClientLog), "03000000616263020000006869", 0)]
        [InlineData(typeof(ClientLog), "0000000000000000", 0)]
        [InlineData(typeof(ClientMetrics), "", 0)]
        [InlineData(typeof(ClientMetrics), "0102030405", 0)]
        [InlineData(typeof(ClientInitializationDetails), "", 0)]
        [InlineData(typeof(ClientInitializationDetails), "FFFF", 0)]
        [InlineData(typeof(SetLocale), "656E5F555300", 0)]
        [InlineData(typeof(SetLocale), "", 0)]
        [InlineData(typeof(PlayerUpdateManagedPosition), "0100000000000000AABBCCDD", 0)]
        [InlineData(typeof(PlayerUpdateManagedPosition), "", 0)]
        [InlineData(typeof(ProceduralDataMonitorUpdateRequest), "", 0)]
        [InlineData(typeof(ProceduralDataMonitorUpdateRequest), "FF", 0)]
        [InlineData(typeof(ProceduralDataMonitorUpdateResponse), "0000000001000000", 0)]
        public void L12ClientStateModel_WritesBackWhatItRead(Type model, string hex, int tail)
        {
            byte[] body = Convert.FromHexString(hex);
            var message = (ZoneMessage)Activator.CreateInstance(model)!;
            var reader = new GamePacketReader(body);
            message.Read(reader);
            Assert.Equal(0, (int)reader.BytesRemaining);
            Assert.Equal(body, Wire.Write(message));
            if (model.GetProperty("Tail") is PropertyInfo t)
                Assert.Equal(message.Truncated ? body.Length : tail, ((byte[])t.GetValue(message)!).Length);
        }

        /// <summary>HudManagerRadialMenuRequest {u64 target, u32 request type}.</summary>
        [Fact]
        public void HudManagerRadialMenuRequest_ReadsTargetAndType()
        {
            (HudManagerRadialMenuRequest m, _) = Wire.Read<HudManagerRadialMenuRequest>(Wire.Hex("EF CD AB 89 67 45 23 01 06 00 00 00"));
            Assert.False(m.Truncated);
            Assert.Equal(0x0123456789ABCDEFul, m.Target);
            Assert.Equal(6u, m.RequestType);
        }

        /// <summary>ClientLog {str file, str message}.</summary>
        [Fact]
        public void ClientLog_ReadsFileAndMessage()
        {
            (ClientLog m, uint left) = Wire.Read<ClientLog>(Wire.Hex("03 00 00 00 61 62 63 02 00 00 00 68 69 FF"));
            Assert.Equal(("abc", "hi", 1u), (m.File, m.Message, left));
        }

        /// <summary>
        /// The families whose legacy request L12 retired in Phase 5 wave D1 (HudRequest, UiRequest, ActivityRequest): a sub
        /// without a model goes to the family class's fallback, with the body after the u8 sub, as the legacy handler got
        /// it. These cases stand in for the legacy handlers' opcode-table cases (OpcodeCodecTests) and UiRequest's row in
        /// the old SubWidths table. ClientPcData 0xDD (wave D2) has the family class too (its legacy ClientPcDataRequest is
        /// retired since Phase 5 core step 5): the case stands in for the legacy handler's opcode-table case.
        /// </summary>
        [Theory]
        [InlineData(ZoneBase.Activity, 2u)]
        [InlineData(ZoneBase.HudManager, 3u)]
        [InlineData(ZoneBase.Ui, 6u)]
        [InlineData(ZoneBase.Ui, 0x12u)]
        [InlineData(ZoneBase.ClientPcData, 3u)]
        public void L12RetiredFamily_OtherSubsGoToTheFallback(ZoneBase family, uint sub)
        {
            FakeWorld.EnsureMessageTable();
            ZoneFamily table = ZoneFamilies.All[family];
            Assert.Equal(SubWidth.U8, table.Width);
            byte[] packet = table.Header(sub).Concat(new byte[] { 0xAA, 0xBB }).ToArray();
            ZoneDispatch<WorldSession> result = ZoneMessageManager.Instance.Dispatcher.Decode(null, packet, Direction.ToServer);
            Assert.Equal(ZoneDispatchOutcome.Fallback, result.Outcome);
            SubMessage message = Assert.IsType<SubMessage>(result.Message);
            Assert.Equal(sub, message.Sub);
            Assert.Equal(new byte[] { 0xAA, 0xBB }, message.Body.ToArray());
        }

        /// <summary>
        /// ClientBeginZoning 0x23 from the client (the client never sends one): with its legacy reader
        /// ClientBeginZoningLegacyRead retired (Phase 5 core step 5) the legacy table has no reader for the opcode, and the
        /// dispatcher does not take the packet (the new-form ClientBeginZoning is server-to-client only), so the session
        /// logs it as unreadable without reading it. These three checks take the place of the retired reader's two
        /// opcode-table cases (OpcodeCodecTests) and its hostile-input round trip (ModelRoundTripTests).
        /// </summary>
        [Fact]
        public void ClientBeginZoningFromTheClient_HasNoLegacyReader()
        {
            FakeWorld.EnsureMessageTable();
            Assert.Null(ZoneMessageManager.Instance.GetZoneMessage(ZoneMessageOpcode.ClientBeginZoning,
                ClientProtocol.LandmarkClientProtocol_709));
        }

        /// <summary>See <see cref="ClientBeginZoningFromTheClient_HasNoLegacyReader"/>: an empty and a longer body.</summary>
        [Theory]
        [InlineData("")]
        [InlineData("00 00 00 00 00 00 00 00")]
        public void ClientBeginZoningFromTheClient_IsNotTheDispatchers(string hex)
        {
            FakeWorld.EnsureMessageTable();
            byte[] packet = Wire.Hex("23 00").Concat(Wire.Hex(hex)).ToArray();
            Assert.Equal(ZoneDispatchOutcome.Legacy,
                ZoneMessageManager.Instance.Dispatcher.Decode(null, packet, Direction.ToServer).Outcome);
        }

        // ---- the families rewrite step W3.8 moved onto their new-form models (these take the place of their legacy
        // models' opcode-table cases in OpcodeCodecTests and keep what the legacy path did with each body)

        /// <summary>A client packet through the world's dispatcher: the outcome, the model, the bytes left after it.</summary>
        private static ZoneDispatch<WorldSession> FromTheClient(string hex)
        {
            FakeWorld.EnsureMessageTable();
            return ZoneMessageManager.Instance.Dispatcher.Decode(null, Wire.Hex(hex), Direction.ToServer);
        }

        /// <summary>
        /// KeepAlive 0x63 {u32 game time}: a whole body is the model with its handler, a longer one leaves the rest
        /// (the trailing-bytes warning), a short one does not read (dropped with a warning), as on the legacy path.
        /// </summary>
        [Theory]
        [InlineData("63 00 88 13 00 00", ZoneDispatchOutcome.Message, 0u)]
        [InlineData("63 00 88 13 00 00 01 02 03", ZoneDispatchOutcome.Message, 3u)]
        [InlineData("63 00 88 13", ZoneDispatchOutcome.Unreadable, 0u)]
        public void KeepAliveFromTheClient_IsTheNewFormModel(string hex, ZoneDispatchOutcome outcome, uint trailing)
        {
            ZoneDispatch<WorldSession> packet = FromTheClient(hex);
            Assert.Equal(outcome, packet.Outcome);
            Assert.IsType<KeepAlive>(packet.Message);
            Assert.Equal(trailing, packet.TrailingBytes);
            if (outcome == ZoneDispatchOutcome.Message)
                Assert.Equal(5000u, ((KeepAlive)packet.Message).GameTime);
        }

        /// <summary>
        /// ClientLogout 0x14 (no sub) and CharacterSelectSessionRequest 0xF6 (no sub in the header): their models read
        /// nothing, so what follows the base stays the trailing-bytes warning, as on the legacy path; the real client's
        /// 0xF6 carries the u32 0xFFFFFFFE (4 bytes left), its 0x14 nothing.
        /// </summary>
        [Theory]
        [InlineData("14 00", typeof(ClientLogout), 0u)]
        [InlineData("14 00 03", typeof(ClientLogout), 1u)]
        [InlineData("F6 00 FE FF FF FF", typeof(CharacterSelectSessionRequest), 4u)]
        [InlineData("F6 00", typeof(CharacterSelectSessionRequest), 0u)]
        public void LogoutRequestsFromTheClient_AreTheNewFormModels(string hex, Type model, uint trailing)
        {
            ZoneDispatch<WorldSession> packet = FromTheClient(hex);
            Assert.Equal(ZoneDispatchOutcome.Message, packet.Outcome);
            Assert.Equal(model, packet.Message.GetType());
            Assert.Equal(trailing, packet.TrailingBytes);
        }

        /// <summary>ClientLogout and CharacterSelectSessionRequest have no legacy reader any more.</summary>
        [Theory]
        [InlineData(ZoneMessageOpcode.ClientLogout)]
        [InlineData(ZoneMessageOpcode.CharacterSelectSessionRequest)]
        public void LogoutRequests_HaveNoLegacyReader(ZoneMessageOpcode opcode)
        {
            FakeWorld.EnsureMessageTable();
            Assert.Null(ZoneMessageManager.Instance.GetZoneMessage(opcode, ClientProtocol.LandmarkClientProtocol_709));
        }

        /// <summary>
        /// ClientUpdate ZonePopulation 0x29 sub 0x1F from the client (the client never sends one): with its legacy reader
        /// ClientUpdateZonePopulationLegacyRead retired (rewrite step W3.8) the legacy table has no reader for the opcode,
        /// and the dispatcher does not take the packet (the new-form ClientUpdateZonePopulation is server-to-client only),
        /// so the session logs it as unreadable without reading it. These take the place of the retired reader's
        /// opcode-table case (OpcodeCodecTests) and its hostile-input round trip (ModelRoundTripTests).
        /// </summary>
        [Fact]
        public void ClientUpdateZonePopulationFromTheClient_HasNoLegacyReader()
        {
            FakeWorld.EnsureMessageTable();
            Assert.Null(ZoneMessageManager.Instance.GetZoneMessage(ZoneMessageOpcode.ClientUpdateZonePopulation,
                ClientProtocol.LandmarkClientProtocol_709));
        }

        /// <summary>See <see cref="ClientUpdateZonePopulationFromTheClient_HasNoLegacyReader"/>: an empty and a whole body.</summary>
        [Theory]
        [InlineData("29 00 1F 00")]
        [InlineData("29 00 1F 00 01 00 00 00 02 00 00 00 03 00 00 00 04 00 00 00")]
        public void ClientUpdateZonePopulationFromTheClient_IsNotTheDispatchers(string hex)
            => Assert.Equal(ZoneDispatchOutcome.Legacy, FromTheClient(hex).Outcome);

        /// <summary>KeepAlive has no legacy reader any more: the dispatcher takes every client KeepAlive.</summary>
        [Fact]
        public void KeepAlive_HasNoLegacyReader()
        {
            FakeWorld.EnsureMessageTable();
            Assert.Null(ZoneMessageManager.Instance.GetZoneMessage(ZoneMessageOpcode.KeepAlive, ClientProtocol.LandmarkClientProtocol_709));
        }
    }
}
