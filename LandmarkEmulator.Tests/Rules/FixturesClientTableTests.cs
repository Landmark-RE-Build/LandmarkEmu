// FixturesClientTableTests.cs: the client tables the Fixtures lane (L3) reads through ClientTable<T> (step S10 of the
// rework, docs/refactor-plan.md "Static data") give the rows the positional readers before them gave.

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Step S10 moved Game/Fixtures' own readers of the client's '^' tables (GameDataFiles.Rows, cells by position) to
    /// the typed reader <see cref="ClientTable{T}"/> (columns by header name, invariant numbers) through
    /// Props.ClientRows. Each test writes a small synthetic table (never a copy of a client file) with the cases a reader
    /// can differ on (comment and blank lines, a short row, an unreadable or empty cell, a repeated id, a comma-decimal
    /// machine culture), runs the replaced reader's code as it was (kept here as the reference) and the system's new one
    /// on it, and compares the two as text.
    /// </summary>
    public sealed class FixturesClientTableTests : IDisposable
    {
        private readonly CultureInfo culture = CultureInfo.CurrentCulture;
        private readonly string folder = Path.Combine(Path.GetTempPath(), "lmemu-tests-" + Guid.NewGuid().ToString("N"));
        private readonly IConfiguration config;

        public FixturesClientTableTests()
        {
            Directory.CreateDirectory(folder);
            config = SharedConfiguration.ConfigurationForTests;
            SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = folder }).Build();
        }

        public void Dispose()
        {
            CultureInfo.CurrentCulture = culture;
            SharedConfiguration.ConfigurationForTests = config;
            try { Directory.Delete(folder, true); } catch (IOException) { }
        }

        /// <summary>A value as invariant text, floats to the bit ("R"), so two readings compare exactly.</summary>
        private static string Text(object value) => value switch
        {
            float f => f.ToString("R", CultureInfo.InvariantCulture),
            double d => d.ToString("R", CultureInfo.InvariantCulture),
            null => "null",
            _ => Convert.ToString(value, CultureInfo.InvariantCulture),
        };

        /// <summary>The public properties of a record, in declaration order, as "value" text separated by spaces.</summary>
        private static string Fields(object record) => string.Join(" ", record.GetType()
            .GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.Name != "EqualityContract")
            .Select(p => Text(p.GetValue(record))));

        private void Write(string file, params string[] lines) => File.WriteAllLines(Path.Combine(folder, file), lines);

        // ---- PlacementPackProps.txt / PlacementPacks.txt (Fixtures/Props.Movers.cs) --------------------------------

        /// <summary>The reader Props.packs had before step S10 (GameDataFiles.Rows, cells by position).</summary>
        private static (List<string> Parts, List<string> Limits) OldPacks()
        {
            var parts = new Dictionary<uint, List<(uint PropId, uint Index, float X, float Z, float Scale, float Heading)>>();
            foreach (string[] r in GameDataFiles.Rows("PlacementPackProps.txt"))
            {
                if (!parts.TryGetValue(r.U(1), out var list))
                    parts[r.U(1)] = list = new();
                list.Add((r.U(2), r.U(3), r.F(4), r.F(5), r.F(6), r.F(7)));
            }
            foreach (var list in parts.Values)
                list.Sort((a, b) => a.Index.CompareTo(b.Index));
            var limits = new Dictionary<uint, (float, float)>();
            foreach (string[] r in GameDataFiles.Rows("PlacementPacks.txt"))
                limits[r.U(0)] = (r.F(2), r.F(4));
            return (parts.SelectMany(p => p.Value.Select(v => $"{p.Key}: {v.PropId} {v.Index} {Text(v.X)} {Text(v.Z)} {Text(v.Scale)} {Text(v.Heading)}")).ToList(),
                limits.Select(l => $"{l.Key}: {Text(l.Value.Item1)} {Text(l.Value.Item2)}").ToList());
        }

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void PlacementPacks_AreTheRowsTheOldReaderGave(string machineCulture)
        {
            Write("PlacementPackProps.txt",
                "#*ID^PLACEMENT_PACK_ID^PROP_NPC_ID^PROP_INDEX^OFFSET_X^OFFSET_Z^SCALE_OVERRIDE^HEADING_DEGREES^",
                "1^5^1192^1^0^0^1^0^",
                "2^5^1193^0^2.5^-1.25^0.5^90^",
                "# a comment line",
                "",
                "3^6^1421^2^abc^1^^180",
                "4^6^1422^1^1e1^ 2 ^1",
                "5^x^9^0^0^0^0^0^",
                "6^6^1423^0^3.75^0^1^45^");
            Write("PlacementPacks.txt",
                "#*ID^DESCRIPTION^MIN_SEPARATION_DISTANCE^MID_SEPARATION_DISTANCE^MAX_SEPARATION_DISTANCE^",
                "5^Translocation Pad^2^10^60.5^",
                "6^Flinger^^5^abc^",
                "# a comment line",
                "8^Platform^1.5^2",
                "5^Again^3^4^70^");
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            (List<string> parts, List<string> limits) = OldPacks();

            object packs = Private.Call(typeof(Props), "ReadPacks");
            var newParts = ((System.Collections.IDictionary)packs.GetType().GetField("Item1")!.GetValue(packs)!);
            var newLimits = ((System.Collections.IDictionary)packs.GetType().GetField("Item2")!.GetValue(packs)!);
            var actualParts = newParts.Keys.Cast<object>()
                .SelectMany(k => ((System.Collections.IEnumerable)newParts[k]!).Cast<object>().Select(p => $"{k}: {Fields(p)}")).ToList();
            var actualLimits = newLimits.Keys.Cast<object>().Select(k =>
            {
                object v = newLimits[k]!;
                return $"{k}: {Text(v.GetType().GetField("Item1")!.GetValue(v))} {Text(v.GetType().GetField("Item2")!.GetValue(v))}";
            }).ToList();
            Assert.Equal(6, parts.Count);
            Assert.Equal(parts, actualParts);
            Assert.Equal(limits, actualLimits);
        }

        // ---- Models.txt (Fixtures/Props.cs, FixMissingModels) ------------------------------------------------------

        /// <summary>The reader FixMissingModels had before step S10 (GameDataFiles.Rows, cells by position).</summary>
        private static (List<uint> Known, List<string> ByName) OldModels()
        {
            var known = new HashSet<uint>();
            var byName = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
            foreach (string[] row in GameDataFiles.Rows("Models.txt"))
            {
                if (row.Length < 5 || !uint.TryParse(row[0], out uint id))
                    continue;
                known.Add(id);
                byName.TryAdd(row[1], id);
                byName.TryAdd(row[4] + ".adr", id);
            }
            return (known.ToList(), byName.Select(e => $"{e.Key}={e.Value}").ToList());
        }

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void Models_AreTheRowsTheOldReaderGave(string machineCulture)
        {
            Write("Models.txt",
                "#*ID^MODEL_FILE_NAME^RACE_ID^SCALE^DESCRIPTION^GENDER^AGE^",
                "1^Chair_A.adr^0^1^Chair_A^0^0^",
                "2^chair_a.ADR^0^1^Other^0^0^",
                "# a comment line",
                "",
                "3^Short.adr^0^1",
                "x^Bad.adr^0^1^Bad^0^0^",
                "^Empty.adr^0^1^Empty^0^0^",
                "4^^0^1^^",
                "5^Lamp.adr^0^1.5^chair_a^",
                "1^Again.adr^0^1^Again^0^0^");
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            (List<uint> known, List<string> byName) = OldModels();

            object models = Private.Call(typeof(Props), "ReadModels");
            var newKnown = ((IEnumerable<uint>)models.GetType().GetField("Item1")!.GetValue(models)!).ToList();
            var newByName = ((Dictionary<string, uint>)models.GetType().GetField("Item2")!.GetValue(models)!)
                .Select(e => $"{e.Key}={e.Value}").ToList();
            Assert.Equal(new List<uint> { 1, 2, 4, 5 }, known);
            Assert.Equal(known, newKnown);
            Assert.Equal(byName, newByName);
        }

        // ---- LootPinata.txt (Npc/LootPinatas.cs, the resource models by name) --------------------------------------

        /// <summary>The reader LootPinatas.BuildNameIndex had before step S10 (GameDataFiles.Rows, cells by position).</summary>
        private static List<string> OldResourceModels()
            => GameDataFiles.Rows("LootPinata.txt").Where(r => r.U(0) is > 9 and <= 106).Select(r => $"{r.U(0)} {r.S(1)}").ToList();

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void LootPinataModels_AreTheRowsTheOldReaderGave(string machineCulture)
        {
            Write("LootPinata.txt",
                "#*ID^MODEL_NAME^MODEL_SCALE^LAUNCH_VELOCITY_MIN^",
                "5^LootBag^1^2^",
                "10^Stone_Chunk^1.5^2^",
                "# a comment line",
                "",
                "21^IronOre^",
                "22",
                "x^Bad^1^1^",
                "79^Plain_Wood^1^1^",
                "106^Last^1^1^",
                "107^Gear_Sword^1^1^",
                "21^Again^1^1^");
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            List<string> expected = OldResourceModels();
            var actual = ((System.Collections.IEnumerable)Private.Call(typeof(LootPinatas), "ResourceModels")).Cast<object>().Select(m =>
                $"{m.GetType().GetField("Item1")!.GetValue(m)} {m.GetType().GetField("Item2")!.GetValue(m)}").ToList();
            Assert.Equal(6, expected.Count);
            Assert.Equal(expected, actual);
        }

        // ---- EditableProperties.txt (Fixtures/PropSettings.cs, the settings window's rows) --------------------------

        /// <summary>The reader PropSettings.EnsureLoaded had before step S10 (GameDataFiles.Rows, cells by position).</summary>
        private static List<string> OldEditableProperties()
        {
            static float F(string[] row, int i)
                => float.TryParse(row.S(i), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0f;
            var defs = new Dictionary<uint, PropSettings.Definition>();
            foreach (string[] r in GameDataFiles.Rows("EditableProperties.txt"))
                defs[r.U(0)] = new PropSettings.Definition(r.U(0), r.S(1), r.U(2), r.U(3), F(r, 4), F(r, 5), F(r, 6), F(r, 7), ReadOnly: r.U(10) != 0);
            return defs.Select(d => $"{d.Key}: {Fields(d.Value)}").ToList();
        }

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void EditableProperties_AreTheRowsTheOldReaderGave(string machineCulture)
        {
            Write("EditableProperties.txt",
                "#*ID^STRING^DISPLAY_NAME_ID^HELP_TEXT_ID^VALUE_DEFAULT^VALUE_MAX^VALUE_MIN^VALUE_STEP^HELP_TEXT_STRING_ID^SORT_ORDER^BLOCKS_USER_MODIFICATION^IF_NODE_CAPABLE^",
                "13^prop_timer_player_set_duration^573060^573061^5^600^0.5^0.5^0^1^0^1^",
                "14^prop_timer_player_set_autorestart^573062^0^0^1^0^1^0^2^0^0^",
                "# a comment line",
                "",
                "106^reward_chest_remaining^0^0^3^0^0^1^0^1^2^0^",
                "25^prop_text_display_type^576505^0^4^5^2",
                "37^abc^x^0^1e1^ 2 ^-1^^0^0^256^0^",
                "y^bad_id^1^1^1^1^1^1^0^0^0^0^",
                "13^prop_timer_again^1^2^3^4^5^6^7^8^1^0^");
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            List<string> expected = OldEditableProperties();
            var actual = ((Dictionary<uint, PropSettings.Definition>)Private.Call(typeof(PropSettings), "ReadEditableProperties"))
                .Select(d => $"{d.Key}: {Fields(d.Value)}").ToList();
            Assert.Equal(6, expected.Count);
            Assert.Equal(expected, actual);
        }
    }
}
