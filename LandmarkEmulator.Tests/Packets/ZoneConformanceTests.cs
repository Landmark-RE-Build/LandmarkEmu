// ZoneConformanceTests.cs: the parser's conformance check (rewrite step W3.7, LandmarkEmulator.Parser/ZoneConformance.cs)
// on made-up models of a test family: each outcome, the difference line, the dump names, the report and the verb.

using LandmarkEmulator.Parser;

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <see cref="ZoneConformance"/>: a model that writes back what it read is a match; one that leaves bytes unread or
    /// writes them in another order is a mismatch with the first difference; a Read or Write that throws is reported
    /// with its model; a packet nobody models has no model. (ConformanceGoldenTests pins the captured dumps' report.)
    /// </summary>
    public sealed class ZoneConformanceTests
    {
        private const ZoneBase TestFamily = (ZoneBase)0x7F02;

        /// <summary>Writes back what it read.</summary>
        [ZoneMessage(TestFamily, 1, Direction.ToClient)]
        public sealed class Echo : ZoneMessage
        {
            public uint Value { get; set; }
            public override void Read(GamePacketReader reader) => Value = reader.ReadU32();
            public override void Write(GamePacketWriter writer) => writer.WriteU32(Value);
        }

        /// <summary>Reads a u16 and leaves the rest of the body unread.</summary>
        [ZoneMessage(TestFamily, 2, Direction.ToClient)]
        public sealed class Short : ZoneMessage
        {
            public ushort Value { get; set; }
            public override void Read(GamePacketReader reader) => Value = reader.ReadU16();
            public override void Write(GamePacketWriter writer) => writer.WriteU16(Value);
        }

        /// <summary>Writes its two bytes in the other order.</summary>
        [ZoneMessage(TestFamily, 3, Direction.ToClient)]
        public sealed class Swapped : ZoneMessage
        {
            public byte First { get; set; }
            public byte Second { get; set; }
            public override void Read(GamePacketReader reader) { First = reader.ReadU8(); Second = reader.ReadU8(); }
            public override void Write(GamePacketWriter writer) { writer.WriteU8(Second); writer.WriteU8(First); }
        }

        /// <summary>Writes a byte more than it read.</summary>
        [ZoneMessage(TestFamily, 4, Direction.ToClient)]
        public sealed class Longer : ZoneMessage
        {
            public byte Value { get; set; }
            public override void Read(GamePacketReader reader) => Value = reader.ReadU8();
            public override void Write(GamePacketWriter writer) { writer.WriteU8(Value); writer.WriteU8(0xEE); }
        }

        /// <summary>Its Write throws.</summary>
        [ZoneMessage(TestFamily, 5, Direction.ToClient)]
        public sealed class Unwritable : ZoneMessage
        {
            public override void Read(GamePacketReader reader) => reader.ReadU8();
            public override void Write(GamePacketWriter writer) => throw new InvalidOperationException("no write");
        }

        private static readonly ZoneMessageRegistry Registry = ZoneMessageRegistry.Build(
            new[] { typeof(Echo), typeof(Short), typeof(Swapped), typeof(Longer), typeof(Unwritable) },
            ZoneFamilies.Table(new ZoneFamily(TestFamily, SubWidth.U8, true, "Test U8")));

        private static ConformanceResult Check(string hex, bool fromClient = false)
            => ZoneConformance.Check("test", Wire.Hex(hex), fromClient, Registry);

        [Fact]
        public void AModelThatWritesBackWhatItRead_IsAMatch()
        {
            ConformanceResult result = Check("02 7F 01 44 33 22 11");
            Assert.Equal(ConformanceOutcome.Match, result.Outcome);
            Assert.Equal(nameof(Echo), result.Model);
            Assert.Equal("7 bytes", result.Detail);
            Assert.Equal("S>C", result.Direction);
        }

        [Fact]
        public void BytesTheModelLeftUnread_AreAMismatch()
        {
            ConformanceResult result = Check("02 7F 02 01 02 03 04");
            Assert.Equal(ConformanceOutcome.Mismatch, result.Outcome);
            Assert.Equal(nameof(Short), result.Model);
            Assert.Equal("captured 7 bytes, written 5: the written bytes are the capture's first 5 (not written: 03 04)", result.Detail);
        }

        [Fact]
        public void BytesWrittenInAnotherOrder_ShowTheFirstDifference()
        {
            ConformanceResult result = Check("02 7F 03 0A 0B");
            Assert.Equal(ConformanceOutcome.Mismatch, result.Outcome);
            Assert.Equal("captured 5 bytes, written 5: first difference at byte 3: captured 0A 0B, written 0B 0A", result.Detail);
        }

        [Fact]
        public void BytesWrittenAfterTheCapture_AreShown()
            => Assert.Equal("captured 4 bytes, written 5: the capture is the written bytes' first 4 (written after it: EE)",
                Check("02 7F 04 01").Detail);

        [Fact]
        public void AReadThatThrows_NamesItsModel()
        {
            ConformanceResult result = Check("02 7F 01 44");
            Assert.Equal(ConformanceOutcome.ReadFailed, result.Outcome);
            Assert.Equal(nameof(Echo), result.Model);
            Assert.True(Regex.IsMatch(result.Detail, "^[A-Za-z]+Exception: "), result.Detail);
        }

        [Fact]
        public void AWriteThatThrows_IsAWriteFailure()
        {
            ConformanceResult result = Check("02 7F 05 01");
            Assert.Equal(ConformanceOutcome.WriteFailed, result.Outcome);
            Assert.Equal("InvalidOperationException: no write", result.Detail);
        }

        [Fact]
        public void APacketNobodyModels_HasNoModel()
        {
            // The models are server packets: as a client packet nothing reads it, and the codec has no opcode for it.
            ConformanceResult result = Check("02 7F 01 44 33 22 11", fromClient: true);
            Assert.Equal(ConformanceOutcome.UnknownOpcode, result.Outcome);
            Assert.Null(result.Model);
            Assert.Equal("unknown (02 7F 01 44)", result.Opcode);
            Assert.Equal("C>S", result.Direction);
        }

        [Fact]
        public void TheSameBytes_HaveNoDifference()
        {
            Assert.Null(ZoneConformance.Difference(new byte[] { 1, 2 }, new byte[] { 1, 2 }));
            Assert.Null(ZoneConformance.Difference(Array.Empty<byte>(), Array.Empty<byte>()));
            Assert.Equal("captured 10 bytes, written 10: first difference at byte 0: captured 00 01 02 03 04 05 06 07, written FF 01 02 03 04 05 06 07",
                ZoneConformance.Difference(Enumerable.Range(0, 10).Select(i => (byte)i).ToArray(),
                    new byte[] { 0xFF }.Concat(Enumerable.Range(1, 9).Select(i => (byte)i)).ToArray()));
        }

        [Theory]
        [InlineData("0003_C_ClientIsReady_0x00000F00.bin", true)]
        [InlineData("0003_S_SendSelfToClient_0x00000F00.bin", false)]
        [InlineData("SendSelf.bin", false)]
        [InlineData("145-PropBase", false)]
        [InlineData("C_0001.bin", false)]
        [InlineData("unknown_12_0x26006500.bin", false)]
        public void ADumpsDirection_IsInItsName(string name, bool fromClient)
            => Assert.Equal(fromClient, ZoneConformance.IsClientDump(name));

        [Fact]
        public void TheReport_CountsEachGroup_AndListsWhatWasNotReproduced()
        {
            ConformanceResult[] results =
            {
                Check("02 7F 01 44 33 22 11"), Check("02 7F 01 01 00 00 00"),
                Check("02 7F 02 01 02 03"), Check("02 7F 02 01 02 03 04"),
                Check("02 7F 01 44", fromClient: true),
            };
            string expected =
                "== Summary (direction | opcode | model | outcome | packets)\n"
                + "C>S | unknown (02 7F 01 44) | - | unknown opcode | 1\n"
                + "S>C | unknown (02 7F 01 01) | Echo | match | 1\n"
                + "S>C | unknown (02 7F 01 44) | Echo | match | 1\n"
                + "S>C | unknown (02 7F 02 01) | Short | mismatch | 2\n"
                + "== Not reproduced (direction | opcode | model | outcome | source | detail)\n"
                + "C>S | unknown (02 7F 01 44) | - | unknown opcode | test | -\n"
                + "S>C | unknown (02 7F 02 01) | Short | mismatch | test | captured 6 bytes, written 5: the written bytes are the capture's first 5 (not written: 03)\n"
                + "S>C | unknown (02 7F 02 01) | Short | mismatch | (1 more)\n"
                + "== Totals\n"
                + "match: 2\nmismatch: 2\nread failed: 0\nwrite failed: 0\nno model: 0\nunknown opcode: 1\n";
            Assert.Equal(expected, ZoneConformance.Report(results, listedPerGroup: 1));
        }

        [Fact]
        public void TheVerb_WritesTheReportOfADumpFolder()
        {
            string root = Path.Combine(Path.GetTempPath(), "lmemu-conformance-" + Guid.NewGuid().ToString("N"));
            try
            {
                string dumps = Path.Combine(root, "dumps"), report = Path.Combine(root, "out");
                Directory.CreateDirectory(dumps);
                // A packet of no family and no opcode (the verb reads with the protocol's registry), and parse's index file.
                File.WriteAllBytes(Path.Combine(dumps, "0001_C_Test.bin"), Wire.Hex("02 7F 01 44"));
                File.WriteAllText(Path.Combine(dumps, "dumps-index.csv"), "not a packet");
                var options = new ParseCliOptions { Mode = "conformance", InputPath = dumps, OutDir = report };
                Assert.Equal(0, LandmarkEmulator.Parser.Parser.Verb("conformance").Run(options));

                string text = File.ReadAllText(Path.Combine(report, LandmarkEmulator.Parser.Parser.ConformanceReportFile));
                List<ConformanceResult> results = ZoneConformance.CheckDumps(dumps);
                Assert.Equal("0001_C_Test.bin", Assert.Single(results).Source);
                Assert.Equal(ZoneConformance.Report(results, LandmarkEmulator.Parser.Parser.ConformanceListedPerGroup), text);
                Assert.Contains("C>S | unknown (02 7F 01 44) | - | unknown opcode | 0001_C_Test.bin | -\n", text);
            }
            finally
            {
                if (Directory.Exists(root))
                    Directory.Delete(root, recursive: true);
            }
        }

        [Fact]
        public void TheVerb_RefusesAPathWithNothingToRead()
            => Assert.Equal(1, LandmarkEmulator.Parser.Parser.Verb("conformance").Run(
                new ParseCliOptions { Mode = "conformance", InputPath = Path.Combine(Path.GetTempPath(), "lmemu-conformance-none-" + Guid.NewGuid().ToString("N")) }));
    }
}
