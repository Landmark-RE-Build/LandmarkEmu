namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The zone dispatcher (rewrite steps W0.4 + H1, docs/refactor-plan.md "Packet models") on a test-only family table:
    /// u8 / u16 / u32 / no sub, a header with a sequence, the [ZoneSubMap] hook, the [ZoneSubFallback], an unknown sub,
    /// a short header, trailing bytes, an unreadable body, a model without handler, directions, and the start-up checks.
    /// The last tests pin what the world server's dispatcher hands to the legacy path: every family that has not moved,
    /// and every sub of a family that moved in part (Command 0x1E: IgnoreRequest only, rewrite step W0.7).
    /// </summary>
    public sealed class ZoneDispatcherTests
    {
        private const ZoneBase U8 = (ZoneBase)0x7F01, U16 = (ZoneBase)0x7F02, U32 = (ZoneBase)0x7F03, NoSub = (ZoneBase)0x7F04,
            Mapped = (ZoneBase)0x7F05, Sequenced = (ZoneBase)0x7F06, Unmoved = (ZoneBase)0x7F07;

        private static readonly IReadOnlyDictionary<ZoneBase, ZoneFamily> Table = ZoneFamilies.Table(
            new ZoneFamily(U8, SubWidth.U8, true, "Test U8"),
            new ZoneFamily(U16, SubWidth.U16, true, "Test U16"),
            new ZoneFamily(U32, SubWidth.U32, true, "Test U32"),
            new ZoneFamily(NoSub, SubWidth.None, true, "Test none"),
            new ZoneFamily(Mapped, SubWidth.U8, true, "Test mapped"),
            new ZoneFamily(Sequenced, SubWidth.U8, true, "Test sequence", HeaderExtra.Sequence),
            new ZoneFamily(Unmoved, SubWidth.U8, true, "Test unmoved"));

        /// <summary>The test session: what the handlers saw.</summary>
        public sealed class TestSession
        {
            public List<string> Seen { get; } = new();
        }

        public static class Models
        {
            /// <summary>A u32 value.</summary>
            public abstract class Value : IReadable
            {
                public uint Number { get; private set; }
                public void Read(GamePacketReader reader) => Number = reader.ReadUInt();
            }

            [ZoneMessage(U8, 5, Direction.ToServer)] public sealed class U8Five : Value { }
            [ZoneMessage(U16, 0x105, Direction.ToServer)] public sealed class U16Big : Value { }
            [ZoneMessage(U32, 0x01020304, Direction.ToServer)] public sealed class U32Big : Value { }
            [ZoneMessage(NoSub, Direction.Both)] public sealed class Whole : Value { }
            [ZoneMessage(Mapped, 0x2F, Direction.ToServer)] public sealed class MappedTarget : Value { }
            [ZoneMessage(U8, 6, Direction.ToServer)] public sealed class Unhandled : Value { }
        }

        public static class Handlers
        {
            [ZoneMessageHandler] public static void Five(TestSession s, Models.U8Five m) => s.Seen.Add($"u8 {m.Number:X}");
            [ZoneMessageHandler] public static void Big(TestSession s, Models.U16Big m) => s.Seen.Add($"u16 {m.Number:X}");
            [ZoneMessageHandler] public static void Wide(TestSession s, Models.U32Big m) => s.Seen.Add($"u32 {m.Number:X}");
            [ZoneMessageHandler] public static void Whole(TestSession s, Models.Whole m) => s.Seen.Add($"whole {m.Number:X}");
            [ZoneMessageHandler] public static void Target(TestSession s, Models.MappedTarget m) => s.Seen.Add($"mapped {m.Number:X}");
        }

        [ZoneFamily(Mapped)]
        public static class MappedFamily
        {
            /// <summary>The client's 0x30 is the models' 0x2F (as InGamePurchase's TemplateProductCreate).</summary>
            [ZoneSubMap] public static uint Map(TestSession s, uint wireSub) => wireSub == 0x30 ? 0x2F : wireSub;

            [ZoneSubFallback] public static void Rest(TestSession s, SubMessage m)
                => s.Seen.Add($"fallback {m.Sub:X} wire {m.WireSub:X} body {Wire.Show(m.Body.ToArray())}");
        }

        [ZoneFamily(Sequenced)]
        public static class SequencedFamily
        {
            [ZoneSubFallback] public static void Rest(TestSession s, SubMessage m)
                => s.Seen.Add($"sequence {m.Sequence:X} sub {m.Sub:X} body {Wire.Show(m.Body.ToArray())}");
        }

        private static readonly Type[] TestTypes =
        {
            typeof(Models.U8Five), typeof(Models.U16Big), typeof(Models.U32Big), typeof(Models.Whole), typeof(Models.MappedTarget),
            typeof(Models.Unhandled), typeof(Handlers), typeof(MappedFamily), typeof(SequencedFamily),
        };

        private static ZoneDispatcher<TestSession> Dispatcher()
            => new(ZoneMessageRegistry.Build(TestTypes, Table), TestTypes);

        private static (ZoneDispatch<TestSession> Result, TestSession Session) Feed(string hex, Direction direction = Direction.ToServer)
        {
            var session = new TestSession();
            ZoneDispatch<TestSession> result = Dispatcher().Decode(session, Wire.Hex(hex), direction);
            result.Run(session);
            return (result, session);
        }

        [Theory]
        [InlineData("01 7F 05 44 33 22 11", "u8 11223344")]
        [InlineData("02 7F 05 01 44 33 22 11", "u16 11223344")]
        [InlineData("03 7F 04 03 02 01 44 33 22 11", "u32 11223344")]
        [InlineData("04 7F 44 33 22 11", "whole 11223344")]
        public void EachWidth_ReadsItsSub_AndCallsTheHandler(string packet, string seen)
        {
            (ZoneDispatch<TestSession> result, TestSession session) = Feed(packet);
            Assert.Equal(ZoneDispatchOutcome.Message, result.Outcome);
            Assert.Equal(seen, Assert.Single(session.Seen));
            Assert.Equal(0u, result.TrailingBytes);
        }

        [Fact]
        public void TheMapHook_RunsBeforeTheLookup()
        {
            (ZoneDispatch<TestSession> result, TestSession session) = Feed("05 7F 30 07 00 00 00");
            Assert.Equal(ZoneDispatchOutcome.Message, result.Outcome);
            Assert.Equal(0x2Fu, result.Sub);
            Assert.Equal("mapped 7", Assert.Single(session.Seen));
        }

        [Fact]
        public void ASubWithoutModel_GoesToTheFallback_WithItsRawBody()
        {
            (ZoneDispatch<TestSession> result, TestSession session) = Feed("05 7F 09 AA BB");
            Assert.Equal(ZoneDispatchOutcome.Fallback, result.Outcome);
            Assert.Equal("fallback 9 wire 9 body AA BB", Assert.Single(session.Seen));
            SubMessage message = Assert.IsType<SubMessage>(result.Message);
            Assert.Equal(Mapped, message.Family);
        }

        [Fact]
        public void TheSequenceExtra_IsReadBeforeTheSub()
        {
            (ZoneDispatch<TestSession> result, TestSession session) = Feed("06 7F 78 56 34 12 03 EE");
            Assert.Equal(ZoneDispatchOutcome.Fallback, result.Outcome);
            Assert.Equal("sequence 12345678 sub 3 body EE", Assert.Single(session.Seen));
        }

        [Fact]
        public void AnUnknownSub_WithoutFallback_StaysOnTheLegacyPath()
        {
            (ZoneDispatch<TestSession> result, TestSession session) = Feed("01 7F 09 00 00 00 00");
            Assert.Equal(ZoneDispatchOutcome.Legacy, result.Outcome);
            Assert.Empty(session.Seen);
        }

        [Theory]
        [InlineData("07 7F 05 00 00 00 00")]   // a family with nothing new-form
        [InlineData("13 00 05 00")]            // a family of the real table, not in this one
        [InlineData("01")]                     // shorter than a base
        public void APacketTheDispatcherDoesNotTake_IsLegacy(string packet)
            => Assert.Equal(ZoneDispatchOutcome.Legacy, Feed(packet).Result.Outcome);

        [Fact]
        public void Directions_AreSeparate()
        {
            Assert.Equal(ZoneDispatchOutcome.Legacy, Feed("01 7F 05 44 33 22 11", Direction.ToClient).Result.Outcome);
            // A Both model reads either way.
            Assert.Equal(ZoneDispatchOutcome.Message, Feed("04 7F 44 33 22 11", Direction.ToClient).Result.Outcome);
        }

        /// <summary>A short header in a family with a [ZoneFamily] class is dropped (the class owns every packet of it).</summary>
        [Theory]
        [InlineData("05 7F")]
        [InlineData("06 7F 78 56 34 12")]
        public void AShortHeader_InAFamilyWithAClass_IsDropped(string packet)
        {
            (ZoneDispatch<TestSession> result, TestSession session) = Feed(packet);
            Assert.Equal(ZoneDispatchOutcome.ShortHeader, result.Outcome);
            Assert.Empty(session.Seen);
        }

        /// <summary>
        /// A short header in a family that has models but no [ZoneFamily] class stays on the legacy path (rewrite step
        /// W0.7): the family's legacy model still gets everything no new-form model reads, short packets included, as
        /// before the family's first model existed.
        /// </summary>
        [Theory]
        [InlineData("01 7F")]
        [InlineData("02 7F 05")]
        [InlineData("03 7F 04 03 02")]
        public void AShortHeader_InAFamilyWithoutAClass_IsLegacy(string packet)
        {
            (ZoneDispatch<TestSession> result, TestSession session) = Feed(packet);
            Assert.Equal(ZoneDispatchOutcome.Legacy, result.Outcome);
            Assert.Empty(session.Seen);
        }

        [Fact]
        public void TrailingBytes_AreCounted_AndTheHandlerStillRuns()
        {
            (ZoneDispatch<TestSession> result, TestSession session) = Feed("01 7F 05 44 33 22 11 AA BB");
            Assert.Equal(ZoneDispatchOutcome.Message, result.Outcome);
            Assert.Equal(2u, result.TrailingBytes);
            Assert.Equal("u8 11223344", Assert.Single(session.Seen));
        }

        [Fact]
        public void AnUnreadableBody_IsDropped()
        {
            (ZoneDispatch<TestSession> result, TestSession session) = Feed("01 7F 05 44 33");
            Assert.Equal(ZoneDispatchOutcome.Unreadable, result.Outcome);
            Assert.NotNull(result.Error);
            Assert.Empty(session.Seen);
        }

        [Fact]
        public void AModelWithoutHandler_IsNoHandler()
        {
            (ZoneDispatch<TestSession> result, TestSession session) = Feed("01 7F 06 01 00 00 00");
            Assert.Equal(ZoneDispatchOutcome.NoHandler, result.Outcome);
            Assert.IsType<Models.Unhandled>(result.Message);
            Assert.Equal("Test U8", result.Family.StatsName);
            Assert.Empty(session.Seen);
        }

        // ---- start-up checks ------------------------------------------------------------------------------------------

        /// <summary>A legacy model (no family, sub or direction): no bare handler may take it.</summary>
        [ZoneMessage(ZoneMessageOpcode.KeepAlive)]
        public sealed class LegacyModel : IReadable { public void Read(GamePacketReader reader) { } }

        public static class BadHandlers
        {
            [ZoneMessageHandler] public static void OfALegacyModel(TestSession s, LegacyModel m) { }
        }

        public static class TwoHandlers
        {
            [ZoneMessageHandler] public static void One(TestSession s, Models.U8Five m) { }
            [ZoneMessageHandler] public static void Two(TestSession s, Models.U8Five m) { }
        }

        [ZoneFamily(Mapped)] public static class SecondMappedFamily { }

        [ZoneFamily((ZoneBase)0x7F09)] public static class UnknownFamily { }

        [ZoneFamily(U8)]
        public static class WrongMap
        {
            [ZoneSubMap] public static int Map(TestSession s, uint wireSub) => 0;
        }

        [Fact]
        public void StartUp_RefusesWhatCannotDispatch()
        {
            ZoneMessageRegistry registry = ZoneMessageRegistry.Build(TestTypes, Table);
            foreach (Type wrong in new[] { typeof(BadHandlers), typeof(TwoHandlers), typeof(UnknownFamily), typeof(WrongMap) })
                Assert.Throws<InvalidOperationException>(() => new ZoneDispatcher<TestSession>(registry, new[] { wrong }));
            Assert.Throws<InvalidOperationException>(() => new ZoneDispatcher<TestSession>(registry,
                new[] { typeof(MappedFamily), typeof(SecondMappedFamily) }));
        }

        /// <summary>
        /// A family with no new-form model for the client and no [ZoneFamily] class (W0.4): the world server's dispatcher
        /// takes none of its packets, so they go through the legacy codec and table exactly as before.
        /// </summary>
        [Fact]
        public void TheWorldsDispatcher_LeavesEveryFamilyToTheLegacyPath_UntilOneMoves()
        {
            FakeWorld.EnsureMessageTable();
            ZoneDispatcher<WorldSession> dispatcher = ZoneMessageManager.Instance.Dispatcher;
            Assert.NotNull(dispatcher);
            foreach (ZoneBase family in Enum.GetValues<ZoneBase>())
            {
                bool moved = ZoneMessageManager.Instance.Registry.HasModels(family, Direction.ToServer) || dispatcher.FamilyClasses.Contains(family);
                if (moved)
                    continue;
                byte[] packet = ZoneFamilies.All[family].Header(1).Concat(new byte[8]).ToArray();
                Assert.Equal(ZoneDispatchOutcome.Legacy, dispatcher.Decode(null, packet, Direction.ToServer).Outcome, $"{family}");
            }
        }

        /// <summary>
        /// Command 0x1E moved sub group by sub group (rewrite step W0.7, then Phase 5 lane L13): IgnoreRequest (sub 0x20), the
        /// social subs (0x10, 0x12, 0x14, 0x15, 0x18, 0x22, 0x23, 0x5B), the interaction / item subs (0x09, 0x16, 0x17, 0x49,
        /// 0x4C, 0x5A), the session / command subs (0x24, 0x34, 0x3B, 0x3F, 0x43, 0x47, 0x51, 0x52, 0x3F6) and the admin subs
        /// (0x3EA-0x500) read their models. The legacy CommandRequest is retired: the family has a [ZoneFamily] class, so every
        /// other sub goes to its fallback (CommandHandler.Other), and a packet too short for the u16 sub is a short header.
        /// </summary>
        [Fact]
        public void TheWorldsDispatcher_TakesTheModelledCommandSubs_TheRestByTheFallback()
        {
            FakeWorld.EnsureMessageTable();
            ZoneDispatcher<WorldSession> dispatcher = ZoneMessageManager.Instance.Dispatcher;
            Assert.Contains(ZoneBase.Command, dispatcher.FamilyClasses);
            ZoneMessageRegistry registry = ZoneMessageManager.Instance.Registry;
            var moved = new HashSet<uint>(registry.Places.Where(k => k.Family == ZoneBase.Command && k.Direction != Direction.ToClient)
                .Select(k => k.Sub ?? 0));
            Assert.Equal(new uint[]
            {
                CommandSub.InteractRequest, CommandSub.AddFriendRequest, CommandSub.RemoveFriendRequest,
                CommandSub.ConfirmFriendResponse, CommandSub.SetChatBubbleColor, CommandSub.PlayerSelect,
                CommandSub.FreeInteractionNpc, CommandSub.FriendsPositionRequest, CommandSub.IgnoreRequest,
                CommandSub.ChatChannelOn, CommandSub.ChatChannelOff, CommandSub.RequestPlayerPositions,
                CommandSub.HexPermissions_0x34, CommandSub.AFK, CommandSub.ReportRendererDump, CommandSub.StringCommand,
                CommandSub.ExecuteCommand, CommandSub.ItemDefinitionRequest, 0x4C, CommandSub.TeleportToLocation,
                CommandSub.TeleportToLocationEx, 0x5A, CommandSub.Random_0x5B,
                // the admin subs
                0x3EA, CommandSub.DeleteItem, CommandSub.ProfileBase,
                CommandSub.TeleportManagedToLocation,
                CommandSub.GameTime, CommandSub.ClientTime, CommandSub.GotoRequest, CommandSub.GotoWapointRequest, CommandSub.DeleteItemById,
                CommandSub.GetItemList, CommandSub.HideMe, CommandSub.GetItemInfo, CommandSub.AddAmmo, CommandSub.SpawnVehicle,
                CommandSub.DebugPathQueryRequest, CommandSub.PathingDataMonitorUpdateRequest, CommandSub.VerifyAdminTarget,
                CommandSub.ZonePlayerCount, CommandSub.ForceAddFriendRequest, CommandSub.ForceRemoveFriendRequest, CommandSub.RunSpeed,
                CommandSub.GriefBase, CommandSub.SpawnProp, CommandSub.DeleteAllProps, CommandSub.WeaponSet, CommandSub.PlacedEffect,
                CommandSub.SetModel, CommandSub.FreeFlyHide, CommandSub.VaultItemById, CommandSub.Random_0x4F3,
                CommandSub.CollectionItemById, 0x4FA, CommandSub.StorybricksRequestDiagnostics, CommandSub.OverflowItemById,
                CommandSub.BuybackItemById,
            }, moved.OrderBy(x => x).ToArray());
            byte[] ignore = Wire.Hex("1E 00 20 00").Concat(new byte[8 + 12 + 8 + 1]).ToArray();
            Assert.Equal(ZoneDispatchOutcome.Message, dispatcher.Decode(null, ignore, Direction.ToServer).Outcome);
            foreach (uint sub in Enumerable.Range(0, 0x600).Select(s => (uint)s).Where(s => !moved.Contains(s)))
            {
                byte[] packet = ZoneFamilies.All[ZoneBase.Command].Header(sub).Concat(new byte[64]).ToArray();
                Assert.Equal(ZoneDispatchOutcome.Fallback, dispatcher.Decode(null, packet, Direction.ToServer).Outcome, $"Command sub 0x{sub:X}");
            }
            Assert.Equal(ZoneDispatchOutcome.ShortHeader, dispatcher.Decode(null, Wire.Hex("1E 00 20"), Direction.ToServer).Outcome);
        }
    }
}
