// HandlerTableGoldenTests.cs: the handler-table golden, one file per zone family (and per lane slice of a family whose
// subs belong to several lanes); docs/refactor-plan.md, step 1b-sweep, and "The lanes".
namespace LandmarkEmulator.Tests.Handlers
{
    /// <summary>
    /// The handler-table golden (docs/refactor-plan.md, step 1b-sweep): which method handles which zone packet, and which
    /// class is the message model of each packet, as the attributes of the world server and the protocol project declare
    /// them today.
    ///
    /// <para><b>Why.</b> The server rework moves handler methods into new classes, splits the big handlers by family and
    /// adds sub-opcode registrations. Each such step records this table again (<c>GOLDEN_RECORD=1</c>), and the reviewed
    /// diff must show only what the step meant: a declaring type that changed, a new (family, sub) line that replaces a
    /// switch case. A line that disappears without a replacement is a lost opcode.</para>
    ///
    /// <para><b>What is dumped.</b> Every attribute of the world server and protocol assemblies whose class is one of
    /// their own <c>Zone…Attribute</c>s, on a type (<c>[ZoneMessage]</c>: the message models; <c>[ZoneFamily]</c>) or on a
    /// method (<c>[ZoneMessageHandler]</c>: the handlers; <c>[ZonePreDispatch]</c>, <c>[ZoneSubMap]</c>,
    /// <c>[ZoneSubFallback]</c>), one line each:
    /// <c>&lt;key&gt; | &lt;legacy opcode&gt; | handler|message &lt;Attribute&gt;(&lt;properties&gt;) | &lt;member&gt;</c>.
    /// <list type="bullet">
    /// <item><b>Key:</b> the packet's family, sub and direction, <c>Chat 0x13</c>, <c>PlayerUpdate 0x26 sub 0x3B</c>,
    /// <c>Command 0x1E sub 0x20 ToServer</c> (<see cref="KeyOf"/>): a legacy opcode value's family and sub as the legacy
    /// codec writes them (<see cref="ZoneOpcodeCodec.GetOpcodeBytes"/>: u16 base, then the sub bytes; no direction, the
    /// legacy form has none), a new-form model's attribute, a new-form handler's model (its parameter type), a family
    /// attribute's base. <c>(no family)</c>: the pre-dispatch stages, which belong to no family.</item>
    /// <item><b>Legacy opcode:</b> the attribute's <see cref="ZoneMessageOpcode"/> value, hex and name, or <c>-</c> (a
    /// new-form attribute, or an attribute without an opcode).</item>
    /// <item>The attribute with its other public properties that are set (a value other than the property type's
    /// default, so a sub number or a direction shows up when it is given), and the declaring type and method with its
    /// parameter types, or the model type's name and its IReadable / IWritable interfaces.</item>
    /// </list></para>
    ///
    /// <para><b>One file per family</b> (so parallel lanes never edit the same golden file):
    /// <c>Golden/Handlers/0x&lt;base&gt;-&lt;Family&gt;.txt</c> (<see cref="FileOf"/>). A line whose packet another lane owns
    /// than the family's own lane (<c>tools/refactor/packet-owners.tsv</c>: the row of its (base, sub), else the family row)
    /// goes into that lane's slice of the family, <c>0x&lt;base&gt;-&lt;Family&gt;-&lt;lane&gt;.txt</c> (Command 0x1E's
    /// ignore sub is L1a's: <c>0x001E-Command-L1a.txt</c>; the friend-confirm sub 0x14 stays with L13). The pre-dispatch stages are in
    /// <c>PreDispatch.txt</c>. Lines are sorted by base, sub, direction, then ordinally, so the order never depends on
    /// reflection's order.</para>
    ///
    /// <para><b>Left out on purpose</b> (rewrite step W0.3, docs/refactor-plan.md "Packet models"): the models'
    /// namespace and assembly (W0.3 moves them from the world server into <c>LandmarkEmulator.Protocol</c>; the server
    /// finds a model by its attribute, never by its namespace, so the move changes no dispatch), the protocol filter
    /// (<c>ClientProtocol</c>: the server initialises one protocol and every attribute allowed it; the protocol project
    /// cannot see the gateway's enum, so W0.3 drops the argument), and properties at their default value (the rework adds
    /// the new attribute forms' family, sub and direction, unset on every legacy attribute). Handlers keep their full
    /// declaring type: the handler steps move them on purpose, and the diff must show it.</para>
    ///
    /// <para><b>Recording.</b> A commit that adds, moves or removes a model or a handler records its family's file in the
    /// same commit (docs/packets/recipe.md, commit B):
    /// <c>GOLDEN_RECORD=1 TEST_FILTER=HandlerTableGolden tools/refactor/buildq.sh test</c>, then review
    /// <c>git diff LandmarkEmulator.Tests/Golden/Handlers</c> (Golden/README.md). A file a family no longer produces fails
    /// <see cref="EveryGoldenFile_IsAFileOfTheTable"/>: delete it in the same commit.</para>
    /// </summary>
    public sealed class HandlerTableGoldenTests
    {
        /// <summary>The golden folder of the table, below <c>Golden/</c>.</summary>
        public const string Folder = "Handlers";

