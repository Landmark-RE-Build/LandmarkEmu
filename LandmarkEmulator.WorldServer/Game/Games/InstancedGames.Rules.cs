// InstancedGames.Rules.cs: part of the partial class InstancedGames (main file: InstancedGames.cs).
//
// Rule sets from the client's Ig* tables (rule sets, rules, rule type parameters and their overrides), which props are
// Game Tables, a table's own settings applied to its rule set, and the dev listing of the resolved rule sets.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class InstancedGames
    {
        /// <summary>An IgRuleTypeParameters row a rule set uses: name text, range, and whether it's a yes/no.</summary>
        public record Parameter(uint Id, uint NameId, float Min, float Max, bool Flag);

        /// <summary>Is this prop a game table (a site game's controller, IgRuleSetPlacementProps)?</summary>
        public static bool IsGameTable(uint propId)
        {
            EnsureLoaded();
            return placementProps.ContainsKey(propId);
        }

        // The client's Ig* rule tables as the server reads them (step S10 of the rework: the typed client-table reader,
        // columns by header name). All lenient: a missing or unreadable cell reads as 0 / "", as the positional reader
        // before it read it.

        /// <summary>A row of IgRuleSetPlacementProps.txt: a Game Table prop and the rule set it hosts.</summary>
        [ClientTable("IgRuleSetPlacementProps.txt", Lenient = true)]
        private sealed class RuleSetPlacementPropRow
        {
            public uint PlacementPropId { get; set; }
            public uint RuleSetId { get; set; }
        }

        /// <summary>A row of IgRuleTypeParameters.txt (the editor's RuleTypeParameters reads it too); min, max and default stay text.</summary>
        [ClientTable("IgRuleTypeParameters.txt", Lenient = true)]
        private sealed class RuleTypeParameterRow
        {
            public uint Id { get; set; }
            public uint RuleTypeId { get; set; }
            public uint ParamTypeId { get; set; }
            public uint NameId { get; set; }
            public string MinValue { get; set; } = "";
            public string MaxValue { get; set; } = "";
            public string DefaultValue { get; set; } = "";
        }

        /// <summary>A row of IgRuleParameters.txt: one IgRules row's override of a parameter default (text).</summary>
        [ClientTable("IgRuleParameters.txt", Lenient = true)]
        private sealed class RuleParameterRow
        {
            public uint Id { get; set; }
            public uint RuleId { get; set; }
            public string OverrideDefaultValue { get; set; } = "";
        }

        /// <summary>A row of IgRules.txt: a rule (of a rule type) in a rule set.</summary>
        [ClientTable("IgRules.txt", Lenient = true)]
        private sealed class RuleRow
        {
            public uint Id { get; set; }
            public uint RuleSetId { get; set; }
            public uint RuleTypeId { get; set; }
        }

        /// <summary>A row of IgRuleSets.txt.</summary>
        [ClientTable("IgRuleSets.txt", Lenient = true)]
        private sealed class RuleSetRow
        {
            public uint Id { get; set; }
            public uint NameId { get; set; }
            public int DefaultTeamCount { get; set; }
            public int HasFfaTeamByDefault { get; set; }
        }

        private static void EnsureLoaded()
        {
            if (rules != null)
                return;
            placementProps = GameDataTables.Rows<RuleSetPlacementPropRow>().ToDictionary(r => r.PlacementPropId, r => r.RuleSetId);
            rules = LoadRules();
            log.Info($"Site games: {placementProps.Count} game tables, {rules.Count} rule sets.");
        }

        private static Dictionary<uint, Rules> LoadRules()
        {
            typeParamRows = GameDataTables.Rows<RuleTypeParameterRow>()
                .Select(r => (Id: r.Id, Type: r.RuleTypeId, NameId: r.NameId, Min: r.MinValue, Max: r.MaxValue, Default: r.DefaultValue))
                .GroupBy(p => p.Type).ToDictionary(g => g.Key, g => g.OrderBy(p => p.Id).ToList());
            ruleOverrides = GameDataTables.Rows<RuleParameterRow>()
                .Select(r => (Id: r.Id, Rule: r.RuleId, Value: r.OverrideDefaultValue))
                .GroupBy(o => o.Rule).ToDictionary(g => g.Key, g => g.OrderBy(o => o.Id).Select(o => o.Value).ToList());
            var ruleRows = GameDataTables.Rows<RuleRow>().Select(r => (Id: r.Id, Set: r.RuleSetId, Type: r.RuleTypeId)).ToList();

            var result = new Dictionary<uint, Rules>();
            foreach (RuleSetRow row in GameDataTables.Rows<RuleSetRow>())
            {
                var set = new Rules { Id = row.Id, NameId = row.NameId, TeamCount = row.DefaultTeamCount, HasFfaTeam = row.HasFfaTeamByDefault != 0 };
                set.Name = Shared.GameTable.Text.TextManager.Instance.GetTextForId(set.NameId) ?? $"Game {set.Id}";
                set.RuleRows = ruleRows.Where(r => r.Set == set.Id).Select(r => (r.Id, r.Type)).ToList();
                set.Values = ValuesFor(set.RuleRows);
                // The 0.589-style settings window (TableSettings) offers the parameters of the set's own rules.
                foreach ((uint _, uint type) in set.RuleRows)
                    foreach (var p in typeParamRows.GetValueOrDefault(type) ?? new())
                    {
                        bool flag = bool.TryParse(p.Default, out _);
                        float.TryParse(p.Min, NumberStyles.Float, CultureInfo.InvariantCulture, out float min);
                        float.TryParse(p.Max, NumberStyles.Float, CultureInfo.InvariantCulture, out float max);
                        if (p.NameId != 0 && set.Parameters.All(x => x.Id != p.Id))
                            set.Parameters.Add(new Parameter(p.Id, p.NameId, flag ? 0 : min, flag ? 1 : max, flag));
                    }
                ApplyValues(set);
                // The general settings' defaults (IgGeneralSetting): teams, players, observers, PvP, names...
                Func<uint, string> defaults = id => GeneralSettings().FirstOrDefault(g => g.Set == set.Id && g.SettingId == id)?.Default;
                ApplyGeneral(set, defaults);
                ApplyScoreVictorySetting(set, defaults);
                result[set.Id] = set;
            }
            return result;
        }

        /// <summary>
        /// Parameter values (by IgRuleTypeParameters id) of a list of rules: each rule type's defaults, overridden per
        /// IgRules row by IgRuleParameters (same order as the type's parameters). Rows the server made up
        /// (<see cref="SyntheticRuleBase"/>) have no overrides.
        /// </summary>
        private static Dictionary<uint, int> ValuesFor(IEnumerable<(uint Index, uint Type)> rows)
        {
            var values = new Dictionary<uint, int>();
            foreach ((uint index, uint type) in rows)
            {
                if (!typeParamRows.TryGetValue(type, out var parameters))
                    continue;
                ruleOverrides.TryGetValue(index, out var own);
                for (int i = 0; i < parameters.Count; i++)
                {
                    string text = index < SyntheticRuleBase && own != null && i < own.Count && own[i].Length > 0 ? own[i] : parameters[i].Default;
                    if (int.TryParse(text, out int v))
                        values[parameters[i].Id] = v;
                    else if (bool.TryParse(text, out bool b))
                        values[parameters[i].Id] = b ? 1 : 0;
                }
            }
            return values;
        }

        /// <summary>The rule fields from the parameter values (IgRuleTypeParameters ids) and the rules present.</summary>
        private static void ApplyValues(Rules set)
        {
            int Value(uint param, int fallback) => set.Values.TryGetValue(param, out int v) ? v : fallback;
            bool Has(uint type) => set.RuleRows.Any(r => r.Type == type);
            set.HasTimeLimit = Has(1);
            set.KillScoring = Has(2);
            set.ZoneControl = Has(11);
            set.TimeLimitSeconds = Math.Max(10, Value(1, 600));
            set.PointsPerKill = set.KillScoring ? Value(2, 1) : 0;
            set.PenaltyPerDeath = Value(3, 0);
            set.SelfKillPenalty = Value(6, 0);
            set.EnvironmentPenalty = Value(7, 0);
            set.PointLimit = Value(10, 0);
            set.TeamPointLimit = Value(11, 0);
            // Respawn delay: type 12 (team games) or 13.
            set.RespawnDelaySeconds = Value(19, Value(20, 6));
            // Rule type 11: 14 Points Per Capture, 15 Points Per Score Tick, 16 Score Tick Interval, 23 Time to Capture
            // (21/22 "Control Point is Spawner" / its spawn delay: not used).
            set.PointsPerCapture = Value(14, 0);
            set.PointsPerTick = Value(15, 0);
            set.TickSeconds = Math.Max(1, Value(16, 10));
            set.CaptureSeconds = Math.Max(1, Value(23, 5));
        }

        /// <summary>The settings-window key of a rule parameter on a Game Table.</summary>
        public static string ParameterKey(uint parameterId) => $"ig_rule_param_{parameterId}";

        /// <summary>
        /// A Game Table's settings (its prop settings window): the rule set's parameters with their names and ranges from
        /// IgRuleTypeParameters, defaulting to the rule set's values. Empty for other props.
        /// </summary>
        public static List<PropSettings.Definition> TableSettings(uint propId)
        {
            EnsureLoaded();
            // The 0.695 Score Node's one setting (Point Amount, row 109; see InstancedGames.Rework.cs).
            if (propId == ScoreNodeProp)
                return ScoreNodeSettings();
            if (!placementProps.TryGetValue(propId, out uint setId) || !rules.TryGetValue(setId, out Rules set))
                return new List<PropSettings.Definition>();
            return set.Parameters.Select(p => new PropSettings.Definition(10000 + p.Id, ParameterKey(p.Id), p.NameId, 0,
                set.Values.TryGetValue(p.Id, out int v) ? v : 0, p.Max, p.Min, p.Flag ? 1 : Math.Max(1, (p.Max - p.Min) >= 600 ? 30 : 1))).ToList();
        }

        /// <summary>
        /// The rule set with this table's own settings applied (a copy): the general settings saved in the game editor
        /// (<see cref="ApplyGeneral"/>), the rules switched on / off there (<see cref="ActiveRuleRows"/>) and their
        /// parameters. The running round keeps the copy it started with (<see cref="StartRound"/>); outside a round the
        /// game follows every change (<see cref="SettingsChanged"/>).
        /// </summary>
        private static Rules RulesFor(Game game)
        {
            Rules baseSet = rules[placementProps[game.PropId]];
            var own = new Rules
            {
                Id = baseSet.Id, NameId = baseSet.NameId, Name = baseSet.Name, TeamCount = baseSet.TeamCount, HasFfaTeam = baseSet.HasFfaTeam,
                CountdownMs = baseSet.CountdownMs, Parameters = baseSet.Parameters
            };
            ApplyGeneral(own, id => GeneralSettings().FirstOrDefault(g => g.Set == baseSet.Id && g.SettingId == id) is GeneralSetting g
                ? GeneralValue(game, g) : null);
            own.RuleRows = ActiveRuleRows(game, baseSet, own.TeamCount);
            own.Values = ValuesFor(own.RuleRows);
            foreach ((uint _, uint type) in own.RuleRows)
                foreach (var p in typeParamRows.GetValueOrDefault(type) ?? new())
                    if (PropSettings.TryGetSaved(game.Guid, ParameterKey(p.Id), out float v))
                        own.Values[p.Id] = (int)v;
            ApplyValues(own);
            ApplyScoreVictorySetting(own, id => GeneralSettings().FirstOrDefault(g => g.Set == baseSet.Id && g.SettingId == id) is GeneralSetting g
                ? GeneralValue(game, g) : null);
            return own;
        }

        /// <summary>Dev: the rule sets as the server resolved them.</summary>
        public static string DescribeRules()
        {
            EnsureLoaded();
            return string.Join("; ", rules.Values.Select(r => $"{r.Id} {r.Name}: teams {r.TeamCount}, players {r.MinPlayers}-{r.MaxPlayers}, "
                + $"{(r.HasTimeLimit ? r.TimeLimitSeconds + "s" : "no time limit")}, points {r.PointLimit}/{r.TeamPointLimit}, kill {r.PointsPerKill} death {r.PenaltyPerDeath} "
                + $"self {r.SelfKillPenalty}, respawn {r.RespawnDelaySeconds}s, countdown {r.CountdownMs}ms, PvP {r.PvP}, "
                + $"rules {string.Join(",", r.RuleRows.Select(x => x.Type))}"));
        }
    }
}
