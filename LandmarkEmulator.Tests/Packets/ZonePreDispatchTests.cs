// ZonePreDispatchTests.cs: the pre-dispatch handlers of the zone receive path, their binding and their order (rewrite
// step H4, docs/refactor-plan.md "Handlers").
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The pre-dispatch handlers of the receive path (rewrite step H4, docs/refactor-plan.md "Handlers"): the dispatcher
    /// binds one <c>[ZonePreDispatch]</c> method per stage and asks it at its stage, start-up refuses a second handler for
    /// a stage or a wrong signature, and the world server registers exactly the four of today's receive path in their
    /// order (movement, the WorldEditing fast path, its unknown-opcode fallback, telemetry).
    /// </summary>
    public sealed class ZonePreDispatchTests
    {
        public sealed class TestSession
        {
            public List<string> Seen { get; } = new();
        }

        public static class Stages
        {
            [ZonePreDispatch(ZonePreDispatchStage.PositionUpdateChannel)]
            public static bool Movement(TestSession s, byte[] packet)
            {
                s.Seen.Add($"movement {Wire.Show(packet)}");
                return true;
            }

            [ZonePreDispatch(ZonePreDispatchStage.BeforeOpcode)]
            public static bool Before(TestSession s, byte[] packet)
            {
                s.Seen.Add($"before {Wire.Show(packet)}");
                return packet.Length > 0 && packet[0] == 0x0C;
            }

            [ZonePreDispatch(ZonePreDispatchStage.BeforeModel)]
            public static bool Model(TestSession s, ZoneMessageOpcode opcode, byte[] body)
            {
                s.Seen.Add($"model {opcode} {Wire.Show(body)}");
                return opcode == ZoneMessageOpcode.KeepAlive;
            }
        }

        public static class SecondBeforeOpcode
        {
            [ZonePreDispatch(ZonePreDispatchStage.BeforeOpcode)]
            public static bool Again(TestSession s, byte[] packet) => false;
        }

        public static class WrongRawSignature
        {
            [ZonePreDispatch(ZonePreDispatchStage.UnknownOpcode)]
            public static void NoAnswer(TestSession s, byte[] packet) { }
        }

        public static class WrongModelSignature
        {
            [ZonePreDispatch(ZonePreDispatchStage.BeforeModel)]
            public static bool NoOpcode(TestSession s, byte[] body) => false;
        }

        public static class UndefinedStage
        {
            [ZonePreDispatch((ZonePreDispatchStage)9)]
            public static bool Nowhere(TestSession s, byte[] packet) => false;
        }

        private static ZoneDispatcher<TestSession> Dispatcher(params Type[] types)
            => new(ZoneMessageRegistry.Build(Array.Empty<Type>(), ZoneFamilies.Table()), types);

        [Fact]
        public void EachStage_AsksItsHandler_AndReturnsWhetherItTookThePacket()
        {
            ZoneDispatcher<TestSession> dispatcher = Dispatcher(typeof(Stages));
            var s = new TestSession();
            Assert.True(dispatcher.PreDispatch(ZonePreDispatchStage.PositionUpdateChannel, s, new byte[] { 1, 2 }));
            Assert.True(dispatcher.PreDispatch(ZonePreDispatchStage.BeforeOpcode, s, new byte[] { 0x0C, 0x01 }));
            Assert.False(dispatcher.PreDispatch(ZonePreDispatchStage.BeforeOpcode, s, new byte[] { 0x63, 0x00 }));
            // A stage without a handler takes nothing (and calls nothing).
            Assert.False(dispatcher.PreDispatch(ZonePreDispatchStage.UnknownOpcode, s, new byte[] { 0xFF }));
            Assert.True(dispatcher.PreDispatch(s, ZoneMessageOpcode.KeepAlive, new byte[] { 3 }));
            Assert.False(dispatcher.PreDispatch(s, ZoneMessageOpcode.ChatBase, Array.Empty<byte>()));
            Assert.Equal(new[] { "movement 01 02", "before 0C 01", "before 63 00", "model KeepAlive 03", "model ChatBase " },
                s.Seen.ToArray());
            Assert.Throws<ArgumentOutOfRangeException>(() => dispatcher.PreDispatch(ZonePreDispatchStage.BeforeModel, s, Array.Empty<byte>()));
        }

        [Fact]
        public void WithoutHandlers_NothingIsTaken()
        {
            ZoneDispatcher<TestSession> dispatcher = Dispatcher();
            var s = new TestSession();
            foreach (ZonePreDispatchStage stage in new[] { ZonePreDispatchStage.PositionUpdateChannel, ZonePreDispatchStage.BeforeOpcode,
                ZonePreDispatchStage.UnknownOpcode })
                Assert.False(dispatcher.PreDispatch(stage, s, new byte[] { 0x0C, 0x01 }));
            Assert.False(dispatcher.PreDispatch(s, ZoneMessageOpcode.CommerceSessionRequest, Array.Empty<byte>()));
            Assert.Empty(dispatcher.PreDispatchHandlers);
        }

        [Fact]
        public void StartUp_RefusesASecondHandlerOfAStage_AndWrongSignatures()
        {
            Assert.Throws<InvalidOperationException>(() => Dispatcher(typeof(Stages), typeof(SecondBeforeOpcode)));
            Assert.Throws<InvalidOperationException>(() => Dispatcher(typeof(WrongRawSignature)));
            Assert.Throws<InvalidOperationException>(() => Dispatcher(typeof(WrongModelSignature)));
            Assert.Throws<InvalidOperationException>(() => Dispatcher(typeof(UndefinedStage)));
        }

        /// <summary>The world server's receive path: its four pre-dispatch handlers, one per stage, in today's order.</summary>
        [Fact]
        public void TheWorldServer_RegistersTodaysReceivePath()
        {
            FakeWorld.EnsureMessageTable();
            const string handlers = "LandmarkEmulator.WorldServer.Network.Handlers.";
            Assert.Equal(new[]
            {
                $"PositionUpdateChannel {handlers}MovementHandler.Position",
                $"BeforeOpcode {handlers}WorldEditingHandler.Cursor",
                $"UnknownOpcode {handlers}WorldEditingHandler.UnknownOpcode",
                $"BeforeModel {handlers}TelemetryHandler.Report",
            }, ZoneMessageManager.Instance.Dispatcher.PreDispatchHandlers.OrderBy(h => h.Key).Select(h => $"{h.Key} {h.Value}").ToArray());
        }

        /// <summary>CommerceSessionResponse's default is the five bytes the receive path wrote by hand before H4.</summary>
        [Fact]
        public void CommerceSessionResponse_Default_IsFalseAndAnEmptyTicket()
            => Assert.Equal("00 00 00 00 00", Wire.Show(Wire.Write(new CommerceSessionResponse())));
    }
}
