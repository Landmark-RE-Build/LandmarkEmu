namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// Checks shared by the player goldens (Rules/Player*GoldenTests.cs): every scenario runs twice and the two runs must
    /// give the same bytes before a golden is compared or recorded, so a scenario that depends on real time, thread
    /// timing or leftover state fails here with both versions shown, instead of recording a golden that only matches by
    /// luck.
    /// </summary>
    public static class PlayerGoldenAssert
    {
        /// <summary>The opcode the server's codec reads from a whole wire packet (null when unknown).</summary>
        public static ZoneMessageOpcode? OpcodeOf(byte[] packet) => ZoneOpcodeCodec.GetOpcode(packet).Item1;

        public static void SamePackets(string what, IReadOnlyList<byte[]> first, IReadOnlyList<byte[]> second)
        {
            if (first.Count != second.Count)
                Assert.Fail($"{what}: the second run sent {second.Count} packet(s), the first {first.Count}:\n  first:  "
                    + string.Join(", ", first.Select(OpcodeOf)) + "\n  second: " + string.Join(", ", second.Select(OpcodeOf)));
            for (int i = 0; i < first.Count; i++)
                if (Golden.DescribeDifference(first[i], second[i]) is string difference)
                    Assert.Fail($"{what}: packet {i} ({OpcodeOf(first[i])}) differs between two runs of the same scenario: {difference}");
        }

        public static void SameSteps(IReadOnlyList<(string Name, List<byte[]> A, List<byte[]> B)> first,
            IReadOnlyList<(string Name, List<byte[]> A, List<byte[]> B)> second)
        {
            Assert.Equal(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++)
            {
                SamePackets($"step {first[i].Name} (first player)", first[i].A, second[i].A);
                SamePackets($"step {first[i].Name} (second player)", first[i].B, second[i].B);
            }
        }

        public static void SameText(string what, string first, string second)
        {
            if (first == second)
                return;
            string[] a = first.Split('\n'), b = second.Split('\n');
            int line = 0;
            while (line < a.Length && line < b.Length && a[line] == b[line])
                line++;
            Assert.Fail($"{what}: two runs of the same scenario differ at line {line + 1}:\n  first:  "
                + (line < a.Length ? a[line] : "(end)") + "\n  second: " + (line < b.Length ? b[line] : "(end)"));
        }

        /// <summary>One packet as a text line: its opcode name and its bytes in hex (for text goldens).</summary>
        public static string Line(byte[] packet) => $"{OpcodeOf(packet)?.ToString() ?? "?"} {Convert.ToHexString(packet)}";
    }
}
