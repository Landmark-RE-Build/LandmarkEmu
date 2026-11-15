// RetiredFamilyTests.cs: a family whose legacy SubRequestN model is retired (docs/packets/recipe.md "Retire"; Phase 4
// core-unblock) is read by the new-form dispatcher alone. Four checks per retired family, in place of the three
// opcode-table cases (OpcodeCodecTests) and the hostile-input round trip (ModelRoundTripTests) its legacy model had, so a
// retirement keeps the test count (the fourth since Phase 4 core step 3).
namespace LandmarkEmulator.Tests.Packets
{
    public sealed class RetiredFamilyTests
    {
        /// <summary>
        /// The families with a [ZoneFamily] handler class in the world server and no legacy client model on their base
        /// opcode (found by reflection, so a lane's retirement adds its family here by itself).
        /// </summary>
        public static IEnumerable<object[]> Retired()
        {
            var legacyBases = new HashSet<ushort>(ProtocolAssembly.Assembly.GetTypes()
                .Select(t => (Type: t, Attribute: t.GetCustomAttribute<ZoneMessageAttribute>()))
                .Where(x => x.Attribute != null && x.Attribute.IsLegacy() && typeof(IReadable).IsAssignableFrom(x.Type))
                .Select(x => BaseOf(x.Attribute.Opcode)));
            return typeof(ZoneMessageManager).Assembly.GetTypes()
                .Select(t => t.GetCustomAttribute<ZoneFamilyAttribute>())
                .Where(a => a != null && !legacyBases.Contains((ushort)a.Family))
                .Select(a => a.Family).Distinct().OrderBy(f => (ushort)f)
                .Select(f => new object[] { f });
        }

        /// <summary>The family base of a legacy opcode (its first two wire bytes, read as the client's u16).</summary>
        private static ushort BaseOf(ZoneMessageOpcode opcode)
        {
            byte[] bytes = ZoneOpcodeCodec.GetOpcodeBytes(opcode);
            return (ushort)(bytes[0] | bytes[1] << 8);
        }

        /// <summary>The legacy table has no reader for the family's base opcode any more.</summary>
        [Theory]
        [MemberData(nameof(Retired))]
        public void ARetiredFamily_HasNoLegacyReader(ZoneBase family)
        {
            FakeWorld.EnsureMessageTable();
            var opcode = (ZoneMessageOpcode)(uint)(((ushort)family & 0xFF) << 8 | (ushort)family >> 8);
            Assert.Null(ZoneMessageManager.Instance.GetZoneMessage(opcode, ClientProtocol.LandmarkClientProtocol_709));
            Assert.Contains(family, ZoneMessageManager.Instance.Dispatcher.FamilyClasses);
        }

        /// <summary>Every sub of the family is the dispatcher's (a model, or the family's fallback), never the legacy
        /// path's: a header with an unknown sub and a few body bytes goes to the fallback.</summary>
        [Theory]
        [MemberData(nameof(Retired))]
        public void ARetiredFamily_EverySubIsTheDispatchers(ZoneBase family)
        {
            FakeWorld.EnsureMessageTable();
            ZoneDispatcher<WorldSession> dispatcher = ZoneMessageManager.Instance.Dispatcher;
            ZoneFamily table = ZoneFamilies.All[family];
            uint maxSub = table.Width switch { SubWidth.U8 => 0xFF, SubWidth.U16 => 0x1FF, _ => 0x1FF };
            for (uint sub = 0; sub <= maxSub; sub++)
            {
                byte[] packet = table.Header(sub).Concat(new byte[16]).ToArray();
                ZoneDispatchOutcome outcome = dispatcher.Decode(null, packet, Direction.ToServer).Outcome;
                Assert.True(outcome != ZoneDispatchOutcome.Legacy, $"{family} sub 0x{sub:X}: {outcome}");
            }
        }

        /// <summary>The same with an empty body: a sub's model that cannot read nothing is Unreadable, a sub without one goes
        /// to the fallback; never the legacy path (Phase 4 core step 3).</summary>
        [Theory]
        [MemberData(nameof(Retired))]
        public void ARetiredFamily_EverySubWithAnEmptyBodyIsTheDispatchers(ZoneBase family)
        {
            FakeWorld.EnsureMessageTable();
            ZoneDispatcher<WorldSession> dispatcher = ZoneMessageManager.Instance.Dispatcher;
            ZoneFamily table = ZoneFamilies.All[family];
            uint maxSub = table.Width switch { SubWidth.U8 => 0xFF, SubWidth.U16 => 0x1FF, _ => 0x1FF };
            for (uint sub = 0; sub <= maxSub; sub++)
            {
                ZoneDispatchOutcome outcome = dispatcher.Decode(null, table.Header(sub), Direction.ToServer).Outcome;
                Assert.True(outcome != ZoneDispatchOutcome.Legacy && outcome != ZoneDispatchOutcome.ShortHeader,
                    $"{family} sub 0x{sub:X}, empty body: {outcome}");
            }
        }

        /// <summary>A packet shorter than the family's header (no sub) is dropped by the dispatcher, as for every family
        /// with a [ZoneFamily] class.</summary>
        [Theory]
        [MemberData(nameof(Retired))]
        public void ARetiredFamily_DropsAShortHeader(ZoneBase family)
        {
            FakeWorld.EnsureMessageTable();
            byte[] packet = ZoneFamilies.All[family].Header(0)[..2];
            Assert.Equal(ZoneDispatchOutcome.ShortHeader,
                ZoneMessageManager.Instance.Dispatcher.Decode(null, packet, Direction.ToServer).Outcome);
        }

        /// <summary>The list is not empty: FirstTimeEvent 0x6D retired its legacy model first (Phase 4 core-unblock).</summary>
        [Fact]
        public void TheRetiredFamilies_IncludeFirstTimeEvent()
            => Assert.Contains(Retired(), r => (ZoneBase)r[0] == ZoneBase.FirstTimeEvent);
    }
}
