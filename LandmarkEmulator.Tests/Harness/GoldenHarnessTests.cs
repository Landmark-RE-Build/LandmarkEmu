namespace LandmarkEmulator.Tests.Harness
{
    /// <summary>
    /// Self-tests of the golden harness (<see cref="Golden"/>). Every case except the last runs against a scratch
    /// folder inside the test output folder (deleted afterwards), with recording switched on or off explicitly, so
    /// these tests never touch <c>LandmarkEmulator.Tests/Golden</c> and never depend on <c>GOLDEN_RECORD</c>.
    /// </summary>
    public sealed class GoldenHarnessTests : IDisposable
    {
        private readonly string root = Path.Combine(AppContext.BaseDirectory, "golden-selftest", Guid.NewGuid().ToString("N"));
        private Golden.Store Recording => new(root, Record: true);
        private Golden.Store Comparing => new(root, Record: false);

        public void Dispose()
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
            string parent = Path.GetDirectoryName(root)!;
            if (Directory.Exists(parent) && !Directory.EnumerateFileSystemEntries(parent).Any())
                Directory.Delete(parent);
        }

        private static byte[] Counting(int length) => Enumerable.Range(0, length).Select(i => (byte)i).ToArray();

        [Fact]
        public void RecordMode_WritesTheFile_InTheHexForm_AndTheSameBytesThenMatch()
        {
            Golden.Match(Recording, "Area/Sub/Case", Counting(18), "eighteen counting bytes");

            string path = Path.Combine(root, "Area", "Sub", "Case.hex");
            Assert.True(File.Exists(path), "record mode creates the folders and the file");
            Assert.Equal("# eighteen counting bytes\n"
                + "00000000  00 01 02 03 04 05 06 07 08 09 0A 0B 0C 0D 0E 0F\n"
                + "00000010  10 11\n", File.ReadAllText(path));

            Golden.Match(Comparing, "Area/Sub/Case", Counting(18));
        }

        [Fact]
        public void AChangedByte_Fails_WithItsOffsetAndBothSides()
        {
            Golden.Match(Recording, "Case", Counting(40));
            byte[] changed = Counting(40);
            changed[0x21] = 0xFF;

            XunitException e = Assert.Throws<XunitException>(() => Golden.Match(Comparing, "Case", changed));
            Assert.Contains("first difference at offset 0x21", e.Message);
            Assert.Contains("[21]", e.Message);   // the expected byte, bracketed
            Assert.Contains("[FF]", e.Message);   // the actual byte, bracketed
        }

        [Fact]
        public void ALongerOrShorterOutput_Fails()
        {
            Golden.Match(Recording, "Case", Counting(5));
            Assert.Contains("expected 5 bytes, got 6", Assert.Throws<XunitException>(() => Golden.Match(Comparing, "Case", Counting(6))).Message);
            Assert.Contains("expected 5 bytes, got 4", Assert.Throws<XunitException>(() => Golden.Match(Comparing, "Case", Counting(4))).Message);
        }

        [Fact]
        public void AMissingGolden_Fails_AndIsNotCreated()
        {
            XunitException e = Assert.Throws<XunitException>(() => Golden.Match(Comparing, "Nowhere/Case", Counting(3)));
            Assert.Contains("missing", e.Message);
            Assert.False(File.Exists(Path.Combine(root, "Nowhere", "Case.hex")), "a normal run never records");
            Assert.Throws<XunitException>(() => Golden.MatchText(Comparing, "Nowhere/Text", "x"));
            Assert.Throws<XunitException>(() => Golden.MatchPackets(Comparing, "Nowhere/Packets", new[] { Counting(2) }));
            Assert.False(Directory.Exists(Path.Combine(root, "Nowhere")));
        }

        [Fact]
        public void AnEmptyOutput_IsAFileWithCommentsOnly()
        {
            Golden.Match(Recording, "Empty", Array.Empty<byte>(), "nothing");
            Assert.Equal("# nothing\n", File.ReadAllText(Path.Combine(root, "Empty.hex")));
            Golden.Match(Comparing, "Empty", Array.Empty<byte>());
            Assert.Throws<XunitException>(() => Golden.Match(Comparing, "Empty", new byte[] { 0 }));
        }

        [Fact]
        public void CommentsAndLineEndings_AreNotCompared()
        {
            string path = Path.Combine(root, "Hand.hex");
            Directory.CreateDirectory(root);
            // A CRLF checkout of a file with an edited comment still matches.
            File.WriteAllText(path, "# any words\r\n# more words\r\n00000000  0A 0B\r\n");
            Golden.Match(Comparing, "Hand", new byte[] { 0x0A, 0x0B });
        }

        [Fact]
        public void AHandEditedFileWithALostLine_IsReported_NotMisread()
        {
            string path = Path.Combine(root, "Broken.hex");
            Directory.CreateDirectory(root);
            File.WriteAllText(path, "00000000  00 01 02 03 04 05 06 07 08 09 0A 0B 0C 0D 0E 0F\n00000020  20\n");
            Assert.Throws<InvalidDataException>(() => Golden.Match(Comparing, "Broken", Counting(17)));
        }

        [Fact]
        public void Packets_OneBlockPerPacket_CountAndBytesCompared()
        {
            // ZoneDoneSendingInitialData-style two-byte opcodes; the block lines name what GetOpcode reads.
            var packets = new List<byte[]> { new byte[] { 0x13, 0x00, 0x01 }, Array.Empty<byte>(), Counting(20) };
            Golden.MatchPackets(Recording, "Seq", packets, "three packets");

            string[] lines = File.ReadAllText(Path.Combine(root, "Seq.hex")).Split('\n');
            Assert.Equal("# three packets", lines[0]);
            Assert.True(lines[1].StartsWith("## packet 0: ") && lines[1].EndsWith(", 3 bytes"), lines[1]);
            Assert.Equal("00000000  13 00 01", lines[2]);
            Assert.True(lines[3].StartsWith("## packet 1: ") && lines[3].EndsWith(", 0 bytes"), lines[3]);
            Assert.True(lines[4].StartsWith("## packet 2: "), lines[4]);
            Assert.Equal("00000000  00 01 02 03 04 05 06 07 08 09 0A 0B 0C 0D 0E 0F", lines[5]);

            Golden.MatchPackets(Comparing, "Seq", packets);

            XunitException count = Assert.Throws<XunitException>(() => Golden.MatchPackets(Comparing, "Seq", packets.Take(2).ToList()));
            Assert.Contains("expected 3 packet(s), got 2", count.Message);

            var changed = packets.Select(p => (byte[])p.Clone()).ToList();
            changed[2][19] = 0x77;
            XunitException bytes = Assert.Throws<XunitException>(() => Golden.MatchPackets(Comparing, "Seq", changed));
            Assert.Contains("packet 2", bytes.Message);
            Assert.Contains("first difference at offset 0x13", bytes.Message);

            // Bytes moved from one packet into the next are a difference too, though the concatenation is equal.
            var regrouped = new List<byte[]> { new byte[] { 0x13, 0x00 }, new byte[] { 0x01 }, Counting(20) };
            Assert.Throws<XunitException>(() => Golden.MatchPackets(Comparing, "Seq", regrouped));
        }

        [Fact]
        public void Text_RecordsAndCompares_LineByLine()
        {
            Golden.MatchText(Recording, "Dump", "alpha\nbeta\n# not a comment: inside the text\n", "a text dump");
            Assert.Equal("# a text dump\nalpha\nbeta\n# not a comment: inside the text\n", File.ReadAllText(Path.Combine(root, "Dump.txt")));

            Golden.MatchText(Comparing, "Dump", "alpha\r\nbeta\r\n# not a comment: inside the text");
            XunitException e = Assert.Throws<XunitException>(() => Golden.MatchText(Comparing, "Dump", "alpha\nBETA\n# not a comment: inside the text\n"));
            // The file's own line number: the comment line, alpha, then beta on line 3.
            Assert.Contains("at line 3 of the file", e.Message);
            Assert.Contains("BETA", e.Message);
            Assert.Throws<XunitException>(() => Golden.MatchText(Comparing, "Dump", "alpha\nbeta\n"));
        }

        [Fact]
        public void RecordingTheSameNameTwiceWithDifferentContent_Fails()
        {
            Golden.Match(Recording, "Twice", Counting(2));
            Golden.Match(Recording, "Twice", Counting(2));   // the same output again: fine
            Assert.Throws<XunitException>(() => Golden.Match(Recording, "Twice", Counting(3)));
        }

        [Fact]
        public void RecordMode_LeavesAnEqualFileUntouched()
        {
            Golden.Match(Recording, "Stable", Counting(4));
            string path = Path.Combine(root, "Stable.hex");
            var written = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(path, written);
            Golden.Match(new Golden.Store(root, Record: true), "Stable", Counting(4));
            Assert.Equal(written, File.GetLastWriteTimeUtc(path));
        }

        [Theory]
        [InlineData("")]
        [InlineData("../Escape")]
        [InlineData("Area/../Escape")]
        [InlineData("/Absolute")]
        [InlineData("C:/Absolute")]
        [InlineData("Area\\Case")]
        [InlineData("Area//Case")]
        public void NamesOutsideTheGoldenFolder_AreRefused(string name)
            => Assert.Throws<ArgumentException>(() => Golden.Match(Recording, name, Counting(1)));

        /// <summary>
        /// The one golden of the harness itself, in the repository: proves the source-tree path (through
        /// <see cref="Repo"/>) and the committed file format work end to end. Its bytes are constants, not server
        /// output.
        /// </summary>
        /// <summary>
        /// The collection asserts of the test framework (Framework/Xunit.cs) name every item, not the first few (Phase 6:
        /// a ratchet or coverage test whose list is long showed only the start of it), and Assert.All every failing item.
        /// </summary>
        [Fact]
        public void TheCollectionAsserts_NameEveryItem()
        {
            List<int> many = Enumerable.Range(1000, 100).ToList();
            string empty = Assert.Throws<XunitException>(() => Assert.Empty(many)).Message;
            Assert.True(many.All(i => empty.Contains(i.ToString())), empty);
            string contains = Assert.Throws<XunitException>(() => Assert.Contains(many, i => i < 0)).Message;
            Assert.True(many.All(i => contains.Contains(i.ToString())), contains);
            string single = Assert.Throws<XunitException>(() => Assert.Single(many)).Message;
            Assert.True(many.All(i => single.Contains(i.ToString())), single);
            string equal = Assert.Throws<XunitException>(() => Assert.Equal(many, many.Append(1).ToList())).Message;
            Assert.True(many.All(i => equal.Contains(i.ToString())), equal);
            string all = Assert.Throws<XunitException>(() => Assert.All(many, i => Assert.True(i % 10 != 3, $"odd {i}"))).Message;
            Assert.True(many.Where(i => i % 10 == 3).All(i => all.Contains($"odd {i}")) && all.Contains("10 of 100 items"), all);
        }

        [Fact]
        public void TheRepositoryGolden_IsFoundInTheSourceTree()
            => Golden.Match("Harness/Sample", Counting(33), "harness sample: the bytes 00..20 (constants, not server output)");
    }
}
