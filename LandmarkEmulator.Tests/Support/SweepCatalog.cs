namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// The inputs of the sub-sweep golden (Handlers/SubSweepGoldenTests.cs; docs/refactor-plan.md, step 1b-sweep): every
    /// zone family the 0.695 client knows, with the width of its sub-opcode and the sub numbers to feed, read from
    /// <c>Tests/Data/client-subs-695.tsv</c> (numbers only; the file's header says where they come from).
    ///
    /// <para>Why a fixed table and not the server's own lists: the sweep must feed the same packets before and after
    /// every step of the rework, while the rework renames, moves and replaces the server's sub constants and models.
    /// The client's numbers do not change, so they are the stable input. The width column is the server's reading
    /// today (its model, enum or codec); <c>SubSweepGoldenTests.TheTablesWidths_AreWhatTheServerReads</c> checks it
    /// against the server for as long as the old <c>SubRequestN</c> models exist.</para>
    /// </summary>
    public static class SweepCatalog
    {
        /// <summary>The table's path in the repository (read from the source tree; no csproj item needed).</summary>
        public static readonly string[] TablePath = { "LandmarkEmulator.Tests", "Data", "client-subs-695.tsv" };

        /// <summary>One row of the table: a sub-opcode of a family (or a client class without a constant sub).</summary>
        public sealed record SubRow(long? Sub, string Direction, string Source, string ServerName);

        /// <summary>One family: its base opcode, the server's name for it, how the sub is written, and its rows.</summary>
        public sealed record Family(ushort Base, string Name, string Width, string WidthSource, IReadOnlyList<SubRow> Rows)
        {
            /// <summary>"0x001E": the base as four hex digits, so files and test rows sort in opcode order.</summary>
            public string Key => $"0x{Base:X4}";

            /// <summary>The golden's file name below <c>Golden/Sweep</c>: the key and the server's name, if any.</summary>
            public string GoldenName => Name.Length > 0 ? $"{Key}-{Name}" : Key;

            /// <summary>The sub-opcode's size in bytes (0 for a family without one).</summary>
            public int WidthBytes => Width switch
            {
                "none" => 0,
                "u8" => 1,
                "u16" => 2,
                "u32" => 4,
                _ => throw new InvalidDataException($"family {Key}: unknown width '{Width}'"),
            };

            /// <summary>
            /// True when the sweep feeds all 256 sub values: every u8 family, whatever its width source. Where the server
            /// reads the sub itself (its model or its enum) any byte a client sends reaches the server's own sub
            /// decision; where it does not (<c>unread</c>: dropped before the sub matters; <c>body</c>: the byte is the
            /// start of a body the model reads, keeps or ignores) all 256 values pin that the server really does nothing
            /// different with any of them, so a step that starts reading the sub there shows up in the golden.
            /// </summary>
            public bool AllByteValues => Width == "u8";

            /// <summary>
            /// The sub numbers the sweep feeds, ascending: all 256 for <see cref="AllByteValues"/>, otherwise every
            /// distinct number of the rows; a single <c>null</c> (no sub bytes) for a family without a sub-opcode.
            /// Rows whose sub is not a compiled constant ('-') have no number to feed and are skipped.
            /// </summary>
            public IReadOnlyList<long?> SubsToFeed()
            {
                if (WidthBytes == 0)
                    return new long?[] { null };
                if (AllByteValues)
                    return Enumerable.Range(0, 256).Select(v => (long?)v).ToList();
                return Rows.Where(r => r.Sub != null).Select(r => r.Sub).Distinct().OrderBy(s => s).ToList();
            }

            /// <summary>
            /// The wire packet for <paramref name="sub"/> and <paramref name="body"/>: the base as the client writes it
            /// (u16, little endian: 0x10C = <c>0C 01</c>), the sub in the family's width (little endian), the body.
            /// This is built by hand on purpose, not through the server's opcode codec: the sweep's input must not move
            /// when the codec does.
            /// </summary>
            public byte[] Wire(long? sub, byte[] body)
            {
                var wire = new List<byte> { (byte)(Base & 0xFF), (byte)(Base >> 8) };
                if (sub is long value)
                    for (int i = 0; i < WidthBytes; i++)
                        wire.Add((byte)(value >> (8 * i)));
                wire.AddRange(body);
                return wire.ToArray();
            }

            /// <summary>How a sub is shown in the golden: hex in the family's width ("0x05", "0x0005"), or "-".</summary>
            public string Show(long? sub) => sub is long v ? "0x" + v.ToString("X" + (WidthBytes * 2)) : "-";
        }

        private static IReadOnlyList<Family> families;

        /// <summary>Every family of the table, by base opcode.</summary>
        public static IReadOnlyList<Family> Families => families ??= Load(Repo.Read(TablePath));

        /// <summary>
        /// Parses the table: comment lines start with <c>#</c>, the first other line is the column header, then one row
        /// per (family, sub). Every row of a family must give the same name, width and width source.
        /// </summary>
        internal static IReadOnlyList<Family> Load(string text)
        {
            string[] lines = text.Replace("\r\n", "\n").Split('\n').Where(l => l.Length > 0 && !l.StartsWith('#')).ToArray();
            string[] header = lines[0].Split('\t');
            string[] expected = { "family", "family_name", "width", "width_source", "sub", "dir", "source", "server_name" };
            if (!header.SequenceEqual(expected))
                throw new InvalidDataException($"client-subs-695.tsv: columns {string.Join(",", header)}, expected {string.Join(",", expected)}");
            var result = new List<Family>();
            foreach (IGrouping<ushort, string[]> group in lines.Skip(1).Select(l => l.Split('\t'))
                .GroupBy(c => (ushort)Convert.ToUInt32(c[0], 16)))
            {
                string[] first = group.First();
                foreach (string[] c in group)
                    if (c.Length != expected.Length || c[1] != first[1] || c[2] != first[2] || c[3] != first[3])
                        throw new InvalidDataException($"client-subs-695.tsv: family {c[0]} rows disagree on name / width ({string.Join("|", c)})");
                List<SubRow> rows = group.Select(c => new SubRow(c[4] == "-" ? null : Convert.ToInt64(c[4], 16), c[5], c[6], c[7])).ToList();
                result.Add(new Family(group.Key, first[1], first[2], first[3], rows));
            }
            return result.OrderBy(f => f.Base).ToList();
        }

        /// <summary>The client's packet-id table (numbers and the client's own packet names; Tests/Data/packet_ids_695.tsv).</summary>
        public static readonly string[] PacketIdTablePath = { "LandmarkEmulator.Tests", "Data", "packet_ids_695.tsv" };

        private static IReadOnlyList<long> adminCommandSubs;

        /// <summary>
        /// The Command 0x1E subs the client's packet-id table lists as admin commands (packet names
        /// <c>...AdminCommandPacketId...</c>: 0x3EB to 0x50F), ascending: the subs of the sweep's admin pass. Taken from
        /// the client's table, not from the server's admin gate, so the input stays the same while the rework moves the
        /// gate.
        /// </summary>
        public static IReadOnlyList<long> AdminCommandSubs => adminCommandSubs ??= Repo.Read(PacketIdTablePath)
            .Replace("\r\n", "\n").Split('\n').Skip(1)
            .Select(l => l.Split('\t'))
            .Where(c => c.Length >= 4 && c[0] == "0x1E" && c[3].Contains("AdminCommandPacketId", StringComparison.Ordinal))
            .Select(c => Convert.ToInt64(c[1], 16)).Distinct().OrderBy(s => s).ToList();

        /// <summary>
        /// The plain Command 0x1E subs the server gates as admin commands although the client's packet-id table does not
        /// name them admin commands: 0x3EA AddItem and 0x4FA VaultCollectionItemById. The admin pass feeds them too, so
        /// what an admin gets from them is pinned (the plain pass records the gate refusing).
        /// </summary>
        public static readonly IReadOnlyList<long> ServerAdminCommandSubs = new long[] { 0x3EA, 0x4FA };

        /// <summary>The family with this base opcode (its <see cref="Family.Key"/>, e.g. "0x001E").</summary>
        public static Family Get(string key)
            => Families.FirstOrDefault(f => f.Key == key) ?? throw new KeyNotFoundException($"no family {key} in client-subs-695.tsv");
    }
}
