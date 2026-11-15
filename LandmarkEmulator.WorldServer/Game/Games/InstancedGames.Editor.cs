namespace LandmarkEmulator.WorldServer.Game.Games
{
    /// <summary>
    /// The site game editor (the client's RulesetObjectSettings window: "Prop Settings" tab = the game's prop recipe,
    /// "Game Settings" tab, Enable / Disable Game). Decoded from ClientInstancedGameManager (DAT_145358b90 (0.589;
    /// 0.695 DAT_145438110)):
    ///
    /// - Lua Claims.RequestGainActiveAuthorshipOfGame / RequestLoseActiveAuthorshipOfGame send InstancedGame request
    ///   type 1 / 2 {u64 game} (FUN_14343e590 / FUN_14343e840). The client handles no request reply for these: the
    ///   server answers with the recipe.
    /// - PropRecipe (sub 4, reader FUN_143427a10, handler HandleGameRecipePacket FUN_143438b30): u64 game (manager
    ///   +0x30 = the game being authored; 0 = none → GameEvents:OnCloseInstancedGameSettings), bool game enabled
    ///   (+0x8c), bool has required props (+0x8d), u32 n × item, bool open (→ OnOpenInstancedGameSettings). The list is
    ///   rebuilt from every packet. Item (0.695 FUN_1434d7f90; 0.589 FUN_1434282f0 without the last u32): u32 id,
    ///   LocalizedString name {u32 text id, string (used when not empty)}, u32 rule index, u32 role, u32 slot, u64 prop
    ///   guid, bool include (false = remove that guid's row), u32 team (non-zero → " - team name" after the role name),
    ///   bool optional, u32 ScriptPropId (+0x44). The window's rows
    ///   (FUN_143440a30, data source RulesetObjects.PropSettings.CategoryList): a placed prop (guid ≠ 0) shows Remove /
    ///   Go To buttons, an unplaced one an Add button and "required" unless optional.
    /// - Lua InstancedGame.RequestPropRecipeList → sub 5 {u64 game}; EnableGame → sub 0x10 StartRequest {u64 game};
    ///   DisableGame → sub 0x11 EndRequest {u64 game} (0.695 numbers; 0.589 0xF / 0x10, FUN_14343ec70 / FUN_14343e530;
    ///   0.695 readers FUN_1434db7e0 / FUN_1434da430; allowed by FUN_143440890 for the authored game).
    ///
    /// Roles come from the client tables: IgRules (rule set → rule types), IgPropRoles (rule type → role: per-team flag,
    /// min / max count, name) and IgPropRoleProps (role → props), e.g. Team Spawn Point (1223 / 1367, per team, 1-10),
    /// Neutral Spawn Point (1371), Control Point (1224), Game Marker (1436).
    /// </summary>
    public static partial class InstancedGames
    {

        /// <summary>A prop role a rule type asks for (IgPropRoles + IgPropRoleProps).</summary>
        private record Role(uint Id, uint RuleType, bool PerTeam, int Min, int Max, uint NameId, List<uint> Props);

        /// <summary>
        /// A row of the client's IgPropRoleProps.txt as the server reads it (step S10 of the rework: the typed
        /// client-table reader, columns by header name). Lenient: a missing or unreadable cell reads as 0, as the
        /// positional reader before it read it.
        /// </summary>
        [ClientTable("IgPropRoleProps.txt", Lenient = true)]
        private sealed class PropRolePropRow
        {
            public uint PropRoleId { get; set; }
            public uint PropId { get; set; }
        }

        /// <summary>
        /// A row of the client's IgPropRoles.txt (step S10, columns by header name). Lenient: a missing or unreadable
        /// cell reads as 0, as the positional reader before it read it. PROP_ROLE_TYPE 1 = one prop per team.
        /// </summary>
        [ClientTable("IgPropRoles.txt", Lenient = true)]
        private sealed class PropRoleRow
        {
            public uint Id { get; set; }
            public uint RuleTypeId { get; set; }
            public int PropRoleType { get; set; }
            public int MinPropCount { get; set; }
            public int MaxPropCount { get; set; }
            public uint NameId { get; set; }
        }

        private static List<Role> roles;

        private static List<Role> Roles()
        {
            if (roles != null)
                return roles;
            var props = GameDataTables.Rows<PropRolePropRow>().Select(r => (Role: r.PropRoleId, Prop: r.PropId))
                .GroupBy(p => p.Role).ToDictionary(g => g.Key, g => g.Select(p => p.Prop).ToList());
            roles = GameDataTables.Rows<PropRoleRow>()
                .Select(r => new Role(r.Id, r.RuleTypeId, r.PropRoleType == 1, r.MinPropCount, r.MaxPropCount, r.NameId,
                    props.TryGetValue(r.Id, out var list) ? list : new List<uint>()))
                .ToList();
            return roles;
        }

        /// <summary>One row of the editor's prop list. ScriptProp: the 0.695 "ScriptPropId" (item +0x44) of a script prop row.</summary>
        private record RecipeItem(uint RoleId, uint NameId, uint RuleIndex, uint Slot, ulong Prop, uint Team, bool Optional, uint ScriptProp = 0);

        /// <summary>
        /// The game's prop recipe: for every role its active rules ask for (per team for team roles: team t uses the
        /// role's t-th prop when it has one per team), the props placed on the site, then rows for the missing required
        /// ones and one optional "add" row while the role has room. The 0.695 Game Table also lists its script props
        /// (<see cref="ScriptProps"/>: Score Node, Victory Node).
        /// </summary>
        private static List<RecipeItem> Recipe(Game game, out bool complete)
        {
            complete = true;
            var items = new List<RecipeItem>();
            Rules current = RulesFor(game);
            int teams = Math.Max(1, current.TeamCount);
            foreach ((uint ruleIndex, uint ruleType) in current.RuleRows)
                foreach (Role role in Roles().Where(r => r.RuleType == ruleType))
                    for (int t = 0; t < (role.PerTeam ? teams : 1); t++)
                    {
                        var propIds = role.PerTeam && role.Props.Count >= teams ? new HashSet<uint> { role.Props[t] } : role.Props.ToHashSet();
                        uint team = role.PerTeam ? (uint)(t + 1) : 0u;
                        var placed = Props.PlacedOf(game.Zone, propIds)
                            .Where(p => Claims.ClaimAt(game.Zone, p.Position) == game.ClaimId)
                            .OrderBy(p => p.Guid).ToList();
                        uint slot = 0;
                        foreach (var p in placed)
                            items.Add(new RecipeItem(role.Id, role.NameId, ruleIndex, slot++, p.Guid, team, slot > Math.Max(0, role.Min)));
                        for (int i = placed.Count; i < role.Min; i++)
                        {
                            items.Add(new RecipeItem(role.Id, role.NameId, ruleIndex, slot++, 0, team, false));
                            complete = false;
                        }
                        if (role.Max < 0 || slot < role.Max)
                            items.Add(new RecipeItem(role.Id, role.NameId, ruleIndex, slot, 0, team, true));
                    }
            items.AddRange(ScriptPropRows(game));
            return items;
        }

        /// <summary>PropRecipe sub 4 to one editor (game null = close the editor).</summary>
        private static void SendRecipe(Player session, Game game, bool open)
        {
            if (game == null)
            {
                session.Send(new InstancedGamePropRecipe { Game = 0, Enabled = false, Complete = false, Open = false });
                return;
            }
            // Script prop rows are 0.695 only (0.589 items have no ScriptPropId and the props don't exist there).
            List<RecipeItem> items = Recipe(game, out bool complete);
            session.Send(new InstancedGamePropRecipe
            {
                Game = game.Guid,
                Enabled = !game.Disabled,
                Complete = complete,
                Items = items.Select(item => new InstancedGamePropRecipeItem
                {
                    Id = item.ScriptProp != 0 ? item.ScriptProp : item.RoleId,
                    NameId = item.NameId,
                    Name = "",
                    RuleIndex = item.RuleIndex,
                    Role = item.RoleId,
                    Slot = item.Slot,
                    Prop = item.Prop,
                    Unknown1 = true,
                    Team = item.Team,
                    Optional = item.Optional,
                    // 0.695 "ScriptPropId", echoed by PropRequest. 0 for role rows.
                    ScriptProp = item.ScriptProp
                }).ToList(),
                Open = open
            });
            game.EditorRecipe = Signature(items, game);
        }

        private static string Signature(List<RecipeItem> items, Game game)
            => (game.Disabled ? "d" : "e") + string.Join(",", items.Select(i => $"{i.RoleId}.{i.ScriptProp}.{i.Team}.{i.Slot}.{i.Prop:X}"));

        /// <summary>Request type 1: the player opens the game editor (needs build rights on the Game Table).</summary>
        private static void GainAuthorship(Player session, Game game)
        {
            if (game == null || !Props.CanEdit(session, game.Guid))
            {
                Chat.System(session, game == null ? "There is no game on this build site." : "You can't edit this game.");
                return;
            }
            lock (sync)
            {
                foreach (Game g in gamesByClaim.Values)
                    g.Editors.Remove(session);
                game.Editors.Add(session);
            }
            SendConfiguration(session, game);
            SendRecipe(session, game, true);
            log.Info($"{session.CharacterName} edits {Title(game)} on site {game.ClaimId}.");
        }

        /// <summary>
        /// The Game Table's Settings (PropBase 0x1B): when the table hosts its site's game, opens the game editor for it.
        /// False for other props (and tables that don't host the game: a second table on a site).
        /// </summary>
        public static bool EditTable(Player session, ulong table)
        {
            EnsureLoaded();
            Game game = GameByGuid(table);
            if (game == null)
                return false;
            GainAuthorship(session, game);
            return true;
        }

        /// <summary>Dev "gameedit [off]": opens / closes the game editor for the site's game.</summary>
        public static void Edit(Player session, bool open)
        {
            EnsureLoaded();
            if (open)
                GainAuthorship(session, GameAt(session));
            else
                LoseAuthorship(session);
        }

        /// <summary>
        /// Is this prop a site game marker (any IgPropRoleProps prop: spawn points, control points, markers; or a 0.695
        /// script prop the game editor places: Score Node, Victory Node)?
        /// </summary>
        public static bool IsMarker(uint propId) => ScriptProps.ContainsKey(propId) || Roles().Any(r => r.Props.Contains(propId));

        /// <summary>Request type 2 (or leaving the world): the editor closes.</summary>
        private static void LoseAuthorship(Player session, bool tell = true)
        {
            bool was = false;
            lock (sync)
                foreach (Game g in gamesByClaim.Values)
                    was |= g.Editors.Remove(session);
            if (was && tell)
                SendRecipe(session, null, false);
        }

        /// <summary>PropRecipeRequest (sub 5): the editor's prop list, to a player who may edit the game.</summary>
        public static void PropRecipeRequest(Player player, ulong guid)
        {
            EnsureLoaded();
            Game game = EditableGame(player, InstancedGameSub.PropRecipeRequest, guid);
            if (game != null)
                SendRecipe(player, game, false);
        }

        /// <summary>StartRequest / EndRequest (subs 0x10 / 0x11): the editor's Enable and Disable.</summary>
        public static void Enable(Player player, ulong guid, bool enable)
        {
            EnsureLoaded();
            Game game = EditableGame(player, enable ? InstancedGameSub.StartRequest : InstancedGameSub.EndRequest, guid);
            if (game == null)
                return;
            SetEnabled(game, enable);
            log.Info($"{player.CharacterName} {(game.Disabled ? "disabled" : "enabled")} {Title(game)} on site {game.ClaimId}.");
        }

        /// <summary>The game an editor request names (0 = the site's game), or null (logged) when the player may not edit it.</summary>
        private static Game EditableGame(Player player, uint sub, ulong guid)
        {
            Game game = (guid != 0 ? GameByGuid(guid) : null) ?? GameAt(player);
            if (game == null || !Props.CanEdit(player, game.Guid))
            {
                log.Info($"{player.CharacterName}: game editor sub 0x{sub:X} for 0x{guid:X} refused.");
                return null;
            }
            return game;
        }

        /// <summary>PropRemove (sub 0xB): the editor's Remove of a placed prop.</summary>
        public static void PropRemove(Player player, ulong prop, ulong guid, uint ruleIndex, uint roleId)
        {
            EnsureLoaded();
            EditorProp(player, InstancedGameSub.PropRemove, prop, guid, ruleIndex, roleId, 0, 0);
        }

        /// <summary>PropRequest (sub 0xA): the editor's Add (scriptProp: the 0.695 ScriptPropId, 0 for role rows).</summary>
        public static void PropRequest(Player player, ulong guid, uint ruleIndex, uint roleId, uint team, uint scriptProp)
        {
            EnsureLoaded();
            EditorProp(player, InstancedGameSub.PropRequest, 0, guid, ruleIndex, roleId, team, scriptProp);
        }

        private static void EditorProp(Player session, uint sub, ulong prop, ulong guid, uint ruleIndex, uint roleId, uint team,
            uint scriptProp)
        {
            Game game = (guid != 0 ? GameByGuid(guid) : null) ?? GameAt(session);
            if (game != null && HandleScriptProp(session, game, sub, prop, scriptProp))
                return;
            Role role = Roles().FirstOrDefault(x => x.Id == roleId);
            if (game == null || role == null || !Props.CanEdit(session, game.Guid)
                || !RulesFor(game).RuleRows.Any(x => x.Index == ruleIndex && x.Type == role.RuleType))
            {
                log.Info($"{session.CharacterName}: game editor prop sub 0x{sub:X} (role {roleId}) refused.");
                return;
            }
            if (sub == InstancedGameSub.PropRemove)
            {
                Props.PlacedProp placed = Props.Find(prop);
                if (placed == null || !role.Props.Contains(placed.PropId) || placed.Zone != game.Zone
                    || Claims.ClaimAt(placed.Zone, new Vector3(placed.Spawn.Position.X, placed.Spawn.Position.Y, placed.Spawn.Position.Z)) != game.ClaimId)
                {
                    log.Info($"{session.CharacterName}: game editor remove of 0x{prop:X} refused.");
                    return;
                }
                Props.PickUp(session, prop, false);
                RefreshEditors(game, force: true);
                return;
            }
            int teams = Math.Max(1, RulesFor(game).TeamCount);
            uint propId = role.PerTeam && role.Props.Count >= teams && team >= 1 && team <= role.Props.Count
                ? role.Props[(int)team - 1] : role.Props.FirstOrDefault();
            if (propId == 0)
                return;
            var item = session.Inventory.Items.FirstOrDefault(i => Inventory.ItemDefinitionManager.Get(i.ItemDefinitionId)?.PropId == propId
                && i.Container != Inventory.Inventory.EquippedContainer);
            // Markers have no recipe (PropDefs PROP_RECIPE_ID 0): the editor's Add is how they're placed, free.
            Props.PlacedProp started = item != null
                ? Props.BeginPlacement(session, propId, item.ItemDefinitionId, item.Id)
                : Props.BeginPlacement(session, propId, free: true);
            if (started == null)
                Chat.System(session, "You can't place that right now (you need the item, or its materials and recipe).");
            log.Info($"{session.CharacterName} adds prop {propId} (role {role.Id}, team {team}) to {Title(game)}: {(started != null ? "placing" : "refused")}.");
        }

        /// <summary>The game editor's Go To: may this player teleport to that point (they edit a game, it's on its site)?</summary>
        public static bool MayGoTo(Player session, Vector3 to)
        {
            lock (sync)
                return gamesByClaim.Values.Any(g => g.Editors.Contains(session) && g.Zone == session.ZoneId
                    && Claims.ClaimAt(g.Zone, to) == g.ClaimId);
        }

        /// <summary>The setting that keeps a disabled game disabled across restarts (on the Game Table).</summary>
        private const string DisabledKey = "ig_game_disabled";

        /// <summary>
        /// Enables or disables hosting. A disabled game ends its round, sends its players out and can't be joined; the
        /// editors see the new state.
        /// </summary>
        private static void SetEnabled(Game game, bool enabled)
        {
            if (game.Disabled == !enabled)
            {
                RefreshEditors(game, force: true);
                return;
            }
            game.Disabled = !enabled;
            PropSettings.Set(game.Guid, DisabledKey, enabled ? 0 : 1);
            if (!enabled)
                foreach (Participant player in game.Players.ToList())
                    RemovePlayer(game, player, "the game was disabled");
            Claims.SendGameInfo(game.ClaimId);
            RefreshEditors(game, force: true);
        }

        #region game settings

        /// <summary>
        /// A rule set's general setting: IgGeneralSetting row (id, setting, rule set, default int / float / bool /
        /// string, player adjustable, min, max; 0.695 adds NAME_STRING_ID, DATA_TYPE, STEP_SIZE, CLIENT_REQUIREMENT_ID,
        /// SORT_ORDER) with its RefIgGeneralSettingsTypes code (InstancedGames_NumberOfTeams ...) and value type (1 int,
        /// 2 float, 3 bool, 4 string — 0.695: team names, victory messages). The client shows a row only when
        /// PLAYER_ADJUSTABLE (its definition table DAT_14535a748 (0.589; 0.695 DAT_145439cc8) +0x4d0 holds these rows;
        /// +0x14 = the flag) and, in
        /// 0.695, only when its client requirement holds (FUN_1434f39a0 → FUN_1432f58e0; RequirementExpressions 43-49:
        /// "Game has n or more team", "Game is (not) FFA"), as the type DATA_TYPE says (1 / 2 slider, 3 check box, 4 text).
        /// </summary>
        private record GeneralSetting(uint RowId, uint SettingId, uint Set, string Code, uint ValueType, string Default,
            bool Adjustable, int Min, int Max)
        {
            public uint NameId { get; init; }
            public int Sort { get; init; }
        }

        private static List<GeneralSetting> generalSettings;

        /// <summary>RefIgGeneralSettingsTypes 11 (bool): free-for-all players may fight each other (see SendConfiguration).</summary>
        private const string PvPAllowedCode = "InstancedGames_PvPAllowed";
        private const uint PvPAllowedSettingId = 11;

        /// <summary>
        /// A row of the client's RefIgGeneralSettingsTypes.txt (step S10, columns by header name): a general setting's
        /// value type (1 int, 2 float, 3 bool, 4 string) and code. Lenient: a missing or unreadable cell reads as 0 / "",
        /// as the positional reader before it read it.
        /// </summary>
        [ClientTable("RefIgGeneralSettingsTypes.txt", Lenient = true)]
        private sealed class GeneralSettingTypeRow
        {
            public uint Id { get; set; }
            public uint ValueTypeId { get; set; }
            public string CodeString { get; set; } = "";
        }

        /// <summary>
        /// A row of the client's IgGeneralSetting.txt (step S10, columns by header name). Lenient: a missing or
        /// unreadable cell reads as 0 / "", as the positional reader before it read it. The float default stays text (it
        /// is sent as written). NAME_STRING_ID and SORT_ORDER are 0.695 columns (optional: an older table reads 0).
        /// </summary>
        [ClientTable("IgGeneralSetting.txt", Lenient = true)]
        private sealed class GeneralSettingRow
        {
            public uint Id { get; set; }
            public uint GeneralSettingId { get; set; }
            public uint RuleSetId { get; set; }
            public int DefaultValueInt { get; set; }
            public string DefaultValueFloat { get; set; } = "";
            public int DefaultValueBool { get; set; }
            public string DefaultValueString { get; set; } = "";
            public int PlayerAdjustable { get; set; }
            public int MinNumeric { get; set; }
            public int MaxNumeric { get; set; }
            [ClientColumn("NAME_STRING_ID", Optional = true)]
            public uint NameStringId { get; set; }
            [ClientColumn("SORT_ORDER", Optional = true)]
            public int SortOrder { get; set; }
        }

        private static List<GeneralSetting> GeneralSettings()
        {
            if (generalSettings != null)
                return generalSettings;
            var types = GameDataTables.Rows<GeneralSettingTypeRow>().ToDictionary(r => r.Id, r => (Type: r.ValueTypeId, Code: r.CodeString));
            generalSettings = GameDataTables.Rows<GeneralSettingRow>()
                .Where(r => types.ContainsKey(r.GeneralSettingId))
                .Select(r =>
                {
                    var t = types[r.GeneralSettingId];
                    // DEFAULT_VALUE_INT, _FLOAT, _BOOL, _STRING (0.695 team names "Team 1", victory messages "Team 1
                    // Wins": B1 — a 0.589-style reader sent "0" for them).
                    string def = t.Type switch
                    {
                        3 => r.DefaultValueBool != 0 ? "True" : "False",
                        2 => r.DefaultValueFloat,
                        4 => r.DefaultValueString,
                        _ => r.DefaultValueInt.ToString()
                    };
                    return new GeneralSetting(r.Id, r.GeneralSettingId, r.RuleSetId, t.Code, t.Type, def, r.PlayerAdjustable != 0,
                        r.MinNumeric, r.MaxNumeric)
                    {
                        NameId = r.NameStringId,
                        Sort = r.SortOrder
                    };
                }).ToList();
            return generalSettings;
        }

        private static string GeneralKey(uint settingId) => $"ig_general_{settingId}";

        /// <summary>
        /// A general setting's value on this table (saved in the editor, else the rule set's default). Numbers and
        /// bools are prop settings; strings (type 4) are packed into prop settings too (<see cref="LoadText"/>).
        /// </summary>
        private static string GeneralValue(Game game, GeneralSetting setting)
        {
            if (setting.ValueType == 4)
                return LoadText(game.Guid, GeneralKey(setting.SettingId)) ?? setting.Default;
            if (!PropSettings.TryGetSaved(game.Guid, GeneralKey(setting.SettingId), out float v))
                return setting.Default;
            return setting.ValueType == 3 ? (v != 0 ? "True" : "False")
                : setting.ValueType == 2 ? v.ToString(System.Globalization.CultureInfo.InvariantCulture) : ((int)v).ToString();
        }

        private static bool IsTrue(string text) => text.Length > 0 && "1tT".Contains(text[0]);

        /// <summary>A general setting of the game's rule set as an int (bools 1 / 0), or the fallback.</summary>
        private static int General(Game game, Rules set, uint settingId, int fallback)
        {
            GeneralSetting setting = GeneralSettings().FirstOrDefault(g => g.Set == set.Id && g.SettingId == settingId);
            if (setting == null)
                return fallback;
            string text = GeneralValue(game, setting);
            return setting.ValueType == 3 ? (IsTrue(text) ? 1 : 0) : int.TryParse(text, out int i) ? i : fallback;
        }

        private record RuleParameter(uint Id, uint ParamType, uint NameId, string Min, string Max, string Default);

        private static Dictionary<uint, List<RuleParameter>> ruleTypeParameters;

        /// <summary>The rule parameters of a rule type in the editor's order (index = position by row id).</summary>
        private static List<RuleParameter> RuleTypeParameters(uint ruleType)
        {
            ruleTypeParameters ??= GameDataTables.Rows<RuleTypeParameterRow>()
                .Select(r => (Type: r.RuleTypeId, Parameter: new RuleParameter(r.Id, r.ParamTypeId, r.NameId, r.MinValue, r.MaxValue, r.DefaultValue)))
                .GroupBy(r => r.Type)
                .ToDictionary(g => g.Key, g => g.Select(r => r.Parameter).OrderBy(p => p.Id).ToList());
            return ruleTypeParameters.TryGetValue(ruleType, out var list) ? list : new List<RuleParameter>();
        }

        private static bool TryNumber(string text, out float value)
            => float.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out value);

        /// <summary>
        /// GetConfigurationResponse (sub 0xE; reader FUN_1434dbb20, handler FUN_1434e98d0; trace/0695/packets-695.md §B7):
        /// {current block, defaults block, u32 n × trigger}. Block: LocalizedString name (the window title and the
        /// editor's "Game Name" row), LocalizedString, settings map {u32 n; u32 <see cref="SettingKeyHash"/> of the code;
        /// value {u32 IgGeneralSetting id, string code, string, string value, u32, u32}}, then a string list (the two
        /// trailing u32s and the list are unnamed, L32: 0 / empty). Trigger (one per active rule, its check box ticked
        /// even without parameters): {u64 trigger (= the IgRules row), definitions {u32 m; m × {u32 param type (1 int,
        /// 2 float, 4 checkbox, 5 int), string name, u32 name text id, string, string min, string max}}, values {u32 m;
        /// m × {string value, u32 rule type, u32 index}} (the client hides rule types 8 / 9 index 1 and type 11 index
        /// 3 / 4), u32 rule type, u64 trigger}.
        /// </summary>
        /// <remarks>
        /// B1: the client finds every setting by the key hash — IsGameFFA, NumberOfTeams, AllowSwitch, TeamName&lt;n&gt;,
        /// AllowPlayersTeam&lt;n&gt;, VictoryMessageTeam&lt;n&gt; — and builds the General Settings rows from exactly the
        /// entries received (FUN_1434f39a0, which takes the slider ranges from its own IgGeneralSetting rows: MIN_NUMERIC /
        /// MAX_NUMERIC / STEP_SIZE). Proven 2026-10-16: the per-trigger reader FUN_1434d8660 stores the trailing u32 / u64
        /// at TriggerData +0x30 / +0x38; the handler indexes its rule table (manager +0x3d0) by the u32, from which
        /// FUN_1434f4460 ticks the "Game Type Settings" check box of that IgRuleTypes id and shows its parameters (looking
        /// the trigger up by the u64), and AddOrRemoveRule sends both back. Sending 0 / 0 (as before) left every rule
        /// unticked and its parameters hidden. (0.589, sub 0xD, reader FUN_14342b760: settings keyed by the code string,
        /// one trailing u32, no string list, separate definitions and values maps for the rules with parameters only, and
        /// the defaults block's Min / Max Players as the sliders' range.)
        /// </remarks>
        private static void SendConfiguration(Player session, Game game)
        {
            var response = new InstancedGameGetConfigurationResponse();
            var settings = GeneralSettings().Where(g => g.Set == game.Rules.Id).OrderBy(g => g.SettingId).ToList();
            // The free-for-all PvP rule sets carry no InstancedGames_PvPAllowed row (IgGeneralSetting row 62 has setting
            // 11 "PvP Allowed" 573081 only for the Adventure, 8, default 0), yet the 0.695 client makes team-0 players
            // hostile to each other only when that setting reads "1" (FUN_142ea9630 → FUN_1434ec610 on the settings map
            // this response fills). So it is added, on, for the sets with IgRuleSets HAS_FFA_TEAM_BY_DEFAULT = 1: 2
            // Deathmatch and 7 FFA Zone Control — not 5 All Scoring, whose column is 0 (agent-leads-sweep.md L97) [P
            // table; I that live sent the setting rather than forcing PvP another way].
            if (game.Rules.HasFfaTeam && settings.All(g => g.Code != PvPAllowedCode))
                settings.Add(new GeneralSetting(0, PvPAllowedSettingId, game.Rules.Id, PvPAllowedCode, 3, "1", false, 0, 1));
            InstancedGameConfiguration Block(bool current) => new()
            {
                // Name: the "Game Name" text row of the 0.695 editor (FUN_1434f39a0 reads the block's LocalizedString).
                NameId = game.Rules.NameId,
                Name = current ? NameOf(game) : "",
                Unknown8 = 0,
                UnknownString = "",
                Settings = settings.Select(g => new InstancedGameSetting
                {
                    KeyHash = SettingKeyHash(g.Code), RowId = g.RowId, Code = g.Code, UnknownString = "",
                    Value = current ? GeneralValue(game, g) : g.Default, Unknown1 = 0, Unknown2 = 0
                }).ToList()
                // The string list stays empty.
            };
            response.Current = Block(true);
            response.Defaults = Block(false);
            Rules current = RulesFor(game);
            // Every active rule is a trigger (its check box is ticked even without parameters).
            var rows = current.RuleRows.ToList();
            List<InstancedGameParameterDefinition> Definitions(uint type)
                => RuleTypeParameters(type).Select(p => new InstancedGameParameterDefinition
                {
                    ParamType = p.ParamType, UnknownString1 = "", NameId = p.NameId, UnknownString2 = "", Min = p.Min, Max = p.Max
                }).ToList();
            List<InstancedGameParameterValue> Values(uint type)
            {
                List<RuleParameter> parameters = RuleTypeParameters(type);
                var values = new List<InstancedGameParameterValue>();
                for (int i = 0; i < parameters.Count; i++)
                {
                    RuleParameter p = parameters[i];
                    int v = current.Values.TryGetValue(p.Id, out int saved) ? saved
                        : p.ParamType == 4 ? (IsTrue(p.Default) ? 1 : 0) : int.TryParse(p.Default, out int d) ? d : 0;
                    values.Add(new InstancedGameParameterValue
                    {
                        Value = p.ParamType == 4 ? (v != 0 ? "True" : "False") : v.ToString(), RuleType = type, Index = (uint)i
                    });
                }
                return values;
            }
            foreach ((uint index, uint type) in rows)
                response.Triggers.Add(new InstancedGameTrigger
                {
                    Key = index,
                    Definitions = Definitions(type),
                    Values = Values(type),
                    RuleType = type,                    // TriggerData +0x30: the IgRuleTypes id (rule table key)
                    Trigger = index                     // TriggerData +0x38: the trigger, = the map key
                });
            session.Send(response);
        }

        /// <summary>
        /// The 0.695 client's key for a Game Table setting (FUN_143c1c060 / FUN_142dc6b80 look settings up by it): a
        /// one-at-a-time hash of the code string with signed characters and arithmetic shifts.
        /// </summary>
        public static uint SettingKeyHash(string code)
        {
            uint h = 0;
            foreach (byte b in System.Text.Encoding.ASCII.GetBytes(code))
            {
                h = (uint)((sbyte)b + (int)h) * 0x401;
                h ^= (uint)((int)h >> 6);
            }
            h *= 9;
            return (uint)(((int)h >> 11) ^ (int)h) * 0x8001;
        }

        /// <summary>
        /// SetConfigurationRequest (sub 0xF, 0.589 0xE; Lua InstancedGame.ApplyGameSettings / ResetGameSettings →
        /// 0.589 FUN_143431540, 0.695 FUN_1434e1f30; writer 0.589 FUN_143426d60, 0.695 FUN_1434d6620): u64 game,
        /// LocalizedString name, LocalizedString, settings map, string list, trigger map (as in GetConfigurationResponse;
        /// the client adds the hidden arguments itself), u8 reset (packet +0x160). Saves the adjustable general settings and
        /// the rule parameters on the table, clamped to their ranges; outside a round they apply at once, else from the
        /// next round.
        /// </summary>
        /// <remarks>
        /// B2 (0.695): Apply sends back whatever settings and triggers the client holds (the block it received, edited
        /// in place by UpdateValueFloat / UpdateValueString, and every trigger) — not the ten fixed names of 0.589 — so
        /// each entry is matched by its key hash. Reset (FUN_1434e1f30 with its flag set) sends an empty packet with the
        /// trailing u8 = 1: the table goes back to its rule set's defaults (<see cref="ResetSettings"/>).
        /// </remarks>
        /// <summary>SetConfigurationRequest (sub 0xF): the settings window's Apply, or its Reset.</summary>
        public static void SetConfiguration(Player session, InstancedGameSetConfigurationRequest request)
        {
            EnsureLoaded();
            ulong guid = request.Game;
            Game game = (guid != 0 ? GameByGuid(guid) : null) ?? GameAt(session);
            if (game == null || !Props.CanEdit(session, game.Guid))
            {
                log.Info($"{session.CharacterName}: game settings for 0x{guid:X} refused.");
                return;
            }
            if (RefuseWhileRunning(session, game))
                return;
            string name = request.Configuration.Name;
            var settings = GeneralSettings().Where(g => g.Set == game.Rules.Id).ToList();
            int changed = 0;
            foreach (InstancedGameSetting setting in request.Configuration.Settings)
            {
                // 0.695 (writer FUN_1434d6620 → FUN_1434d5d60): a u32 hashed key (0.589: the code string); the value's code
                // string names it too.
                uint hash = setting.KeyHash;
                string code = setting.Code;
                string value = setting.Value;
                GeneralSetting g = settings.FirstOrDefault(s => SettingKeyHash(s.Code) == hash) ?? settings.FirstOrDefault(s => s.Code == code);
                if (g == null || !g.Adjustable)
                    continue;
                if (g.ValueType == 4)
                {
                    SaveText(game.Guid, GeneralKey(g.SettingId), CleanText(value));
                    changed++;
                    continue;
                }
                float v;
                if (g.ValueType == 3)
                    v = IsTrue(value) ? 1 : 0;
                else if (!TryNumber(value, out v))
                    continue;
                if (g.ValueType != 3 && g.Max > g.Min)
                    v = Math.Clamp(v, g.Min, g.Max);
                if (g.SettingId is 2 or 3)
                    v = Math.Clamp(v, 1, 64);
                PropSettings.Set(game.Guid, GeneralKey(g.SettingId), v);
                changed++;
            }
            List<(uint Index, uint Type)> active = RulesFor(game).RuleRows;
            foreach (InstancedGameTrigger sent in request.Triggers)
            {
                ulong trigger = sent.Key;
                (uint Index, uint Type) rule = active.FirstOrDefault(x => x.Index == trigger);
                List<RuleParameter> parameters = rule.Type != 0 ? RuleTypeParameters(rule.Type) : new List<RuleParameter>();
                foreach (InstancedGameParameterValue parameter in sent.Values)
                {
                    string value = parameter.Value;
                    uint type = parameter.RuleType;
                    uint index = parameter.Index;
                    if (type != rule.Type || index >= parameters.Count)
                        continue;
                    RuleParameter p = parameters[(int)index];
                    float v;
                    if (p.ParamType == 4)
                        v = IsTrue(value) ? 1 : 0;
                    else if (!TryNumber(value, out v))
                        continue;
                    else if (TryNumber(p.Min, out float min) && TryNumber(p.Max, out float max) && max >= min)
                        v = Math.Clamp(v, min, max);
                    PropSettings.Set(game.Guid, ParameterKey(p.Id), (int)v);
                    changed++;
                }
            }
            bool reset = request.Reset;
            if (reset)
            {
                ResetSettings(game);
                log.Info($"{session.CharacterName} reset the settings of {Title(game)} on site {game.ClaimId}.");
            }
            else
            {
                // The "Game Name" row (the block's name string): saved when it differs from what the game shows.
                if (CleanText(name) is string clean && clean != NameOf(game))
                {
                    SaveText(game.Guid, GameNameKey, clean);
                    changed++;
                }
                log.Info($"{session.CharacterName} applied {changed} setting(s) to {Title(game)} on site {game.ClaimId}.");
            }
            SettingsChanged(game);
        }

        #endregion

        /// <summary>Re-sends the recipe to the game's editors when it changed (props placed / removed) or when forced.</summary>
        private static void RefreshEditors(Game game, bool force = false)
        {
            List<Player> editors;
            lock (sync)
                editors = game.Editors.Where(e => e.RezoneTarget == null).ToList();
            if (editors.Count == 0)
                return;
            if (!force && Signature(Recipe(game, out _), game) == game.EditorRecipe)
                return;
            foreach (Player editor in editors)
                SendRecipe(editor, game, false);
        }
    }
}
