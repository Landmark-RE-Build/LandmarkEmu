// CombatClientTableTests.cs: the client tables the Combat lane (L9) reads through ClientTable<T> (step S10 of the
// rework, docs/refactor-plan.md "Static data") give the rows the positional readers before them gave.

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Step S10 moved Game/Combat's own readers of the client's '^' tables (GameDataFiles.Rows, cells by position) to the
    /// typed reader <see cref="ClientTable{T}"/> (columns by header name, invariant numbers) through GameDataTables.Rows.
    /// Each test points the game data folder at the lane's synthetic fixtures (Data/ClientTables/L9, never copies of
    /// client files; their README names the cases), runs the replaced reader's code as it was (kept here as the
    /// reference) and the system's new one, and compares the two as text, under an en-US and a de-DE machine culture.
    /// </summary>
    public sealed class CombatClientTableTests : IDisposable
    {
        private readonly CultureInfo culture = CultureInfo.CurrentCulture;
        private readonly IConfiguration config;
        private readonly HashSet<uint> savedRemote;
        private readonly object savedNames;

        public CombatClientTableTests()
        {
            config = SharedConfiguration.ConfigurationForTests;
            SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = ClientTableFixtures.Folder("L9") }).Build();
            savedRemote = CharacterStats.RemoteForTests;
            CharacterStats.RemoteForTests = null;
            savedNames = StatNamesCache.GetValue(null);
            StatNamesCache.SetValue(null, null);
        }

        public void Dispose()
        {
            CultureInfo.CurrentCulture = culture;
            SharedConfiguration.ConfigurationForTests = config;
            CharacterStats.RemoteForTests = savedRemote;
            StatNamesCache.SetValue(null, savedNames);
        }

        /// <summary>StatNames' cache of the name texts (built once from the file).</summary>
        private static FieldInfo StatNamesCache => typeof(StatNames).GetField("names", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new MissingFieldException(nameof(StatNames), "names");

        // ---- CharacterStatDefinitions.txt, CalculatedStatDefinitions.txt (CharacterStats.cs, StatNames.cs) ---------------

        /// <summary>CharacterStats.RemoteIds before step S10 (SEND_TO_REMOTE_CLIENT by position, column 4).</summary>
        private static HashSet<uint> OldRemoteIds()
        {
            var ids = new HashSet<uint>();
            foreach (string[] r in GameDataFiles.Rows("CharacterStatDefinitions.txt"))
                if (r.Length > 4 && r[4].Trim() == "1" && uint.TryParse(r[0], out uint id))
                    ids.Add(id);
            return ids;
        }

        /// <summary>StatNames' table before step S10 (NAME_ID by position, column 11).</summary>
        private static Dictionary<uint, uint> OldStatNames()
            => GameDataFiles.Rows("CalculatedStatDefinitions.txt").Where(r => r.Length > 11 && uint.TryParse(r[0], out _))
                .GroupBy(r => uint.Parse(r[0])).ToDictionary(g => g.Key, g => uint.TryParse(g.First()[11], out uint n) ? n : 0u);

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void StatTables_AreTheRowsTheOldReaderGave(string machineCulture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);

            HashSet<uint> old = OldRemoteIds();
            Assert.Equal(new uint[] { 21, 22, 24, 25, 26 }, old.Order().ToArray());
            Assert.Equal(old.Order().ToArray(), CharacterStats.RemoteIds.Order().ToArray());

            Dictionary<uint, uint> names = OldStatNames();
            Assert.Equal("1:910001 2:910002 3:910003 4:0 5:0 6:910006 7:0 9:910009 10:910010",
                string.Join(" ", names.OrderBy(n => n.Key).Select(n => $"{n.Key}:{n.Value}")));
            foreach (uint stat in Enumerable.Range(0, 12).Select(i => (uint)i))
                Assert.Equal(names.GetValueOrDefault(stat), StatNames.NameText(stat));
            Assert.Equal(names, (Dictionary<uint, uint>)StatNamesCache.GetValue(null));
        }

        // ---- AbilityParameterDefinitions.txt, ProjectileDefinitions.txt (WeaponCombat.Desperado.cs, .Weapons.cs) --------

        /// <summary>WeaponCombat's StatMultiplier rows before step S10 (TYPE_NAME, PARAM_1-3 by position, columns 1, 4-6).</summary>
        private static Dictionary<uint, (uint, float, float)> OldParameterRows()
        {
            var rows = new Dictionary<uint, (uint, float, float)>();
            foreach (string[] r in GameDataFiles.Rows("AbilityParameterDefinitions.txt"))
                if (r.Length > 6 && r[1] == "StatMultiplier")
                    rows[r.U(0)] = ((uint)r.F(4), r.F(5), r.F(6));
            return rows;
        }

        /// <summary>WeaponCombat's projectile speeds before step S10 (SPEED by position, column 3).</summary>
        private static Dictionary<uint, float> OldProjectileSpeeds()
        {
            var speeds = new Dictionary<uint, float>();
            foreach (string[] r in GameDataFiles.Rows("ProjectileDefinitions.txt"))
                if (r.Length > 3 && uint.TryParse(r[0], out uint id)
                    && float.TryParse(r[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float speed))
                    speeds[id] = speed;
            return speeds;
        }

        /// <summary>A float to the bit, invariant.</summary>
        private static string R(float f) => f.ToString("R", CultureInfo.InvariantCulture);

        /// <summary>The speeds as text, in the dictionary's own order.</summary>
        private static string Text(Dictionary<uint, float> map) => string.Join(" ", map.Select(e => e.Key + ":" + R(e.Value)));

        /// <summary>The parameter rows as text, in the dictionary's own order.</summary>
        private static string Text(Dictionary<uint, (uint, float, float)> map)
            => string.Join(" ", map.Select(e => $"{e.Key}:({e.Value.Item1} {R(e.Value.Item2)} {R(e.Value.Item3)})"));

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void AbilityParameterTable_IsTheRowsTheOldReaderGave(string machineCulture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);

            string old = Text(OldParameterRows());
            Assert.Equal("701:(10 9 9) 702:(10 0.25 -3.5) 705:(0 0 0) 706:(12 2.5 10) 0:(10 5 0) 710:(0 0 0)", old);
            Assert.Equal(old, Text(WeaponCombat.LoadParameterRowsForTests()));
        }

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void ProjectileTable_IsTheRowsTheOldReaderGave(string machineCulture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            Dictionary<uint, float> saved = WeaponCombat.RowSpeedsForTests;
            try
            {
                WeaponCombat.RowSpeedsForTests = null;
                string old = Text(OldProjectileSpeeds());
                Assert.Equal("1:60 2:70 6:100 7:-5 9:45 10:0 12:80", old);
                Assert.Equal(70f, WeaponCombat.ProjectileSpeedForTests(2));
                Assert.Equal(40f, WeaponCombat.ProjectileSpeedForTests(7));
                Assert.Equal(old, Text(WeaponCombat.RowSpeedsForTests));
            }
            finally
            {
                WeaponCombat.RowSpeedsForTests = saved;
            }
        }

        // ---- InputActionGroupEntries.txt, WeaponAnimationClasses.txt, AnimationSelection*.txt (WeaponAttacks.cs) ---------

        /// <summary>WeaponAttacks' attack kinds before step S10 (TRIGGER_ID, ACTION_TYPE, ACTION_ID, DISPLAY_ON_TOOLTIP by
        /// position, columns 3, 12, 13, 18).</summary>
        private static Dictionary<uint, WeaponAttacks.Kind> OldKinds()
        {
            var map = new Dictionary<uint, WeaponAttacks.Kind>();
            foreach (string[] r in GameDataFiles.Rows("InputActionGroupEntries.txt"))
            {
                if (r.U(12) != 1 || r.U(13) == 0)
                    continue;
                bool follow = r.U(18) == 0;
                WeaponAttacks.Kind kind = r.U(3) switch
                {
                    9 => follow ? WeaponAttacks.Kind.BasicCombo : WeaponAttacks.Kind.Basic,
                    10 => follow ? WeaponAttacks.Kind.PowerCombo : WeaponAttacks.Kind.Power,
                    11 => WeaponAttacks.Kind.Special,
                    _ => WeaponAttacks.Kind.Unknown
                };
                if (kind != WeaponAttacks.Kind.Unknown)
                    map.TryAdd(r.U(13), kind);
            }
            return map;
        }

        /// <summary>WeaponAttacks' weapon model classes before step S10 (MODEL_FILE, ANIMATION_CLASS by position).</summary>
        private static Dictionary<string, uint> OldModelClasses()
        {
            var map = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
            foreach (string[] r in GameDataFiles.Rows("WeaponAnimationClasses.txt"))
                if (r.Length > 1 && uint.TryParse(r[1], out uint c))
                    map[r[0]] = c;
            return map;
        }

        /// <summary>WeaponAttacks.LoadClassAnimations before step S10 (AnimationSelection and its variables by position).</summary>
        private static Dictionary<(uint, uint), WeaponAttacks.Animation> OldClassAnimations()
        {
            var message = new Dictionary<uint, string>();
            foreach (string[] r in GameDataFiles.Rows("AnimationSelection.txt"))
                if (r.Length > 1)
                    message[r.U(0)] = r[1];
            var vars = new Dictionary<uint, Dictionary<string, string>>();
            foreach (string[] r in GameDataFiles.Rows("AnimationSelectionVariables.txt"))
            {
                if (r.Length < 4 || (r.Length > 4 && r[4].Length > 0))
                    continue;
                if (!vars.TryGetValue(r.U(1), out var v))
                    vars[r.U(1)] = v = new Dictionary<string, string>();
                v[r[2]] = r[3];
            }
            var enters = new Dictionary<(uint, uint), uint>();
            var releases = new Dictionary<(uint, uint), uint>();
            var oneShots = new Dictionary<(uint, uint), uint>();
            var times = new Dictionary<uint, float>();
            foreach ((uint id, var v) in vars.OrderBy(x => x.Key))
            {
                if (!v.TryGetValue("Class", out string cs) || !uint.TryParse(cs, out uint cls)
                    || !v.TryGetValue("AttackIndex", out string xs) || !uint.TryParse(xs, out uint index))
                    continue;
                if (v.GetValueOrDefault("Channeled") == "1" || v.ContainsKey("PlayBackSpeed"))
                    continue;
                if (v.TryGetValue("AttackTime", out string ts) && float.TryParse(ts, NumberStyles.Float, CultureInfo.InvariantCulture, out float t))
                    times[id] = t;
                var key = (cls, index);
                switch (message.GetValueOrDefault(id))
                {
                    case "Enter": enters.TryAdd(key, id); break;
                    case "Release": releases.TryAdd(key, id); break;
                    case "Attack": oneShots.TryAdd(key, id); break;
                }
            }
            var map = new Dictionary<(uint, uint), WeaponAttacks.Animation>();
            foreach (((uint, uint) key, uint enter) in enters)
            {
                uint release = releases.GetValueOrDefault(key);
                int ms = times.TryGetValue(enter, out float t) ? (int)(t * 1000) : 350;
                map[key] = new WeaponAttacks.Animation(enter, release, Math.Clamp(ms, 100, 1500));
            }
            foreach (((uint, uint) key, uint attack) in oneShots)
                map.TryAdd(key, new WeaponAttacks.Animation(attack, 0, 0));
            return map;
        }

        /// <summary>A dictionary as text, in its own order.</summary>
        private static string Text<TKey, TValue>(IEnumerable<KeyValuePair<TKey, TValue>> map)
            => string.Join(" ", map.Select(e => e.Key + ":" + e.Value));

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void WeaponAttackTables_AreTheRowsTheOldReaderGave(string machineCulture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            var kinds = WeaponAttacks.KindsForTests;
            var classes = WeaponAttacks.ModelClassesForTests;
            var animations = WeaponAttacks.ClassAnimationsForTests;
            try
            {
                WeaponAttacks.KindsForTests = null;
                WeaponAttacks.ModelClassesForTests = null;
                WeaponAttacks.ClassAnimationsForTests = null;

                string oldKinds = Text(OldKinds());
                Assert.Equal("8001:Basic 8002:BasicCombo 8003:Power 8004:PowerCombo 8005:Special 8010:PowerCombo 8011:Special 8013:BasicCombo 8014:BasicCombo 8016:Basic", oldKinds);
                Assert.Equal(WeaponAttacks.Kind.Basic, WeaponAttacks.KindOf(8001));
                Assert.Equal(oldKinds, Text(WeaponAttacks.KindsForTests));

                string oldClasses = Text(OldModelClasses());
                Assert.Equal("Wield_Sword_A.adr:1014 Wield_Bow_A.adr:1011 Wield_Staff_A.adr:1012 Wield_Plus.adr:1015", oldClasses);
                Assert.Equal(1011u, WeaponAttacks.ClassOf(new ItemDefinitionManager.ItemDefinition { ModelFile = "wield_bow_a.adr" }));
                Assert.Equal(oldClasses, Text(WeaponAttacks.ModelClassesForTests));
                Assert.Equal(StringComparer.OrdinalIgnoreCase, WeaponAttacks.ModelClassesForTests.Comparer);

                string oldAnimations = Text(OldClassAnimations());
                Assert.Contains("(1010, 0):Animation { Enter = 100, Release = 101, ReleaseMs = 400 }", oldAnimations);
                WeaponAttacks.LoadClassAnimationsForTests();
                Assert.Equal(oldAnimations, Text(WeaponAttacks.ClassAnimationsForTests));
            }
            finally
            {
                WeaponAttacks.KindsForTests = kinds;
                WeaponAttacks.ModelClassesForTests = classes;
                WeaponAttacks.ClassAnimationsForTests = animations;
            }
        }

        // ---- DynamicInputActionSystems.txt, DesignBased*.txt, InputActionGroupEntries.txt (WeaponInputs.cs) -------------

        /// <summary>WeaponInputs.Load before step S10 (every table by position), in full.</summary>
        private static Dictionary<uint, IReadOnlyList<WeaponInputs.Slot>> OldWeaponInputs()
        {
            var systems = GameDataFiles.Rows("DynamicInputActionSystems.txt").ToDictionary(r => r.U(0), r => r.U(1));
            var initial = GameDataFiles.Rows("DesignBasedStateMachineDefinition.txt").ToDictionary(r => r.U(0), r => r.U(1));
            var stateProps = GameDataFiles.Rows("DesignBasedStateDefinition.txt").ToDictionary(r => r.U(0), r => r.U(1));
            var props = GameDataFiles.Rows("DesignBasedStatePropertiesDefinition.txt").ToDictionary(r => r.U(0),
                r => (Action: r.U(1), Group: r.U(2), Start: r.F(4), Length: r.F(5)));
            var transitionsOf = GameDataFiles.Rows("DesignBasedStateMachineMap.txt").GroupBy(r => r.U(1))
                .ToDictionary(g => g.Key, g => g.Select(r => r.U(2)).ToList());
            var transitions = GameDataFiles.Rows("DesignBasedStateToStateTransitionMap.txt").ToDictionary(r => r.U(0),
                r => (From: r.U(1), Group: r.U(2), To: r.U(3)));
            var groupRules = GameDataFiles.Rows("DesignBasedTransitionGroupRuleMap.txt").GroupBy(r => r.U(1))
                .ToDictionary(g => g.Key, g => g.Select(r => r.U(2)).ToList());
            var rules = GameDataFiles.Rows("DesignBasedTransitionRuleDefinition.txt").ToDictionary(r => r.U(0),
                r => (Type: r.U(1), Param: r.U(2)));
            var entries = GameDataFiles.Rows("InputActionGroupEntries.txt").Select(r => (Id: r.U(0), Group: r.U(1),
                Trigger: r.U(3), Action: r.U(12), Cast: r.U(13), Order: r.U(19))).ToList();
            var entriesOf = entries.GroupBy(e => e.Group).ToDictionary(g => g.Key, g => g.ToList());

            var result = new Dictionary<uint, IReadOnlyList<WeaponInputs.Slot>>();
            foreach ((uint system, uint machine) in systems)
            {
                if (!initial.TryGetValue(machine, out uint start))
                    continue;
                var machineTransitions = (transitionsOf.GetValueOrDefault(machine) ?? new List<uint>())
                    .Where(transitions.ContainsKey).Select(t => transitions[t]).ToList();
                var slots = new List<WeaponInputs.Slot>();
                var seen = new HashSet<uint>();
                var queue = new Queue<(uint State, int Depth)>();
                queue.Enqueue((start, 0));
                while (queue.Count > 0)
                {
                    (uint state, int depth) = queue.Dequeue();
                    if (!seen.Add(state))
                        continue;
                    if (!stateProps.TryGetValue(state, out uint propId) || !props.TryGetValue(propId, out var p) || p.Action != 1)
                        continue;
                    var stateEntries = entriesOf.GetValueOrDefault(p.Group) ?? new();
                    foreach (var e in stateEntries)
                        if (e.Action == 1 && e.Cast != 0 && Enum.IsDefined(typeof(WeaponInputs.Button), e.Trigger)
                            && !slots.Any(s => s.CastId == e.Cast))
                            slots.Add(new WeaponInputs.Slot((WeaponInputs.Button)e.Trigger, e.Cast, depth, depth == 0 ? 0f : p.Start,
                                depth == 0 ? 0f : p.Length, e.Order));
                    var ids = stateEntries.Select(e => e.Id).ToHashSet();
                    foreach (var t in machineTransitions.Where(t => t.From == state))
                        if ((groupRules.GetValueOrDefault(t.Group) ?? new()).Any(r => rules.TryGetValue(r, out var rule)
                                && rule.Type == 1 && ids.Contains(rule.Param)))
                            queue.Enqueue((t.To, depth + 1));
                }
                if (slots.Count > 0)
                    result[system] = slots;
            }
            return result;
        }

        /// <summary>The input systems' slots as text, in the dictionary's own order; floats to the bit.</summary>
        private static string Text(Dictionary<uint, IReadOnlyList<WeaponInputs.Slot>> map)
            => string.Join(" ", map.Select(e => e.Key + ":[" + string.Join(", ", e.Value.Select(s =>
                $"({s.Button} {s.CastId} {s.Step} {R(s.WindowStart)} {R(s.WindowLength)} {s.DisplayOrder})")) + "]"));

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void WeaponInputTables_AreTheRowsTheOldReaderGave(string machineCulture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);

            string old = Text(OldWeaponInputs());
            Assert.Equal("1:[(Primary 8001 0 0 0 1), (Primary 8002 0 0 0 2), (Secondary 8003 0 0 0 3), (Secondary 8004 0 0 0 4), "
                + "(Tertiary 8005 1 0.25 1.5 1)] "
                + "2:[(Primary 8001 0 0 0 1), (Tertiary 8011 0 0 0 2), (Primary 8013 1 0.5 0 0), (Primary 8014 1 0.5 0 0), (Primary 8016 1 0.5 0 5)] "
                + "0:[(Primary 8001 0 0 0 1), (Primary 8002 0 0 0 2), (Secondary 8003 0 0 0 3), (Secondary 8004 0 0 0 4), "
                + "(Tertiary 8005 1 0.25 1.5 1)]", old);
            Assert.Equal(old, Text(WeaponInputs.LoadForTests()));
        }
    }
}
