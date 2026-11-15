namespace LandmarkEmulator.Tests.Harness
{
    /// <summary>
    /// Self-tests of the wire helpers of <see cref="FakeWorld"/> (<c>Feed</c>, <c>Receive</c>, <c>Drain</c>) and
    /// <see cref="ZoneWire"/>: client bytes go through the real receive path and the answers come back in queue and
    /// wire form.
    /// </summary>
    public sealed class FakeWorldWireTests : IDisposable
    {
        private readonly FakeWorld world = new();
        public void Dispose() => world.Dispose();

        [Fact]
        public void Receive_RunsTheRealPath_AndReturnsTheQueuedAnswer()
        {
            WorldSession s = world.Session(0x7000_0001, "Wire");
            FakeWorld.Outgoing(s);

            // CommerceSessionRequest 0x77 is answered in the receive path itself: CommerceSessionResponse {false, ""}.
            List<(ZoneMessageOpcode Opcode, byte[] Body)> answer = FakeWorld.Receive(s, ZoneWire.Of(ZoneMessageOpcode.CommerceSessionRequest, Array.Empty<byte>()));
            (ZoneMessageOpcode opcode, byte[] body) = Assert.Single(answer);
            Assert.Equal(ZoneMessageOpcode.CommerceSessionResponse, opcode);
            Assert.Equal("0000000000", Convert.ToHexString(body));
            Assert.Empty(FakeWorld.Outgoing(s));   // Receive took it out of the queue
        }

        [Fact]
        public void Feed_DispatchesAModelToItsHandler()
        {
            WorldSession s = world.Session(0x7000_0002, "Clock");
            Assert.Null(s.ClientClockNow);
            // KeepAlive 0x63 {u32 game time}: model read + handler (ClientStateHandler) → the session notes the client clock.
            FakeWorld.Feed(s, ZoneWire.Of<KeepAlive>(w => w.Write(5000u)));
            Assert.NotNull(s.ClientClockNow);
            Assert.True(s.ClientClockNow >= 5000u);
        }

        [Fact]
        public void Feed_FromHex_IsTheSame()
        {
            WorldSession s = world.Session(0x7000_0003, "Hex");
            FakeWorld.Feed(s, "63 00 88 13 00 00");
            Assert.True(s.ClientClockNow >= 5000u);
        }

        [Fact]
        public void Drain_FlushesTheQueue_AsWholeWirePackets_InOrder_AndClearsThem()
        {
            WorldSession s = world.Session(0x7000_0004, "Drain");
            FakeWorld.Drain(s);   // whatever the login set-up queued

            s.EnqueueMessage(ZoneMessageOpcode.CommerceSessionResponse, new byte[] { 1, 2 });
            s.EnqueueMessage(ZoneMessageOpcode.KeepAlive, new byte[] { 3 });
            List<byte[]> sent = FakeWorld.Drain(s);
            Assert.Equal(new[] { "78000102", "630003" }, sent.Select(Convert.ToHexString).ToArray());
            Assert.Empty(FakeWorld.Drain(s));
        }

        [Fact]
        public void Feed_FailsOnAPacketTheServerWouldDrop_FeedUncheckedSendsItAnyway()
        {
            WorldSession s = world.Session(0x7000_0005, "Dropped");
            // No opcode starts with FF FF.
            Assert.Contains("no known opcode", Assert.Throws<XunitException>(() => FakeWorld.Feed(s, "FF FF 01")).Message);
            // KeepAlive needs a u32; two bytes cannot be read, so the server would drop it.
            Assert.Contains("cannot read", Assert.Throws<XunitException>(() => FakeWorld.Feed(s, "63 00 01 02")).Message);
            Assert.Null(s.ClientClockNow);
            FakeWorld.FeedUnchecked(s, Wire.Hex("63 00 01 02"));   // dropped by the server, as live
            Assert.Null(s.ClientClockNow);
        }

        [Fact]
        public void TheErrorWatch_KeepsErrorsLoggedOnTheFeedingThreadOnly()
        {
            NLog.Logger log = NLog.LogManager.GetLogger("FakeWorldWireTests");
            NLog.Logger other = NLog.LogManager.GetLogger("FakeWorldWireTests.Other");
            List<string> errors = FeedErrorWatch.During("FakeWorldWireTests", () =>
            {
                log.Error("handler failed");
                log.Warn("only a warning");
                other.Error("another logger");
                Task.Run(() => log.Error("background work")).Wait();
            });
            Assert.Equal("FakeWorldWireTests: handler failed", Assert.Single(errors));
            Assert.Empty(FeedErrorWatch.During("FakeWorldWireTests", () => { }));
        }

        [Fact]
        public void Feed_FailsWhenTheHandlerThrows()
        {
            // A session without a character has no inventory: the ToggleAutoResupply handler (Inventory 0x2D sub 0x0D)
            // throws on it. The server logs that and carries on; Feed must fail the test.
            var bare = new WorldSession(new FakeLink(), null, "0.695.0", ClientProtocol.LandmarkClientProtocol_709, "");
            byte[] toggle = ZoneWire.Of(ZoneMessageOpcode.InventoryBase,
                BitConverter.GetBytes((ushort)InventorySub.ToggleAutoResupply).Concat(new byte[9]).ToArray());
            XunitException e = Assert.Throws<XunitException>(() => FakeWorld.Feed(bare, toggle));
            Assert.Contains("logged 1 error", e.Message);
            FakeWorld.FeedUnchecked(bare, toggle);   // the server itself survives it, as live
        }

        /// <summary>
        /// The EnqueueMessage(IWritable) alias sends a new-form model with its family header, exactly as Send does (Phase
        /// 4 core-unblock: a lane can move a model the alias still sends), and a legacy model as before.
        /// </summary>
        [Fact]
        public void EnqueueMessage_SendsANewFormModelAsSendDoes()
        {
            var session = new WorldSession(new FakeLink(), null, "0.695.0", ClientProtocol.LandmarkClientProtocol_709, "");
            session.Send(ShowSystemMessage.Of(42, "key"));
            session.EnqueueMessage(ShowSystemMessage.Of(42, "key"));
            session.EnqueueMessage(new ClientUpdateItemDelete { Guid = 7 });
            List<byte[]> sent = FakeWorld.Drain(session);
            Assert.Equal(3, sent.Count);
            Assert.Equal(sent[0], sent[1]);
            byte[] header = ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.ClientUpdateItemDelete);
            Assert.Equal(header.Concat(BitConverter.GetBytes(7UL)).ToArray(), sent[2]);
        }

        /// <summary>
        /// SendImmediate (Phase 4 core step 2): a new-form model goes out the way SendRaw sends bytes, at the next Flush
        /// ahead of every queued packet, with the bytes Send would give it, so a hand-built SendRaw site (WorldEditing
        /// 0x10C) can move to its model with neither its bytes nor its order changing; a packet built once goes to
        /// several sessions with the same bytes.
        /// </summary>
        [Fact]
        public void SendImmediate_SendsAModelAheadOfTheQueue_AsSendRawDoes()
        {
            var session = new WorldSession(new FakeLink(), null, "0.695.0", ClientProtocol.LandmarkClientProtocol_709, "");
            ShowSystemMessage queued = ShowSystemMessage.Of(1, "queued"), now = ShowSystemMessage.Of(2, "now");
            session.Send(queued);
            session.SendImmediate(now);
            session.SendRaw(LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(ShowSystemMessage.Of(3, "raw")));
            List<byte[]> sent = FakeWorld.Drain(session);
            Assert.Equal(new[] { LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(now), LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(ShowSystemMessage.Of(3, "raw")), LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(queued) }.Select(Convert.ToHexString), sent.Select(Convert.ToHexString));

            // The same bytes as Send's, for the model sent the queued way.
            session.Send(now);
            Assert.Equal(LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(now), Assert.Single(FakeWorld.Drain(session)));

            // One packet for several sessions, and through the Player's forwarders.
            ZonePacket once = ZonePacket.Of(now);
            var other = new WorldSession(new FakeLink(), null, "0.695.0", ClientProtocol.LandmarkClientProtocol_709, "");
            session.Player.SendImmediate(once);
            other.Player.SendImmediate(once);
            Assert.Equal(LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(now), Assert.Single(FakeWorld.Drain(session)));
            Assert.Equal(LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(now), Assert.Single(FakeWorld.Drain(other)));
        }

        [Fact]
        public void ZoneWire_WritesTheCodecsOpcodeBytes()
        {
            Assert.Equal("DD0004", Convert.ToHexString(ZoneWire.Of(ZoneMessageOpcode.ClientPcDataBase, new byte[] { 4 })));
            // PlayerUpdate subs are u32 on the 0.695 wire: 26 00 ss 00 00 00.
            Assert.Equal("26006C00000001", Convert.ToHexString(ZoneWire.Of<PlayerUpdateLoading>(new byte[] { 1 })));
            Assert.Equal(ZoneMessageOpcode.PlayerUpdateLoading, ZoneWire.OpcodeOf<PlayerUpdateLoading>());
        }

        /// <summary>
        /// A new-form client model (Phase 4 core step 3): its family header with its own sub, then the body; the opcode its
        /// header reads as; the sub-request helpers refuse it (its header already carries the sub).
        /// </summary>
        [Fact]
        public void ZoneWire_WritesANewFormModelsFamilyHeader()
        {
            Assert.Equal("5B00AB", Convert.ToHexString(ZoneWire.Of<SetLocale>(new byte[] { 0xAB })));
            Assert.Equal(ZoneMessageOpcode.SetLocale, ZoneWire.OpcodeOf<SetLocale>());
            Assert.Equal("1E002000AB", Convert.ToHexString(ZoneWire.Of<CommandIgnoreRequest>(new byte[] { 0xAB })));
            Assert.Throws<InvalidOperationException>(() => ZoneWire.Sub16<CommandIgnoreRequest>(0x20, Array.Empty<byte>()));
            Assert.Throws<InvalidOperationException>(() => ZoneWire.Sub8<SetLocale>(1, Array.Empty<byte>()));
        }
    }
}
