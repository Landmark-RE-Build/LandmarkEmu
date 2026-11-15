// MovementFrameTests.cs: the movement frame codec (LandmarkEmulator.Protocol/Movement, rewrite step W3.3): the body's
// length as the 0.695 client reads it, the server's full body, the remote-frame rewrite and what a relay allocates.
using static LandmarkEmulator.Tests.Support.PlayerGoldenWorld;

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <see cref="MovementFrame"/> and <see cref="MovementPacking"/> against the client's movement body reader
    /// (docs/protocol.md 4.3; the layout in the MovementFrame remarks), and the no-extra-allocation rule of the relay:
    /// the PositionUpdate channel's frames stay the client's arrays, and the one copy per frame is its remote-frame
    /// version (docs/refactor-plan.md, "Packet models": hot path regressions).
    /// </summary>
    public sealed class MovementFrameTests : IDisposable
    {
        public void Dispose() => FakeWorld.Reset();

        private static byte[] Header(byte type) => new byte[] { type, 0x10, 0x20, 0x30, 0x40, 0x01 };

        /// <summary>A body of the header and <paramref name="tail"/> (packed values written by hand).</summary>
        private static byte[] Body(byte type, params byte[] tail) => Header(type).Concat(tail).ToArray();

        private static byte[] Zeros(int n) => new byte[n];

        /// <summary>
        /// Each type's fields, as the client reads them: 0 = 20 signed values, the state word, one more signed value;
        /// 1 = the state word; 2 = 6 values; 3 = 8; 4 = 6; 5 = 1; any other type nothing. A signed value's length is in
        /// bits 1-2 of its first byte, the state word's in bits 0-1. Bytes after the body are not part of it.
        /// </summary>
        [Theory]
        [InlineData(0, 22)]
        [InlineData(1, 1)]
        [InlineData(2, 6)]
        [InlineData(3, 8)]
        [InlineData(4, 6)]
        [InlineData(5, 1)]
        [InlineData(6, 0)]
        [InlineData(0xFF, 0)]
        public void Measure_EachTypeHasItsFields(byte type, int zeroFields)
        {
            byte[] body = Body(type, Zeros(zeroFields));
            Assert.Equal(body.Length, MovementFrame.Measure(body));
            Assert.Equal(body.Length, MovementFrame.Measure(body.Concat(new byte[] { 0xEE, 0xEE }).ToArray()));
            if (zeroFields > 0)
                Assert.Equal(-1, MovementFrame.Measure(body[..^1]));
            Assert.Equal(-1, MovementFrame.Measure(Header(type)[..5]));
        }

        /// <summary>Packed lengths: a signed value 0x06 has 3 extra bytes (bits 1-2), a state word 0x03 has 3 (bits 0-1).</summary>
        [Fact]
        public void Measure_ReadsEachValuesLength()
        {
            // Type 2: a 4-byte value, a 2-byte value (0x02: one extra), then four 1-byte values.
            byte[] body = Body(2, 0x06, 1, 2, 3, 0x02, 9, 0, 0, 0, 0);
            Assert.Equal(body.Length, MovementFrame.Measure(body));
            // Type 1: a state word with 3 extra bytes (0x03), whose value has no 0x10000000 bit.
            byte[] state = Body(1, 0x03, 0, 0, 0);
            Assert.Equal(state.Length, MovementFrame.Measure(state));
        }

        /// <summary>
        /// A state word with 0x10000000 (on a supporting entity) adds the platform block, 4 signed values, in types 0
        /// and 1; types 2-5 carry no state word, so never the block.
        /// </summary>
        [Fact]
        public void Measure_ThePlatformBlockFollowsAStateWordWithBit28()
        {
            // 0x10000441 << 2 | 3 = 0x40001107: four bytes, little endian.
            byte[] word = { 0x07, 0x11, 0x00, 0x40 };
            byte[] platform = { 0x02, 0x10, 0x00, 0x00, 0x08 };      // a 2-byte value, then three 1-byte values
            byte[] type1 = Body(1, word.Concat(platform).ToArray());
            Assert.Equal(type1.Length, MovementFrame.Measure(type1));
            Assert.Equal(-1, MovementFrame.Measure(type1[..^1]));
            Assert.True(new MovementFrame(type1).TryReadState(out uint state));
            Assert.Equal(0x10000441u, state);

            byte[] type0 = Body(0, Zeros(20).Concat(word).Append((byte)0).Concat(platform).ToArray());
            Assert.Equal(type0.Length, MovementFrame.Measure(type0));

            byte[] type5 = Body(5, 0x00);
            Assert.Equal(type5.Length, MovementFrame.Measure(type5.Concat(platform).ToArray()));
        }

        /// <summary>Read takes exactly one body off a packet and leaves what follows; Write gives the bytes back.</summary>
        [Fact]
        public void Read_TakesOneBody_AndWriteGivesItBack()
        {
            byte[] body = PlayerGoldenFrames.Full(new Vector3(1.5f, -2f, 0.25f), Quaternion.Identity, Vector3.Zero,
                PlayerGoldenFrames.OnGround, 7);
            var reader = new GamePacketReader(body.Concat(new byte[] { 0xAA, 0xBB }).ToArray());
            MovementFrame frame = MovementFrame.Read(reader);
            Assert.Equal(body, frame.Bytes);
            Assert.Equal(2u, reader.BytesRemaining);
            Assert.Equal(body, Wire.Write(frame.Write));
            Assert.Throws<EndOfStreamException>(() => MovementFrame.Read(new GamePacketReader(body[..^1])));
        }

        /// <summary>
        /// The server's full body (Creatures.MovementBody): header with the time and version 1, the 20 values in their
        /// smallest packed form, the state word 0x441 (standing) or 0x401 (moving) in 2 bytes, an empty trailing value.
        /// </summary>
        [Fact]
        public void Full_IsTheServersTypeZeroBody()
        {
            MovementFrame standing = MovementFrame.Full(0x11223344, new Vector3(1.5f, -2f, 0.25f), Quaternion.Identity, Vector3.Zero);
            Assert.Equal(Wire.Hex("00 44332211 01  B204 4306 C8  00 00 00 04350C  00 00 00  0000000000000000 00 00  0511 00"),
                standing.Bytes);
            Assert.Equal(standing.Length, MovementFrame.Measure(standing.Bytes));
            Assert.True(standing.TryReadState(out uint state));
            Assert.Equal(0x441u, state);
            Assert.Equal(0x11223344u, standing.Time);

            MovementFrame moving = MovementFrame.Full(1, Vector3.Zero, Quaternion.Identity, new Vector3(0f, 0f, -1f));
            Assert.True(moving.TryReadState(out state));
            Assert.Equal(0x401u, state);
            Assert.True(moving.TryReadVelocity(out Vector3 velocity));
            Assert.Equal(new Vector3(0f, 0f, -1f), velocity);
        }

        /// <summary>
        /// ToRemote moves the position of types 0 and 2 and copies the rest; any other body is returned as the same
        /// array (no copy).
        /// </summary>
        [Fact]
        public void ToRemote_MovesThePosition_AndLeavesOtherBodiesAlone()
        {
            byte[] walk = PlayerGoldenFrames.Move(new Vector3(10f, 20f, 30f), new Vector3(1f, 0f, 0f), 3);
            MovementFrame remote = new MovementFrame(walk).ToRemote(new Vector3(1f, -2f, 0.5f));
            Assert.False(ReferenceEquals(walk, remote.Bytes), "type 2: a new array");
            Assert.True(remote.TryRead(out Vector3? position, out _));
            Assert.Equal(new Vector3(11f, 18f, 30.5f), position);
            Assert.True(remote.TryReadVelocity(out Vector3 velocity));
            Assert.Equal(new Vector3(1f, 0f, 0f), velocity);

            foreach (byte[] other in new[] { PlayerGoldenFrames.State(PlayerGoldenFrames.Walking, 4),
                PlayerGoldenFrames.Turn(Quaternion.Identity, 5), new byte[] { 0x02, 1, 0, 0 }, Array.Empty<byte>() })
                Assert.True(ReferenceEquals(other, new MovementFrame(other).ToRemote(new Vector3(1f, 2f, 3f)).Bytes), Wire.Show(other));
        }

        /// <summary>The managed size of a byte array of <paramref name="length"/> (64-bit: 24 bytes of header, then the
        /// data rounded up to 8).</summary>
        private static long ArrayBytes(int length) => 24 + ((length + 7) & ~7);

        /// <summary>
        /// The relay's codec work per frame (the reads the player makes and the remote-frame copy) allocates one array of
        /// the copy's exact length and nothing else: before step W3.3, PositionUpdate.ToRemoteFrame allocated 232 bytes
        /// for this walking frame and 304 for the full one (measured on the base, Debug build, as below).
        /// </summary>
        [Fact]
        public void TheCodec_AllocatesOneArrayPerRelayedFrame()
        {
            byte[] walk = PlayerGoldenFrames.Move(Bravo.Position + new Vector3(0.6f, 0f, 0f), new Vector3(3f, 0f, 0f), 11);
            byte[] full = PlayerGoldenFrames.Full(Bravo.Position, Quaternion.Identity, Vector3.Zero, PlayerGoldenFrames.OnGround, 12);
            foreach (byte[] frame in new[] { walk, full })
            {
                var movement = new MovementFrame(frame);
                int remoteLength = movement.ToRemote(WorldFrame.RemoteOffset).Length;
                long perFrame = AllocatedPerCall(() =>
                {
                    movement.TryReadVelocity(out _);
                    movement.TryReadState(out _);
                    movement.TryRead(out _, out _);
                    _ = movement.Time;
                    movement.ToRemote(WorldFrame.RemoteOffset);
                });
                Assert.True(perFrame <= ArrayBytes(remoteLength),
                    $"type {frame[0]}: {perFrame} bytes per frame, more than one array of {remoteLength} ({ArrayBytes(remoteLength)} bytes)");
            }
        }

        /// <summary>
        /// The whole relay of a walking frame from Bravo to Alpha (the receive path's Player.ApplyMovement, then
        /// PlayerManager.RelayMovement to the viewer's queue) allocates no more than before step W3.3: 815 bytes per
        /// frame for ApplyMovement and 168 for RelayMovement alone, measured on the base with this loop (Debug build).
        /// </summary>
        [Fact]
        public void TheRelay_AllocatesNoMoreThanBeforeTheCodec()
        {
            using var world = new PlayerGoldenWorld();
            WorldSession alpha = world.InWorld(Alpha);
            WorldSession bravo = world.InWorld(Bravo, alpha);
            var walks = new MovementFrame[64];
            for (int i = 0; i < walks.Length; i++)
                walks[i] = new MovementFrame(PlayerGoldenFrames.Move(Bravo.Position + new Vector3(0.01f * i, 0f, 0f),
                    new Vector3(3f, 0f, 0f), (uint)(100 + i)));
            int at = 0;
            long relay = AllocatedPerCall(() => PlayerManager.RelayMovement(bravo.Player, walks[at++ % walks.Length]));
            long apply = AllocatedPerCall(() => bravo.Player.ApplyMovement(walks[at++ % walks.Length]));
            Assert.True(relay <= 168, $"RelayMovement: {relay} bytes per frame (168 before step W3.3)");
            Assert.True(apply <= 815, $"ApplyMovement: {apply} bytes per frame (815 before step W3.3)");
            Assert.NotEmpty(FakeWorld.Drain(alpha));
        }

        /// <summary>
        /// The per-viewer relay encode of a viewer served in this process (Phase 6; Phase 5 run C review 1, L1): a mover's
        /// body waits in the viewer's own queue (<see cref="WorldSession.QueueMovement"/>) and the viewer's Flush builds a
        /// PlayerUpdatePosition per body and its wire packet (<see cref="ZonePacket.Of(IWritable)"/>). Pinned at today's
        /// allocation (Debug build) for one queued body, over what the Flush of an empty queue allocates, so the encode can
        /// only get cheaper.
        /// </summary>
        [Fact]
        public void TheViewersFlush_EncodesARelayInNoMoreThanToday()
        {
            using var world = new PlayerGoldenWorld();
            WorldSession alpha = world.InWorld(Alpha);
            var link = (FakeLink)alpha.Link;
            byte[] remote = new MovementFrame(PlayerGoldenFrames.Move(Bravo.Position + new Vector3(0.6f, 0f, 0f),
                new Vector3(3f, 0f, 0f), 11)).ToRemote(WorldFrame.RemoteOffset).Bytes;
            FakeWorld.Drain(alpha);
            long empty = AllocatedPerCall(() =>
            {
                alpha.Flush();
                link.Sent.Clear();
            });
            long relay = AllocatedPerCall(() =>
            {
                alpha.QueueMovement(0x7701, remote);
                alpha.Flush();
                link.Sent.Clear();
            });
            Assert.True(relay - empty <= ViewerRelayBytes + 2 * CounterSlack,
                $"one relay in a viewer's Flush: {relay - empty} bytes ({relay} with the body, {empty} without), {ViewerRelayBytes} pinned");
        }

        /// <summary>Today's allocation of one relay in a viewer's Flush (<see cref="TheViewersFlush_EncodesARelayInNoMoreThanToday"/>):
        /// 1999 bytes with the body, 392 without, measured at Phase 6 (Debug build, three runs alike).</summary>
        private const long ViewerRelayBytes = 1607;

        /// <summary>
        /// The gateway path (Phase 6; Phase 5 run C review 1, L1): viewers on the separate gateway get a mover's body as
        /// one TunnelToExternalList per (mover, kind) a tick (<see cref="MovementFanout"/>), so the encode is once per relay
        /// and the per-viewer share is a destination in the list. Pinned at today's allocation (Debug build) of Queue for
        /// every viewer plus the Flush, for one viewer and for eight, on a gateway link that is open but not started (its
        /// queue is only filled, so nothing on another thread changes what this thread allocates).
        /// </summary>
        [Fact]
        public void TheGatewayFanout_AllocatesNoMoreThanToday()
        {
            using var world = new PlayerGoldenWorld();
            using var gateway = new IdleGatewayLink();
            byte[] remote = new MovementFrame(PlayerGoldenFrames.Move(Bravo.Position + new Vector3(0.6f, 0f, 0f),
                new Vector3(3f, 0f, 0f), 11)).ToRemote(WorldFrame.RemoteOffset).Bytes;
            var problems = new List<string>();
            foreach ((int viewers, long pinned) in new[] { (1, GatewayRelayBytes1), (8, GatewayRelayBytes8) })
            {
                List<WorldSession> sessions = Enumerable.Range(0, viewers)
                    .Select(i => new WorldSession(new RemoteClientLink(0x0100 + (ulong)i), null, "0.695.0",
                        ClientProtocol.LandmarkClientProtocol_709, ""))
                    .ToList();
                long relay = AllocatedPerCall(() =>
                {
                    foreach (WorldSession viewer in sessions)
                        MovementFanout.Queue(viewer, 0x7701, remote);
                    MovementFanout.Flush();
                });
                if (relay > pinned + CounterSlack)
                    problems.Add($"one relay to {viewers} gateway viewer(s): {relay} bytes ({relay / viewers} per viewer), {pinned} pinned");
            }
            Assert.Empty(problems);
        }

        /// <summary>Today's allocation of one gateway relay to one and to eight viewers (<see cref="TheGatewayFanout_AllocatesNoMoreThanToday"/>):
        /// 2959 and 4608 bytes (about 235 more per extra viewer), measured at Phase 6 (Debug build, three runs alike).</summary>
        private const long GatewayRelayBytes1 = 2959, GatewayRelayBytes8 = 4608;

        /// <summary>
        /// An open gateway link for <see cref="GatewayLink"/> that nobody reads or writes: a loopback connection whose link
        /// is never started, so what MovementFanout sends stays in the link's queue. Puts the previous link back on Dispose.
        /// </summary>
        private sealed class IdleGatewayLink : IDisposable
        {
            private static readonly FieldInfo LinkField = typeof(GatewayLink).GetField("link", BindingFlags.Static | BindingFlags.NonPublic)!;
            private readonly TcpListener listener = new(IPAddress.Loopback, 0);
            private readonly TcpClient server, client;
            private readonly InternalLink link;
            private readonly object previous;

            public IdleGatewayLink()
            {
                listener.Start();
                client = new TcpClient();
                client.Connect(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port);
                server = listener.AcceptTcpClient();
                link = new InternalLink(client);
                previous = LinkField.GetValue(null);
                LinkField.SetValue(null, link);
            }

            public void Dispose()
            {
                LinkField.SetValue(null, previous);
                link.Dispose();
                server.Dispose();
                client.Dispose();
                listener.Stop();
            }
        }

        /// <summary>
        /// What one measurement of <see cref="AllocatedPerCall"/> may read above the figure pinned from filtered runs: the
        /// thread's allocation counter moves in steps of its allocation context, and the state earlier tests leave (a full
        /// run read 1 byte more per call than three filtered runs). 8 bytes per call (32 KB over the 4096 calls) is far
        /// below one extra array per relay, which is what the ceilings are there to catch.
        /// </summary>
        private const long CounterSlack = 8;

        /// <summary>Bytes allocated per call of <paramref name="call"/> on this thread, after a warm-up, over 4096 calls.</summary>
        private static long AllocatedPerCall(Action call)
        {
            const int Calls = 4096;
            for (int i = 0; i < 256; i++)
                call();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < Calls; i++)
                call();
            return (GC.GetAllocatedBytesForCurrentThread() - before) / Calls;
        }
    }
}
