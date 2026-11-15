using System.Linq.Expressions;

namespace LandmarkEmulator.Tests.Definitions
{
    /// <summary>
    /// One golden per hard-coded definition table of the server (docs/refactor-plan.md, step S0 of the static-data
    /// track): the table's values as a stable JSON text (<see cref="DefinitionsDump"/>), recorded from today's C#
    /// literals.
    ///
    /// <para><b>Why.</b> The rework moves each of these tables, one per commit, from C# literals into a data file that
    /// the server loads. That step must not change a single value, row order, key or lookup rule: the table loaded from
    /// the file must dump to exactly the text recorded here. Until then the golden also catches an accidental edit of a
    /// table during the structural steps (a moved file that lost a row).</para>
    ///
    /// <para><b>What is listed.</b> The tables of item, goal, creature, combat, store, world and fixture definitions
    /// that are pure data (<see cref="Tables"/>). Not listed: tables that describe the protocol or the server rather
    /// than game content (setting rules, command help, opcode and text-id constants), tables built at run time from the
    /// client's game files (cavern creature kinds, titles from items, procedural placement sets), and the data that is
    /// already a data file (loot tables, the NPC files, the art tints).</para>
    ///
    /// <para><b>Re-recording.</b> Only on unchanged product code, in a tests-only commit:
    /// <c>GOLDEN_RECORD=1 TEST_FILTER=StaticTableGolden tools/refactor/buildq.sh test</c>. A new table gets a new row in
    /// <see cref="Tables"/> and its golden in the same commit.</para>
    ///
    /// <para><b>Lanes' parts (Phase 4 core-unblock).</b> <see cref="Rows"/> is the core list. A module lane lists its own
    /// remaining tables in its part file <c>StaticTableGoldenTests.&lt;lane&gt;.cs</c> (a partial of this class, only that
    /// lane's: tools/refactor/lane_check.py, LANE_NAMED) as <c>private static readonly Row[] &lt;lane&gt;Rows</c>, with the
    /// <see cref="R"/> helper and a <c>*ForTests</c> seam in its own class's <c>*.TestSeams.cs</c> for a private table. The
    /// theory reads every such array (<see cref="AllRows"/>); the golden goes to the same module folder as any other
    /// (<c>Golden/Definitions/Tables/&lt;module&gt;/</c>, open to the lanes of that module: one folder row each in
    /// tools/refactor/lanes.tsv since Phase 4 core step 2). Its commit A records the golden (tests only);
    /// its S6 commit then moves the table and re-points the seam, the golden unchanged.</para>
    /// </summary>
    public sealed partial class StaticTableGoldenTests
    {
        /// <summary>One table: its declaring class, its static field's name (the golden's name) and how it is read.</summary>
        private sealed record Row(Type Type, string Field, LambdaExpression Read);

        /// <summary>
        /// A row whose table is read by <paramref name="read"/>: the public field itself, or the internal <c>*ForTests</c>
        /// seam over a private one (the class's <c>*.TestSeams.cs</c>), named at compile time. The expression also gives
        /// the declared type and the tuple element names the dump writes (<see cref="Declared"/>).
        /// </summary>
        private static Row R<T>(Type type, string field, Expression<Func<T>> read) => new(type, field, read);

