// GamesClientTableTests.cs: the client tables the Games lane (L6) reads through ClientTable<T> (step S10 of the
// rework, docs/refactor-plan.md "Static data") give the rows the positional readers before them gave.
using System.Runtime.CompilerServices;

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Step S10 moved Game/Games' own readers of the client's '^' tables (GameDataFiles.Rows, cells by position) to the
    /// typed reader <see cref="ClientTable{T}"/> (columns by header name, invariant numbers) through GameDataTables.Rows.
    /// Each test points the game data folder at the lane's synthetic fixtures (Data/ClientTables/L6, never copies of
    /// client files; their README names the cases), runs the replaced reader's code as it was (kept here as the
    /// reference) and the system's new one, and compares the two as text, under an en-US and a de-DE machine culture.
    /// </summary>
    public sealed class GamesClientTableTests : IDisposable
    {
        /// <summary>InstancedGames' caches of the Ig* tables (each built once from the files).</summary>
        private static readonly string[] InstancedGameCaches =
            { "roles", "generalSettings", "ruleTypeParameters", "ruleTypes", "placementProps", "rules", "typeParamRows", "ruleOverrides" };

        private readonly CultureInfo culture = CultureInfo.CurrentCulture;
        private readonly IConfiguration config;
        private readonly Dictionary<string, object> savedCaches = new();

        public GamesClientTableTests()
        {
            config = SharedConfiguration.ConfigurationForTests;
            SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = ClientTableFixtures.Folder("L6") }).Build();
            foreach (string name in InstancedGameCaches)
            {
                savedCaches[name] = CacheField(name).GetValue(null);
                CacheField(name).SetValue(null, null);
            }
        }

        public void Dispose()
        {
            CultureInfo.CurrentCulture = culture;
            SharedConfiguration.ConfigurationForTests = config;
            foreach ((string name, object value) in savedCaches)
                CacheField(name).SetValue(null, value);
        }

        private static FieldInfo CacheField(string name)
            => typeof(InstancedGames).GetField(name, BindingFlags.Static | BindingFlags.NonPublic)
                ?? throw new MissingFieldException(nameof(InstancedGames), name);

        /// <summary>
        /// A value as text: numbers invariant (floats to the bit), strings quoted, tuples, records and classes as their
        /// values in declaration order (public properties, then public fields), lists and dictionaries in their order.
        /// </summary>
        private static string Text(object value) => value switch
        {
            null => "null",
            string s => "'" + s + "'",
            float f => f.ToString("R", CultureInfo.InvariantCulture),
            double d => d.ToString("R", CultureInfo.InvariantCulture),
            bool or Enum => value.ToString(),
            IConvertible c => c.ToString(CultureInfo.InvariantCulture),
            IDictionary map => "{" + string.Join(", ", map.Keys.Cast<object>().Select(k => Text(k) + ": " + Text(map[k]))) + "}",
            ITuple tuple => "(" + string.Join(" ", Enumerable.Range(0, tuple.Length).Select(i => Text(tuple[i]))) + ")",
            IEnumerable list => "[" + string.Join(", ", list.Cast<object>().Select(Text)) + "]",
            _ => "(" + string.Join(" ", value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => Text(p.GetValue(value)))
                .Concat(value.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => Text(f.GetValue(value))))) + ")",
        };

        // ---- Ig*.txt, RefIgGeneralSettingsTypes.txt (Games/InstancedGames.Editor.cs, .Rework.cs, .Rules.cs) --------

        /// <summary>InstancedGames.Roles before step S10 (IgPropRoleProps + IgPropRoles by position).</summary>
        private static object OldRoles()
        {
            var props = GameDataFiles.Rows("IgPropRoleProps.txt").Select(r => (Role: r.U(1), Prop: r.U(2)))
                .GroupBy(p => p.Role).ToDictionary(g => g.Key, g => g.Select(p => p.Prop).ToList());
            return GameDataFiles.Rows("IgPropRoles.txt")
                .Select(r => (r.U(0), r.U(1), r.I(2) == 1, r.I(3), r.I(4), r.U(5),
                    props.TryGetValue(r.U(0), out var list) ? list : new List<uint>()))
                .ToList();
        }

        /// <summary>InstancedGames.GeneralSettings before step S10 (RefIgGeneralSettingsTypes + IgGeneralSetting by position).</summary>
        private static object OldGeneralSettings()
        {
            var types = GameDataFiles.Rows("RefIgGeneralSettingsTypes.txt").ToDictionary(r => r.U(0), r => (Type: r.U(1), Code: r.S(2)));
            return GameDataFiles.Rows("IgGeneralSetting.txt")
                .Where(r => types.ContainsKey(r.U(1)))
                .Select(r =>
                {
                    var t = types[r.U(1)];
                    string def = t.Type switch
                    {
                        3 => r.I(5) != 0 ? "True" : "False",
                        2 => r.S(4),
                        4 => r.S(6),
                        _ => r.I(3).ToString()
                    };
                    // GeneralSetting(RowId, SettingId, Set, Code, ValueType, Default, Adjustable, Min, Max) { NameId, Sort }
                    return (r.U(0), r.U(1), r.U(2), t.Code, t.Type, def, r.I(7) != 0, r.I(8), r.I(9), r.U(11), r.I(15));
                }).ToList();
        }

        /// <summary>InstancedGames.RuleTypeParameters' cache before step S10 (IgRuleTypeParameters by position).</summary>
        private static object OldRuleTypeParameters()
            => GameDataFiles.Rows("IgRuleTypeParameters.txt")
                .Select(r => (Type: r.U(1), Parameter: (Id: r.U(0), ParamType: r.U(2), NameId: r.U(3), Min: r.S(4), Max: r.S(5), Default: r.S(6))))
                .GroupBy(r => r.Type)
                .ToDictionary(g => g.Key, g => g.Select(r => r.Parameter).OrderBy(p => p.Id).ToList());

        /// <summary>InstancedGames.RuleTypes before step S10 (IgRuleTypes by position).</summary>
        private static object OldRuleTypes()
            => GameDataFiles.Rows("IgRuleTypes.txt")
                .Select(r => (Id: r.U(0), r.U(1), r.I(3) != 0, r.I(4), r.I(5), r.I(6) != 0, r.S(8), r.I(9) != 0))
                .GroupBy(t => t.Id).ToDictionary(g => g.Key, g => g.First());

        /// <summary>
        /// InstancedGames.EnsureLoaded / LoadRules before step S10, the parts read from the tables: the Game Table props,
        /// the rule type parameters and overrides, and per rule set (IgRuleSets) its id, name text id, team count, FFA
        /// flag and IgRules rows.
        /// </summary>
        private static (object PlacementProps, object TypeParamRows, object RuleOverrides, object RuleSets) OldRuleSets()
        {
            var placementProps = GameDataFiles.Rows("IgRuleSetPlacementProps.txt").ToDictionary(r => r.U(1), r => r.U(2));
            var typeParamRows = GameDataFiles.Rows("IgRuleTypeParameters.txt")
                .Select(r => (Id: r.U(0), Type: r.U(1), NameId: r.U(3), Min: r.S(4), Max: r.S(5), Default: r.S(6)))
                .GroupBy(p => p.Type).ToDictionary(g => g.Key, g => g.OrderBy(p => p.Id).ToList());
            var ruleOverrides = GameDataFiles.Rows("IgRuleParameters.txt")
                .Select(r => (Id: r.U(0), Rule: r.U(1), Value: r.S(2)))
                .GroupBy(o => o.Rule).ToDictionary(g => g.Key, g => g.OrderBy(o => o.Id).Select(o => o.Value).ToList());
            var ruleRows = GameDataFiles.Rows("IgRules.txt").Select(r => (Id: r.U(0), Set: r.U(1), Type: r.U(2))).ToList();
            var sets = new Dictionary<uint, (uint, uint, int, bool, List<(uint, uint)>)>();
            foreach (string[] row in GameDataFiles.Rows("IgRuleSets.txt"))
                sets[row.U(0)] = (row.U(0), row.U(1), row.I(3), row.I(4) != 0,
                    ruleRows.Where(r => r.Set == row.U(0)).Select(r => (r.Id, r.Type)).ToList());
            return (placementProps, typeParamRows, ruleOverrides, sets);
        }

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void InstancedGameTables_AreTheRowsTheOldReaderGave(string machineCulture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);

            string roles = Text(Private.Call(typeof(InstancedGames), "Roles"));
            Assert.Equal(Text(OldRoles()), roles);
            Assert.Contains("(2 12 True 1 10 700002 [9002, 9003])", roles);

            string settings = Text(Private.Call(typeof(InstancedGames), "GeneralSettings"));
            Assert.Equal(Text(OldGeneralSettings()), settings);
            Assert.Contains("(4 4 50 'Test_String' 4 'Side A' True 0 0 800004 3)", settings);

            Private.Call(typeof(InstancedGames), "RuleTypeParameters", 1u);
            string parameters = Text(CacheField("ruleTypeParameters").GetValue(null));
            Assert.Equal(Text(OldRuleTypeParameters()), parameters);
            Assert.Contains("1: [(1 1 900001 '0' '10' '1'), (3 5 900003 '60' '3600' '900')]", parameters);

            string ruleTypes = Text(Private.Call(typeof(InstancedGames), "RuleTypes"));
            Assert.Equal(Text(OldRuleTypes()), ruleTypes);
            Assert.Contains("2: (2 910002 True 2 4 False 'MadeUpTwo' False)", ruleTypes);

            Assert.False(InstancedGames.IsGameTable(1));   // loads the rule sets (EnsureLoaded)
            (object placementProps, object typeParamRows, object ruleOverrides, object ruleSets) = OldRuleSets();
            Assert.Equal(Text(placementProps), Text(CacheField("placementProps").GetValue(null)));
            Assert.Equal(Text(typeParamRows), Text(CacheField("typeParamRows").GetValue(null)));
            Assert.Equal(Text(ruleOverrides), Text(CacheField("ruleOverrides").GetValue(null)));
            var loaded = (IDictionary)CacheField("rules").GetValue(null)!;
            string sets = Text(loaded.Keys.Cast<object>().ToDictionary(k => k, k =>
            {
                var set = (InstancedGames.Rules)loaded[k]!;
                return (set.Id, set.NameId, set.TeamCount, set.HasFfaTeam, set.RuleRows);
            }));
            Assert.Equal(Text(ruleSets), sets);
            Assert.Contains("1: (1 0 0 True [(1 1), (2 2)])", sets);
            Assert.True(InstancedGames.IsGameTable(9105));
        }

        // ---- PropCategoryGroup.txt / PropCategoryPropMap.txt (Games/StoryTools.Kinds.cs, the creature props) ---------

        /// <summary>StoryTools.IsCreatureProp's set before step S10 (both tables by position; category 98 and its children).</summary>
        private static List<uint> OldCreatureProps()
        {
            var categories = new HashSet<uint> { 98 };
            foreach (string[] r in GameDataFiles.Rows("PropCategoryGroup.txt"))
                if (r.U(0) == 98)
                    categories.Add(r.U(1));
            return GameDataFiles.Rows("PropCategoryPropMap.txt").Where(r => categories.Contains(r.U(1)))
                .Select(r => r.U(2)).Where(p => p != 0).ToHashSet().ToList();
        }

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void CreatureProps_AreTheRowsTheOldReaderGave(string machineCulture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            HashSet<uint> previous = StoryTools.CreaturePropsForTests;
            try
            {
                StoryTools.CreaturePropsForTests = null;
                Assert.True(Private.Call<bool>(typeof(StoryTools), "IsCreatureProp", 7006u));
                List<uint> expected = OldCreatureProps();
                Assert.Equal(new List<uint> { 7001, 7002, 7005, 7006, 7007, 7011 }, expected);
                Assert.Equal(expected, StoryTools.CreaturePropsForTests.ToList());
            }
            finally
            {
                StoryTools.CreaturePropsForTests = previous;
            }
        }
    }
}