        private const string Description = "Zone handler and message table of the world server, one file per family: key (family, sub, "
            + "direction) | legacy opcode | handler or message | attribute | declaring member (HandlerTableGoldenTests).";

        /// <summary>Every file of the table (its name without <c>.txt</c>), one test case each.</summary>
        public static IEnumerable<object[]> Files => Table().Keys.Select(f => new object[] { f });

        [Theory]
        [MemberData(nameof(Files))]
        public void HandlerTable_MatchesTheGolden(string file)
            => Golden.MatchText($"{Folder}/{file}", string.Join("\n", Table()[file]) + "\n", Description);

        /// <summary>Every file in the golden folder is one the table writes (a family whose lines all went leaves no stale
        /// file behind).</summary>
        [Fact]
        public void EveryGoldenFile_IsAFileOfTheTable()
        {
            string folder = Path.Combine(Golden.Folder, Folder);
            HashSet<string> expected = Table().Keys.Select(f => f + ".txt").ToHashSet(StringComparer.Ordinal);
            List<string> stale = Directory.EnumerateFiles(folder, "*.txt").Select(Path.GetFileName)
                .Where(n => !expected.Contains(n)).OrderBy(n => n, StringComparer.Ordinal).ToList();
            Assert.True(stale.Count == 0, "handler-table goldens the table no longer writes (delete them): " + string.Join(", ", stale));
        }

        /// <summary>
        /// Not an empty proof: the table has the handlers and models every client session needs. Each family is pinned by
        /// its key and the kind of line, in either attribute form (Phase 4 core step 3: the legacy lines were pinned
        /// before, so these families could not move to their models without editing this test).
        /// </summary>
        [Fact]
        public void HandlerTable_HasTheKnownEntries()
        {
            string table = Dump();
            Assert.Contains("| handler ZoneMessageHandler", table);
            Assert.Contains("| message ZoneMessage", table);
            List<string> lines = table.Split('\n').ToList();
            foreach (string family in new[] { "Command 0x1E", "Notifications 0x1", "KeepAlive 0x63" })
                foreach (string kind in new[] { "| handler ", "| message " })
                    Assert.True(lines.Any(l => IsKeyedBy(l, family) && l.Contains(kind, StringComparison.Ordinal)),
                        $"no '{kind.Trim()}' line of {family}");
        }

        /// <summary>The line's key is <paramref name="family"/> ("Command 0x1E"), with or without a sub and direction.</summary>
        private static bool IsKeyedBy(string line, string family)
            => line.StartsWith(family + " |", StringComparison.Ordinal) || line.StartsWith(family + " sub ", StringComparison.Ordinal)
                || line.StartsWith(family + " To", StringComparison.Ordinal);