        /// <summary>
        /// The tables. Private fields are read through their seams: these goldens record a table before the step that
        /// moves it, and that step re-points the seam (one line) in the same commit.
        /// </summary>
        private static readonly Row[] Rows =
        {
            // Inventory: the data the server-made items are made from (their records are data/definitions/items since
            // step S5, pinned by the login list golden; the item builder's own table went with it).
            R(typeof(Fireworks), nameof(Fireworks.Kinds), () => Fireworks.Kinds),
            R(typeof(LandmarkEmulator.Shared.Game.Cosmetics), nameof(LandmarkEmulator.Shared.Game.Cosmetics.Outfits), () => LandmarkEmulator.Shared.Game.Cosmetics.Outfits),
            R(typeof(LandmarkEmulator.Shared.Game.Cosmetics), nameof(LandmarkEmulator.Shared.Game.Cosmetics.Titles), () => LandmarkEmulator.Shared.Game.Cosmetics.Titles),
            R(typeof(BarrenRecipes), nameof(BarrenRecipes.All), () => BarrenRecipes.All),
            R(typeof(ItemUses), "designAliases", () => ItemUses.DesignAliasesForTests),
            // Progression: dailies, goal tiers, the advanced tutorial goals, NPC quest goals, first-time help pages.
            R(typeof(DailyGoals), nameof(DailyGoals.All), () => DailyGoals.All),
            R(typeof(Achievements), "Tiers", () => Achievements.TiersForTests),
            R(typeof(Achievements), "TutorialGoals", () => Achievements.TutorialGoalsForTests),
            R(typeof(Achievements), "NpcQuests", () => Achievements.NpcQuestsForTests),
            R(typeof(FirstTimeEvents), "pages", () => FirstTimeEvents.PagesForTests),
            // Npc: creature kinds, creature weapons, ruin spawners, pets.
            R(typeof(Creatures), "kindsByName", () => Creatures.KindsByNameForTests),
            R(typeof(Creatures), "namedDevKinds", () => Creatures.NamedDevKindsForTests),
            R(typeof(CreatureWeapons), nameof(CreatureWeapons.Rows), () => CreatureWeapons.Rows),
            R(typeof(CreatureWeapons), nameof(CreatureWeapons.RuinSpawners), () => CreatureWeapons.RuinSpawners),
            R(typeof(Pets), nameof(Pets.Kinds), () => Pets.Kinds),
            // Combat: creature ability sets, status effects, gathering tool stats.
            R(typeof(CreatureAbilities), nameof(CreatureAbilities.Sets), () => CreatureAbilities.Sets),
            R(typeof(Statuses), nameof(Statuses.Defs), () => Statuses.Defs),
            R(typeof(Abilities), "toolStats", () => Abilities.ToolStatsForTests),
            // Economy: the Marketplace catalogue.
            R(typeof(Store), "MarketplaceProducts", () => Store.MarketplaceProductsForTests),
            // World: the Landmarks of Landmark winners, outpost credits.
            R(typeof(LandmarksOfLandmark), "table", () => LandmarksOfLandmark.TableForTests),
            R(typeof(OutpostSites), "credits", () => OutpostSites.CreditsForTests),
            // Construction: the starter castle templates.
            R(typeof(Templates), "StarterCastle", () => Templates.StarterCastleForTests),
            // Fixtures and games: prop settings per kind, their drop-down lists, story-tool kinds.
            R(typeof(PropSettings), "settingsByKind", () => PropSettings.SettingsByKindForTests),
            R(typeof(PropSettings), nameof(PropSettings.DropDowns), () => PropSettings.DropDowns),
            R(typeof(StoryTools), "kindsById", () => StoryTools.KindsByIdForTests),
            // Characters: emote chat lines.
            R(typeof(Emotes), "lines", () => Emotes.LinesForTests),
        };

        /// <summary>
        /// The core list (<see cref="Rows"/>) and every lane's part: the static <c>Row[]</c> fields of this partial class,
        /// <c>Rows</c> first, then the lanes' <c>&lt;lane&gt;Rows</c> in name order.
        /// </summary>
        private static IEnumerable<(string Field, Row Row)> AllRows()
            => typeof(StaticTableGoldenTests).GetFields(BindingFlags.Static | BindingFlags.NonPublic)
                .Where(f => f.FieldType == typeof(Row[]))
                .OrderBy(f => f.Name == nameof(Rows) ? "" : f.Name, StringComparer.Ordinal)
                .SelectMany(f => ((Row[])f.GetValue(null)).Select(r => (f.Name, r)));

        /// <summary>The theory rows: (declaring class, static field name), one per row of <see cref="AllRows"/>.</summary>
        public static IEnumerable<object[]> Tables => AllRows().Select(r => new object[] { r.Row.Type, r.Row.Field });

        /// <summary>
        /// The table's declared type and tuple element names, from the member the row's expression reads: the field's, or
        /// the seam property's (declared as the field). A seam over a table of a private nested type is typed object (an
        /// internal member cannot expose the type); its declared type is then the value's own, which for these tables
        /// (arrays and dictionaries, no tuples at the top) is the field's type.
        /// </summary>
        private static (Type Type, IReadOnlyDictionary<Type, string[]> TupleNames) Declared(Row row, object table)
        {
            Expression body = row.Read.Body is UnaryExpression { NodeType: ExpressionType.Convert } convert ? convert.Operand : row.Read.Body;
            MemberInfo member = ((MemberExpression)body).Member;
            (Type type, IReadOnlyDictionary<Type, string[]> names) = member switch
            {
                FieldInfo f => (f.FieldType, DefinitionsDump.TupleNames(f)),
                PropertyInfo p => (p.PropertyType, DefinitionsDump.TupleNames(p)),
                _ => throw new InvalidOperationException($"{row.Type.Name}.{row.Field}: read a field or a property"),
            };
            return (type == typeof(object) ? table.GetType() : type, names);
        }

