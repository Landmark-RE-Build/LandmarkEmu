namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The parser's zone decoding through the registry (rewrite step W0.6, LandmarkEmulator.Parser/ZoneDecoding.cs): a
    /// new-form model is read in its own direction only, a legacy model both ways, a packet nobody models gives null.
    /// (ParserGoldenTests pins the JSON of the captured dumps.)
    /// </summary>
    public sealed class ParserDecodingTests
    {
        private const ZoneBase TestFamily = (ZoneBase)0x7F01;

        [ZoneMessage(TestFamily, 2, Direction.ToClient)]
        public sealed class ServerNote : ZoneMessage
        {
            public uint Value { get; set; }
            public override void Read(GamePacketReader reader) => Value = reader.ReadU32();
            public override void Write(GamePacketWriter writer) => writer.WriteU32(Value);
        }

        /// <summary>
        /// A legacy model of the test's own, at KeepAlive's opcode (rewrite step W3.8: KeepAlive itself, the example until
        /// then, is on its new-form model; legacy models have no direction, so the parser reads one both ways).
        /// </summary>
        [ZoneMessage(ZoneMessageOpcode.KeepAlive)]
        public sealed class LegacyNote : IReadable, IWritable
        {
            public uint Value { get; set; }
            public void Read(GamePacketReader reader) => Value = reader.ReadU32();
            public void Write(GamePacketWriter writer) => writer.WriteU32(Value);
        }

        private static readonly ZoneMessageRegistry Registry = ZoneMessageRegistry.Build(new[] { typeof(ServerNote), typeof(LegacyNote) },
            ZoneFamilies.Table(new ZoneFamily(TestFamily, SubWidth.U8, true, "Test U8")));

        private static IReadable Decode(string hex, bool fromClient)
        {
            byte[] data = Wire.Hex(hex);
            (ZoneMessageOpcode? opcode, int offset) = ZoneOpcodeCodec.GetOpcode(data);
            return LandmarkEmulator.Parser.ZoneDecoding.Decode(Registry, data, fromClient, opcode, offset);
        }

        [Fact]
        public void ANewFormModel_IsReadInItsDirection()
        {
            Assert.Equal(0x11223344u, Assert.IsType<ServerNote>(Decode("01 7F 02 44 33 22 11", fromClient: false)).Value);
            Assert.Null(Decode("01 7F 02 44 33 22 11", fromClient: true));
        }

        [Fact]
        public void ALegacyModel_IsReadBothWays()
        {
            byte[] body = Wire.Write(new LegacyNote { Value = 7 });
            string hex = Wire.Show(ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.KeepAlive).Concat(body).ToArray());
            Assert.Equal(7u, Assert.IsType<LegacyNote>(Decode(hex, fromClient: true)).Value);
            Assert.Equal(7u, Assert.IsType<LegacyNote>(Decode(hex, fromClient: false)).Value);
        }

        [Fact]
        public void APacketNobodyModels_IsNull()
            => Assert.Null(Decode("01 7F 09 00", fromClient: false));
    }
}