        /// <summary>The keys and files follow the families and the packet owners: a legacy sub value, a new-form model and
        /// its handler, a lane slice, the pre-dispatch stages.</summary>
        [Fact]
        public void HandlerTable_KeysEveryLineByFamilySubAndDirection()
        {
            Dictionary<string, List<string>> table = Table();
            // A sub of a lane slice and a sub of the family's own file, keyed by family and sub in either form (a legacy
            // value's sub, or a new-form model's sub and direction); Phase 4 core step 3 stopped pinning the legacy lines.
            Assert.Contains(table["0x0026-PlayerUpdate-L9"], l => l.StartsWith("PlayerUpdate 0x26 sub 0x3B ", StringComparison.Ordinal)
                && l.Contains("| handler ", StringComparison.Ordinal));
            Assert.Contains(table["0x0027-Ability"], l => l.StartsWith("Ability 0x27 sub 0x1 ", StringComparison.Ordinal)
                && l.Contains("| message ", StringComparison.Ordinal));
            // Every legacy line is keyed by the family and sub its opcode's wire bytes give.
            var legacy = table.SelectMany(f => f.Value).Select(l => l.Split(" | "))
                .Where(c => c.Length >= 2 && c[1] != "-").ToList();
            Assert.True(legacy.Count > 0, "no legacy line");
            foreach (string[] c in legacy)
            {
                var opcode = (ZoneMessageOpcode)uint.Parse(c[1].Split(' ')[0][2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                Assert.Equal(KeyText(LegacyPlace(opcode)), c[0], string.Join(" | ", c));
            }
            Assert.Contains(table["0x0072-Ignore"], l => l.StartsWith("Ignore 0x72 sub 0x2 ToClient | - | message", StringComparison.Ordinal));
            Assert.Contains(table["0x001E-Command-L1a"], l => l.StartsWith("Command 0x1E sub 0x20 ToServer | - | handler", StringComparison.Ordinal));
            Assert.Contains(table["0x001E-Command-L1a"], l => l.StartsWith("Command 0x1E sub 0x20 ToServer | - | message", StringComparison.Ordinal));
            Assert.All(table["PreDispatch"], l => Assert.True(l.StartsWith("(no family) | - | handler ZonePreDispatch(", StringComparison.Ordinal), l));
            List<string> keyed = table.Where(f => f.Key != "PreDispatch").SelectMany(f => f.Value).ToList();
            Assert.False(keyed.Any(l => l.StartsWith("(no family)", StringComparison.Ordinal)), "a line without a family outside PreDispatch");
        }

        /// <summary>The whole table as text, every file's lines in file order (file names sorted ordinally).</summary>
        internal static string Dump()
            => string.Join("\n", Table().OrderBy(f => f.Key, StringComparer.Ordinal).SelectMany(f => f.Value)) + "\n";

        /// <summary>One line of the table with what it is sorted and filed by.</summary>
        private readonly record struct Entry(string File, uint Base, long Sub, int Direction, string Text);

        private static readonly Lazy<Dictionary<string, List<string>>> table = new(Build);

        /// <summary>File name (without <c>.txt</c>) to its lines, in order (see the class summary).</summary>
        internal static Dictionary<string, List<string>> Table() => table.Value;

        private static Dictionary<string, List<string>> Build()
        {
            var entries = new List<Entry>();
            foreach (Type type in Scanned.SelectMany(a => a.GetTypes()))
            {
                foreach (Attribute attribute in type.GetCustomAttributes(inherit: false).Cast<Attribute>().Where(IsZoneAttribute))
                    entries.Add(EntryOf(attribute, "message", TypeText(type), KeyOf(attribute, null, type)));
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static
                    | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                    foreach (Attribute attribute in method.GetCustomAttributes(inherit: false).Cast<Attribute>().Where(IsZoneAttribute))
                        entries.Add(EntryOf(attribute, "handler", MethodText(method), KeyOf(attribute, method, type)));
            }
            return entries.GroupBy(e => e.File).ToDictionary(g => g.Key, g => g
                .OrderBy(e => e.Base).ThenBy(e => e.Sub).ThenBy(e => e.Direction).ThenBy(e => e.Text, StringComparer.Ordinal)
                .Select(e => e.Text).ToList(), StringComparer.Ordinal);
        }

        /// <summary>The assemblies whose zone attributes the table lists: the world server (the handlers, and the models
        /// until W0.3) and the protocol project (the models and the attributes from W0.3 on).</summary>
        private static readonly Assembly[] Scanned = { typeof(WorldSession).Assembly, ProtocolAssembly.Assembly };

        /// <summary>One of the zone attributes (ZoneMessage, ZoneMessageHandler, and the ones the rework adds), by its
        /// class: declared in a scanned assembly, named Zone…Attribute.</summary>
        private static bool IsZoneAttribute(Attribute attribute)
        {
            Type type = attribute.GetType();
            return Scanned.Contains(type.Assembly) && type.Name.StartsWith("Zone", StringComparison.Ordinal)
                && type.Name.EndsWith("Attribute", StringComparison.Ordinal);
        }

        // ------------------------------------------------------------------------------------------------ keys

        /// <summary>A packet place: family base, sub (null without one) and direction (null for the legacy form).</summary>
        private readonly record struct Place(ushort Base, uint? Sub, Direction? Direction);

        /// <summary>
        /// The packet an attribute is about (see the class summary): its own legacy opcode, else its own family (with its
        /// sub and direction when it has them), else, for a handler, the new-form model it takes, else the family of the
        /// class it is declared in. Null: no family (the pre-dispatch stages).
        /// </summary>
        private static Place? KeyOf(Attribute attribute, MethodInfo method, Type declaring)
        {
            if (Opcode(attribute) is ZoneMessageOpcode opcode && opcode != 0)
                return LegacyPlace(opcode);
            if (OwnPlace(attribute) is Place own)
                return own;
            if (method != null)
            {
                foreach (ParameterInfo parameter in method.GetParameters())
                    if (parameter.ParameterType.GetCustomAttribute<ZoneMessageAttribute>() is ZoneMessageAttribute model)
                        return model.IsLegacy() ? LegacyPlace(model.Opcode) : OwnPlace(model);
                if (declaring.GetCustomAttribute<ZoneFamilyAttribute>() is ZoneFamilyAttribute family)
                    return OwnPlace(family);
            }
            return null;
        }

        /// <summary>The attribute's own <see cref="ZoneMessageOpcode"/> property, if it has one.</summary>
        private static ZoneMessageOpcode? Opcode(Attribute attribute)
            => attribute.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(p => p.PropertyType == typeof(ZoneMessageOpcode))?.GetValue(attribute) as ZoneMessageOpcode?;

        /// <summary>The place an attribute names itself: a non-zero <see cref="ZoneBase"/> property, with its sub (a
        /// <c>uint?</c> <c>Sub</c>) and its direction (a <see cref="Direction"/> property, shown as the attribute gives it)
        /// when it has them.</summary>
        private static Place? OwnPlace(Attribute attribute)
        {
            PropertyInfo[] properties = attribute.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
            if (properties.FirstOrDefault(p => p.PropertyType == typeof(ZoneBase))?.GetValue(attribute) is not ZoneBase family || family == 0)
                return null;
            uint? sub = properties.FirstOrDefault(p => p.Name == "Sub" && p.PropertyType == typeof(uint?))?.GetValue(attribute) as uint?;
            Direction? direction = properties.FirstOrDefault(p => p.PropertyType == typeof(Direction))?.GetValue(attribute) as Direction?;
            return new Place((ushort)family, sub, direction);
        }

        /// <summary>A legacy opcode value's family and sub as the legacy codec writes them: the u16 base from the first
        /// two wire bytes, the remaining bytes as the sub, little endian (none for a bare base).</summary>
        private static Place LegacyPlace(ZoneMessageOpcode opcode)
        {
            byte[] wire = ZoneOpcodeCodec.GetOpcodeBytes(opcode);
            uint? sub = null;
            for (int i = 2; i < wire.Length; i++)
                sub = (sub ?? 0) | (uint)wire[i] << (8 * (i - 2));
            return new Place((ushort)(wire[0] | wire[1] << 8), sub, null);
        }

        private static string KeyText(Place? place)
            => place is not Place p ? "(no family)"
                : $"{FamilyName(p.Base)} 0x{p.Base:X}{(p.Sub is uint s ? $" sub 0x{s:X}" : "")}{(p.Direction is Direction d ? $" {d}" : "")}";

        private static string FamilyName(ushort family)
            => Enum.IsDefined(typeof(ZoneBase), family) ? ((ZoneBase)family).ToString()
                : Owners.Names.TryGetValue(family, out string name) ? name : "Base";

        /// <summary>The file of a line: its family, and the lane slice when its packet is another lane's than the
        /// family's (see the class summary); <c>PreDispatch</c> without a family.</summary>
        private static string FileOf(Place? place)
            => place is not Place p ? "PreDispatch" : FileOf(p.Base, p.Sub);

        /// <summary>
        /// The file name (without <c>.txt</c>) of a packet of family <paramref name="family"/>, sub
        /// <paramref name="sub"/> (null: none): <c>0x&lt;base&gt;-&lt;Family&gt;</c>, with <c>-&lt;lane&gt;</c> when the
        /// (base, sub) belongs to another lane than the family (packet-owners.tsv). The parser golden uses the same
        /// names (<see cref="Packets.ParserGoldenTests"/>), so each lane owns its files of both.
        /// </summary>
        internal static string FileOf(ushort family, uint? sub)
        {
            string file = $"0x{family:X4}-{FamilyName(family)}";
            string familyLane = Owners.Of(family, null);
            string owner = sub is uint s ? Owners.Of(family, s) : familyLane;
            return owner == familyLane ? file : $"{file}-{owner}";
        }

        // ------------------------------------------------------------------------------------------------ lines

        /// <summary>
        /// "SendZoneDetails 0x2E ToClient | - | message ZoneMessage(Direction=ToClient, Family=SendZoneDetails) | Type": the key, the
        /// attribute's first <see cref="ZoneMessageOpcode"/> property (<c>-</c> when it is unset or missing), then its other
        /// public properties that are set, by name (never the protocol filter; see the class summary).
        /// </summary>
        private static Entry EntryOf(Attribute attribute, string kind, string member, Place? place)
        {
            PropertyInfo[] properties = attribute.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.Name != nameof(Attribute.TypeId) && p.GetIndexParameters().Length == 0)
                .Where(p => p.PropertyType.FullName != ProtocolFilterType)
                .Where(p => p.PropertyType == typeof(ZoneMessageOpcode) || !IsDefault(p.PropertyType, p.GetValue(attribute)))
                .OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();
            PropertyInfo opcodeProperty = properties.FirstOrDefault(p => p.PropertyType == typeof(ZoneMessageOpcode));
            uint opcode = opcodeProperty == null ? 0 : (uint)(ZoneMessageOpcode)opcodeProperty.GetValue(attribute)!;
            string shownOpcode = opcode == 0 ? "-" : $"0x{opcode:X4} {(ZoneMessageOpcode)opcode}";
            string name = attribute.GetType().Name[..^"Attribute".Length];
            string arguments = string.Join(", ", properties.Where(p => p != opcodeProperty)
                .Select(p => $"{p.Name}={Show(p.GetValue(attribute))}"));
            return new Entry(FileOf(place), place?.Base ?? ushort.MaxValue + 1u, place?.Sub ?? -1L,
                (int)(place?.Direction ?? Direction.Both), $"{KeyText(place)} | {shownOpcode} | {kind} {name}({arguments}) | {member}");
        }

        /// <summary>The gateway's protocol enum, by name: the attributes lose that property in W0.3.</summary>
        private const string ProtocolFilterType = "LandmarkEmulator.Gateway.Network.Message.ClientProtocol";

        /// <summary>The value is its type's default (null, 0, false, the enum's 0): an attribute property nobody set.</summary>
        private static bool IsDefault(Type type, object value)
            => value == null || (type.IsValueType && value.Equals(Activator.CreateInstance(type)));

        private static string Show(object value) => value switch
        {
            null => "null",
            ZoneMessageOpcode o => $"0x{(uint)o:X4} {o}",
            Enum e => e.ToString(),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString(),
        };

        private static string TypeText(Type type)
        {
            string[] roles = new[] { typeof(IReadable), typeof(IWritable) }.Where(i => i.IsAssignableFrom(type)).Select(i => i.Name).ToArray();
            return $"{type.Name}{(roles.Length > 0 ? " : " + string.Join(", ", roles) : "")}";
        }

        private static string MethodText(MethodInfo method)
            => $"{method.DeclaringType!.FullName}.{method.Name}({string.Join(", ", method.GetParameters().Select(p => p.ParameterType.Name))})"
                + (method.IsStatic ? "" : " [instance]");

        // ------------------------------------------------------------------------------------------------ owners

        /// <summary>
        /// The lane that owns a packet, from the committed <c>tools/refactor/packet-owners.tsv</c> and the lanes'
        /// <c>packet-owners.d/&lt;lane&gt;.tsv</c> files (<see cref="Architecture.PacketOwners"/>; rewrite step W0.8,
        /// docs/refactor-plan.md "The lanes"): the row of its (base, sub), else its family row (sub <c>*</c>), else
        /// <c>core</c>. The table has one owner per (base, sub) whatever the direction.
        /// </summary>
        private static class Owners
        {
            private static readonly Lazy<(Dictionary<(ushort, uint?), string> Lanes, Dictionary<ushort, string> Names)> table = new(Load);

            /// <summary>The family name column of each family row (for a base <see cref="ZoneBase"/> does not name).</summary>
            public static Dictionary<ushort, string> Names => table.Value.Names;

            /// <summary>The owner of (base, sub); <paramref name="sub"/> null: the family row's.</summary>
            public static string Of(ushort family, uint? sub)
                => sub != null && table.Value.Lanes.TryGetValue((family, sub), out string lane) ? lane
                    : table.Value.Lanes.TryGetValue((family, null), out string own) ? own : "core";

            private static (Dictionary<(ushort, uint?), string>, Dictionary<ushort, string>) Load()
            {
                var lanes = new Dictionary<(ushort, uint?), string>();
                var names = new Dictionary<ushort, string>();
                foreach (Architecture.PacketOwners.Row row in Architecture.PacketOwners.All)
                {
                    string[] c = row.Columns;
                    ushort family = ushort.Parse(c[0][2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    if (c[2] == "*")
                    {
                        lanes[(family, null)] = c[5];
                        names[family] = c[1];
                    }
                    else if (c[2] != "-")
                        lanes[(family, uint.Parse(c[2][2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture))] = c[5];
                }
                return (lanes, names);
            }
        }
    }
}