        /// <summary>
        /// Table <paramref name="field"/> of <paramref name="type"/> as recorded today. The golden is
        /// <c>Golden/Definitions/Tables/&lt;module&gt;/&lt;Class&gt;.&lt;field&gt;.txt</c>, the module being the last part
        /// of the class's namespace (Npc, Combat, ...), or Shared for a table of the shared library. Tuple elements are
        /// written under the names the declaration gives them.
        /// </summary>
        [Theory]
        [MemberData(nameof(Tables))]
        public void StaticTableGolden_MatchesTheRecordedValues(Type type, string field)
        {
            Row row = AllRows().Select(r => r.Row).Single(r => r.Type == type && r.Field == field);
            object table = row.Read.Compile().DynamicInvoke();
            Assert.NotNull(table);
            Assert.NotEmpty((IEnumerable)table);
            (Type declared, IReadOnlyDictionary<Type, string[]> tupleNames) = Declared(row, table);
            // The module folder: the namespace's last part (Npc, Combat, ...), "Shared" for the shared library's tables.
            string module = type.Namespace!.StartsWith("LandmarkEmulator.Shared", StringComparison.Ordinal) ? "Shared"
                : type.Namespace[(type.Namespace.LastIndexOf('.') + 1)..];
            // The values only (DefinitionsDump.Values): the first line gives the table's shape, not its C# type, so an S6
            // move into a kind of another element type compares the values.
            Golden.MatchText($"Definitions/Tables/{module}/{type.Name}.{field}",
                DefinitionsDump.Values(table, tupleNames),
                $"{type.FullName}.{field}: the hard-coded table as recorded (Support/DefinitionsDump.cs explains the format)");
        }

        /// <summary>Every row names a different table (two rows would share one golden), across the core list and the
        /// lanes' parts; a part's array is named for a lane (<c>&lt;lane&gt;Rows</c>).</summary>
        [Fact]
        public void StaticTableGolden_EveryTableIsListedOnce()
        {
            List<string> names = Tables.Select(r => ((Type)r[0]).FullName + "." + r[1]).ToList();
            Assert.Equal(names.Count, names.Distinct(StringComparer.Ordinal).Count());
            Assert.Empty(AllRows().Select(r => r.Field).Distinct()
                .Where(f => f != nameof(Rows) && !Architecture.Lanes.Order.Any(l => l != "core" && f == l + "Rows")));
            Assert.True(names.Count >= 26, $"{names.Count} tables");
        }

        /// <summary>A small table of known values for <see cref="StaticTableGolden_DumpFormat"/>; named tuple elements.</summary>
        private static readonly Dictionary<string, (float Seconds, DayOfWeek Day)> FormatSample = new(StringComparer.OrdinalIgnoreCase)
        {
            ["b"] = (0.1f, DayOfWeek.Monday),
            ["a"] = (2.5f, DayOfWeek.Friday),
        };

        /// <summary>
        /// The dump format itself, on a small table of known values: rows in the table's own order, tuple elements in
        /// order and under their declared names, invariant numbers (also under a comma-decimal culture), enums by name,
        /// the comparer named, one row per line; object fields sorted by name; a member's own tuple names below it.
        /// </summary>
        [Fact]
        public void StaticTableGolden_DumpFormat()
        {
            FieldInfo field = typeof(StaticTableGoldenTests).GetField(nameof(FormatSample), BindingFlags.Static | BindingFlags.NonPublic)!;
            string dump, unnamed, values;
            CultureInfo previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                dump = DefinitionsDump.Table(FormatSample, field.FieldType, DefinitionsDump.TupleNames(field));
                unnamed = DefinitionsDump.Table(FormatSample, field.FieldType);
                values = DefinitionsDump.Values(FormatSample, DefinitionsDump.TupleNames(field));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
            Assert.Equal("type: Dictionary<String, ValueTuple<Single, DayOfWeek>>, comparer: OrdinalIgnoreCase\n"
                + "count: 2\n{\n"
                + "  \"b\": {\"Seconds\":0.1,\"Day\":\"Monday\"},\n"
                + "  \"a\": {\"Seconds\":2.5,\"Day\":\"Friday\"}\n}\n", dump);
            Assert.Contains("{\"Item1\":0.1,\"Item2\":\"Monday\"}", unnamed);
            // The values-only form (the S0 goldens): the shape line, then the same rows.
            Assert.Equal("shape: dictionary, key: String, comparer: OrdinalIgnoreCase\n" + dump[(dump.IndexOf('\n') + 1)..], values);
            Assert.True(DefinitionsDump.Values(new[] { 1, 2 }).StartsWith("shape: list\n", StringComparison.Ordinal));

            Assert.Equal("{\"Alpha\":1,\"Pairs\":[{\"Item\":7,\"Count\":2}],\"Zulu\":\"z\"}",
                DefinitionsDump.Compact(new SortedFields { Zulu = "z", Alpha = 1, Pairs = new() { (7, 2) } }));
        }

        /// <summary>Declared Zulu first: the dump still writes Alpha first; Pairs keeps its own tuple names.</summary>
        private sealed class SortedFields
        {
            public string Zulu;
            public int Alpha;
            public List<(uint Item, uint Count)> Pairs;
        }
    }
}
