namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// The dev-command golden (Golden/DevCommands/README.md): what every dev command does, recorded on the unchanged
    /// server so the rework's split of <c>DevCommands.Run</c> into command groups (docs/refactor-plan.md, "Partial files
    /// and the size guard") can prove that no command changed.
    ///
    /// <para>Every case label of the command switch (the usage table, <see cref="DevCommands.Usages"/>, which
    /// <see cref="DevCommandUsageTests"/> keeps equal to the labels) is run as (a) its bare name and (b) one or two
    /// lines with representative arguments taken from its usage line (<see cref="Arguments"/>), each in a fresh scene
    /// (<see cref="DevCommandRecorder"/>: an admin who runs it and a second player in range). The golden records the
    /// replies, the dev commands' own log lines, the exceptions, both clients' packets and closed connections. One file
    /// per command: <c>Golden/DevCommands/&lt;command&gt;.txt</c>.</para>
    ///
    /// <para><b>Left out</b> (<see cref="Skipped"/>): lines that touch something the test world cannot stand in for: files
    /// on the disk (reports written next to the server, the client's game data, contest and portrait folders),
    /// background work that writes the world's files, and work on other threads whose answer comes back at their own
    /// time (the pathing worker, the follow digest's task). Each entry names its reason.</para>
    ///
    /// <para><b>Recording</b> (Golden/README.md): <c>GOLDEN_RECORD=1 TEST_FILTER=DevCommandGolden
    /// tools/refactor/buildq.sh test</c> on a commit without product changes, then a normal run and a
    /// <c>TEST_ORDER=reverse</c> run must pass with the same files.</para>
    /// </summary>
    public sealed class DevCommandGoldenTests : IDisposable
    {
        /// <summary>Leave the process as production code expects it (system clock, unseeded random numbers).</summary>
        public void Dispose() => FakeWorld.Reset();

        /// <summary>The theory rows: one per command of the usage table, in ordinal order.</summary>
        public static IEnumerable<object[]> Commands
            => DevCommands.Usages.Keys.OrderBy(k => k, StringComparer.Ordinal).Select(k => new object[] { k });

        /// <summary>
        /// The lines (b) per command: one or two with representative arguments for its usage line. A command whose usage
        /// takes no arguments has no entry (only its bare name runs). Hex guids such as <c>1A</c> name nothing in the
        /// test world: the commands' "not found" paths.
        /// </summary>
        internal static readonly Dictionary<string, string[]> Arguments = new(StringComparer.Ordinal)
        {
            // Character
            ["hurt"] = new[] { "hurt 50" },
            ["reviveby"] = new[] { "reviveby DevBravo" },
            ["god"] = new[] { "god off" },
            ["respawn"] = new[] { "respawn 10" },
            ["setres"] = new[] { "setres 19 2 50" },
            ["charstats"] = new[] { "charstats off", "charstats on" },
            ["achreset"] = new[] { "achreset 1" },
            ["objective"] = new[] { "objective 1 2" },
            ["clearunlocks"] = new[] { "clearunlocks 33 34" },
            ["fte"] = new[] { "fte 1", "fte clear" },
            ["anim"] = new[] { "anim 1", "anim 1 2 3" },
            ["emotelead"] = new[] { "emotelead 250" },
            ["movementeffects"] = new[] { "movementeffects off", "movementeffects on" },
            ["safeeject"] = new[] { "safeeject clear", "safeeject on" },
            ["weartint"] = new[] { "weartint Red" },
            ["grief"] = new[] { "grief level 2", "grief show" },
            ["cancelbuff"] = new[] { "cancelbuff Sprint" },
            // Items
            ["give"] = new[] { "give 3253 2" },
            ["giveoverflow"] = new[] { "giveoverflow 3253 2", "giveoverflow 3253 2 5" },
            ["take"] = new[] { "take 3253 1", "take 3253" },
            ["coins"] = new[] { "coins +10", "coins =5" },
            ["finditem"] = new[] { "finditem Pick", "finditem #3253" },
            ["iteminfo"] = new[] { "iteminfo 3253 1" },
            ["wield"] = new[] { "wield 3253" },
            ["unwield"] = new[] { "unwield 2" },
            ["itemstats"] = new[] { "itemstats on" },
            ["lootbag"] = new[] { "lootbag 3253 2" },
            ["lootfree"] = new[] { "lootfree 3253" },
            ["activate"] = new[] { "activate 3253" },
            ["use"] = new[] { "use 3253" },
            ["setwear"] = new[] { "setwear 3253 100" },
            ["durabilityof"] = new[] { "durabilityof 3253" },
            ["autoresupply"] = new[] { "autoresupply 3253 on", "autoresupply 3253" },
            ["abilities"] = new[] { "abilities 3253" },
            ["vault"] = new[] { "vault a" },
            ["chestput"] = new[] { "chestput 3253 1" },
            ["craft"] = new[] { "craft 1 1" },
            ["station"] = new[] { "station 1" },
            // Travel
            ["tp"] = new[] { "tp 10 20 34", "tp 10 20 34 nosnap" },
            ["tpo"] = new[] { "tpo 1 0 1" },
            ["tpz"] = new[] { "tpz 10 20 34" },
            ["tpto"] = new[] { "tpto DevBravo" },
            ["drop"] = new[] { "drop 5" },
            ["cave"] = new[] { "cave 5" },
            ["cavetrip"] = new[] { "cavetrip crystal", "cavetrip adventure 2 5" },
            ["outpost"] = new[] { "outpost 0" },
            ["landscape"] = new[] { "landscape 5" },
            ["terminal"] = new[] { "terminal hub", "terminal c0 1" },
            ["graveyard"] = new[] { "graveyard go cavern" },
            ["tree"] = new[] { "tree 1 1 plant" },
            ["chest"] = new[] { "chest go", "chest open" },
            // Building
            ["sitename"] = new[] { "sitename Golden" },
            ["expiresites"] = new[] { "expiresites all", "expiresites 5" },
            ["grantaccess"] = new[] { "grantaccess DevBravo 11F" },
            ["sitemusic"] = new[] { "sitemusic 1" },
            ["paletteslot"] = new[] { "paletteslot 1 2 3" },
            ["prop"] = new[] { "prop 1", "prop 1 1 0 1" },
            ["giveprop"] = new[] { "giveprop 1" },
            ["propremove"] = new[] { "propremove 26" },
            ["propdelete"] = new[] { "propdelete 26" },
            ["proptint"] = new[] { "proptint 26 Red" },
            ["propmenu"] = new[] { "propmenu near", "propmenu 1A" },
            ["propenable"] = new[] { "propenable 1A 0" },
            ["propmove"] = new[] { "propmove 1A 1 0 1" },
            ["propname"] = new[] { "propname 1A Golden" },
            ["proptext"] = new[] { "proptext 1A Hello" },
            ["propread"] = new[] { "propread 1A" },
            ["propshowtext"] = new[] { "propshowtext 1A 1 5" },
            ["propset"] = new[] { "propset 1A key 1.5" },
            ["propcost"] = new[] { "propcost 1" },
            ["beginprop"] = new[] { "beginprop 1", "beginprop #3253" },
            ["placeat"] = new[] { "placeat here 90", "placeat 1 2 3" },
            ["propstream"] = new[] { "propstream 50", "propstream off" },
            ["copyhere"] = new[] { "copyhere 10" },
            ["pasteat"] = new[] { "pasteat 1 0 1" },
            ["offgridpaste"] = new[] { "offgridpaste 45 1" },
            ["placedesign"] = new[] { "placedesign 1" },
            ["exportdesign"] = new[] { "exportdesign 1" },
            ["designoffer"] = new[] { "designoffer 1A" },
            ["psinstances"] = new[] { "psinstances clear" },
            ["pioneerslab"] = new[] { "pioneerslab again force" },
            ["launch"] = new[] { "launch 1A" },
            // Terrain
            ["carve"] = new[] { "carve 1 1 20", "carve 1 1 20 2" },
            ["carvefwd"] = new[] { "carvefwd 2 0 20" },
            ["dig"] = new[] { "dig 1 -1 0" },
            ["vertexonly"] = new[] { "vertexonly on" },
            ["cellstats"] = new[] { "cellstats 1 2 3" },
            ["clearcell"] = new[] { "clearcell 1A" },
            ["regendelay"] = new[] { "regendelay 60" },
            ["nearvein"] = new[] { "nearvein go" },
            ["veins"] = new[] { "veins 10", "veins 0" },
            ["wall"] = new[] { "wall 1 1 2 2 x", "wall 1 1 2 2 z 1 79" },
            ["ownblock"] = new[] { "ownblock 79 2" },
            ["cavecheck"] = new[] { "cavecheck 5" },
            // World
            ["timeofday"] = new[] { "timeofday 12.5" },
            ["treepools"] = new[] { "treepools fell 2", "treepools now" },
            ["treefall"] = new[] { "treefall 1 2 3 4 5 6 1 2 3 4" },
            ["treestream"] = new[] { "treestream 128" },
            ["outpostwake"] = new[] { "outpostwake 0" },
            ["outpostuse"] = new[] { "outpostuse 0 chest", "outpostuse 0 crystal" },
            ["eventexpire"] = new[] { "eventexpire confirm" },
            ["barrenrecipes"] = new[] { "barrenrecipes drop" },
            ["pinata"] = new[] { "pinata 21", "pinata 21 3 1 2 3 -2" },
            ["fxat"] = new[] { "fxat 1", "fxat 1 3 100" },
            ["composite"] = new[] { "composite 1" },
            // Social
            ["sysmail"] = new[] { "sysmail Hello" },
            ["ratevote"] = new[] { "ratevote 5" },
            // Commerce
            ["pstake"] = new[] { "pstake 5" },
            ["psfee"] = new[] { "psfee 30" },
            ["storespent"] = new[] { "storespent 100" },
            ["psreview"] = new[] { "psreview 5 approve" },
            ["studiotake"] = new[] { "studiotake 5" },
            ["vendoropen"] = new[] { "vendoropen 1A" },
            ["contestenter"] = new[] { "contestenter Golden" },
            ["portraitcrc"] = new[] { "portraitcrc 1A" },
            // Combat
            ["fire"] = new[] { "fire power" },
            ["projectile"] = new[] { "projectile 1 10 5", "projectile 1 10 0 r" },
            ["hitnear"] = new[] { "hitnear 20" },
            ["struck"] = new[] { "struck 10 2" },
            ["slay"] = new[] { "slay 10" },
            ["clearcreatures"] = new[] { "clearcreatures 10" },
            ["creature"] = new[] { "creature runt", "creature runt 1 2" },
            ["kobold"] = new[] { "kobold 1 2" },
            ["npc"] = new[] { "npc 1234", "npc 1234 1 2" },
            ["attackinfo"] = new[] { "attackinfo 760 816" },
            ["weaponattack"] = new[] { "weaponattack basic 2", "weaponattack special" },
            ["status"] = new[] { "status Eruption 5", "status Nonsense" },
            ["meleetargeters"] = new[] { "meleetargeters off" },
            ["blockvisible"] = new[] { "blockvisible off" },
            ["sitepathing"] = new[] { "sitepathing off" },
            ["creatureweapon"] = new[] { "creatureweapon near Wield_Sword.adr Red", "creatureweapon 1A off" },
            ["casterinfo"] = new[] { "casterinfo 1" },
            // Games
            ["game"] = new[] { "game rules" },
            ["gameedit"] = new[] { "gameedit off" },
            ["gametp"] = new[] { "gametp off" },
            ["finderwaiting"] = new[] { "finderwaiting 1A", "finderwaiting off" },
            ["gamescore"] = new[] { "gamescore 5" },
            ["storyfire"] = new[] { "storyfire 1A 2" },
            ["storyfaction"] = new[] { "storyfaction 1A 2" },
            ["storyweapons"] = new[] { "storyweapons 1A 1" },
            ["storylink"] = new[] { "storylink 1A 1 2B 3" },
            ["storyclick"] = new[] { "storyclick 1A" },
            ["npctext"] = new[] { "npctext 1 Hello" },
            ["playmode"] = new[] { "playmode off" },
            // Server
            ["shutdown"] = new[] { "shutdown 60 Golden", "shutdown cancel" },
            ["broadcast"] = new[] { "broadcast Hello", "broadcast from DevBravo Hi" },
            ["kick"] = new[] { "@DevBravo kick 30 Golden", "@DevBravo kick cancel" },
            ["maxplayers"] = new[] { "maxplayers 5", "maxplayers full" },
            ["landscapecap"] = new[] { "landscapecap 5", "landscapecap text 12" },
            ["friendtpcooldown"] = new[] { "friendtpcooldown 60" },
            // Debug
            ["send"] = new[] { "send 9A 00 05" },
            ["testcell"] = new[] { "testcell 0 1 2 3", "testcell 0 1 2 3 20000 30000 9" },
            ["livecell"] = new[] { "livecell 0 1 2 3" },
            ["blockdmg"] = new[] { "blockdmg 0 1 2 3 0 2 50" },
            ["blockcell"] = new[] { "blockcell 0 1 2 3 0 0 0 1 1 1" },
            ["digmode"] = new[] { "digmode 5" },
            ["rimmode"] = new[] { "rimmode 1" },
            ["ringscale"] = new[] { "ringscale 1.5" },
            ["lua"] = new[] { "lua Ui.DoCommand 1 2 3" },
            ["luacode"] = new[] { "luacode print('golden')" },
            ["luas"] = new[] { "luas Ui.DoCommand golden" },
            ["sysmsg"] = new[] { "sysmsg id 1 name=x", "sysmsg chan7 Hello" },
            ["uievent"] = new[] { "uievent 1" },
            ["cellcompare"] = new[] { "cellcompare on" },
            ["observed"] = new[] { "observed 1 2" },
            ["propslide"] = new[] { "propslide 1A 1 0 1 2" },
            ["harvestfail"] = new[] { "harvestfail 1 2" },
            ["isair"] = new[] { "isair 0" },
            ["caveair"] = new[] { "caveair 1 2 3" },
            ["stampdry"] = new[] { "stampdry 0" },
            ["durability"] = new[] { "durability 3253 1" },
            ["weaponkeywords"] = new[] { "weaponkeywords off" },
            ["pinatafor"] = new[] { "pinatafor 3253 1" },
            ["spirefull"] = new[] { "spirefull off" },
            ["gamelabels"] = new[] { "gamelabels off" },
            ["npcmode"] = new[] { "npcmode 1" },
            ["guildpacket"] = new[] { "guildpacket 1 00" },
            ["mailpacket"] = new[] { "mailpacket 1 00000000" },
            ["itemslot"] = new[] { "itemslot 2 Pick" },
            ["slotitems"] = new[] { "slotitems 2" },
            ["loot"] = new[] { "loot list" },
            ["content"] = new[] { "content list" },
        };

        /// <summary>
        /// Lines left out of the golden, with the reason: what they would touch that the test world cannot stand in for.
        /// The key is the whole line as <see cref="LinesOf"/> makes it.
        /// </summary>
        internal static readonly Dictionary<string, string> Skipped = new(StringComparer.Ordinal)
        {
            ["combatgear"] = "writes CombatGear.txt next to the server program",
            ["itemaudit"] = "writes ItemAudit.txt next to the server program",
            ["contests"] = "creates the Contests folder and contests.json next to the server program",
            ["contestphase 1 voting"] = "creates and rewrites the Contests folder's contests.json next to the server program",
            ["portraittest 1 Portrait 1"] = "reads the exported icon from the client's game data and writes the Portraits folder",
            ["matname 1"] = "reads VoxelMaterials.txt from the client's game data folder",
            ["outpostrotate"] = "queues an outpost rotation in the background, which writes terrain edits and the outpost marker",
            ["outpostrotate here 1"] = "queues an outpost rotation in the background, which writes terrain edits and the outpost marker",
            ["cavelands 5"] = "queues that landscape's outpost placement in the background (terrain edits and marker files)",
            ["pathing"] = "asks the pathing worker thread for tiles: what it reports depends on that thread's timing and on the tiles earlier tests left in its cache",
            ["pathing off"] = "asks the pathing worker thread for tiles: what it reports depends on that thread's timing and on the tiles earlier tests left in its cache",
            ["followdigest"] = "runs the digest on a thread-pool task; when its result reaches the test thread depends on that task's timing",
            ["followdigest dry 24"] = "runs the digest on a thread-pool task; when its result reaches the test thread depends on that task's timing",
            ["pathquery 1 0 1"] = "a path query on the pathing worker thread, answered when that thread gets to it",
        };

        /// <summary>
        /// The lines of a command's golden: (a) its bare name, then (b) its <see cref="Arguments"/> (plus the lines of
        /// <see cref="Skipped"/> that start with it, so a skipped line is still listed in the golden's header).
        /// </summary>
        internal static List<string> LinesOf(string command)
        {
            var lines = new List<string> { command };
            lines.AddRange(Arguments.GetValueOrDefault(command) ?? Array.Empty<string>());
            lines.AddRange(Skipped.Keys.Where(k => k != command && k.Split(' ')[0] == command).OrderBy(k => k, StringComparer.Ordinal));
            return lines;
        }

        [Theory]
        [MemberData(nameof(Commands))]
        public void Command_MatchesTheGolden(string command)
        {
            // FakeWorld's static set-up (message table, item guid start, empty game-table seams, SendItemStats off) runs
            // before anything is pinned, so the first line of a filtered run sees what every later line sees.
            FakeWorld.EnsureMessageTable();
            var text = new StringBuilder();
            SweepEnvironment.Pinned(() => DevCommandRecorder.Watching(() =>
            {
                foreach (string line in LinesOf(command))
                {
                    if (Skipped.TryGetValue(line, out string reason))
                    {
                        text.Append($"> {line}: skipped ({reason})\n");
                        continue;
                    }
                    foreach (string recorded in DevCommandRecorder.Run(line))
                        text.Append(recorded).Append('\n');
                }
            }));
            Golden.MatchText($"DevCommands/{command}", text.ToString(),
                $"Dev command {command} (usage: {DevCommands.UsageOf(command)}): per line '> line: replies, A <packets to the admin> "
                + "B <packets to the other player> | thrown | other log levels | closed', then replies, the dev commands' log lines "
                + "and the packets (DevCommandGoldenTests).");
        }

        /// <summary>
        /// The table is complete: every command whose usage line takes arguments has lines with arguments (or a skipped
        /// line), and every entry of <see cref="Arguments"/> and <see cref="Skipped"/> names a command of the table.
        /// </summary>
        [Fact]
        public void EveryCommandWithArguments_HasRepresentativeLines()
        {
            var problems = new List<string>();
            foreach ((string command, string usage) in DevCommands.Usages)
            {
                bool takesArguments = usage.Split(' ').Any(t => t != command && !t.StartsWith('@'));
                bool covered = Arguments.ContainsKey(command) || Skipped.Keys.Any(k => k != command && k.Split(' ')[0] == command);
                if (takesArguments && !covered)
                    problems.Add($"{command}: usage \"{usage}\" has no lines with arguments");
            }
            problems.AddRange(Arguments.Keys.Concat(Skipped.Keys.Select(k => k.Split(' ')[0]))
                .Where(c => !DevCommands.Usages.ContainsKey(c)).Distinct().Select(c => $"{c}: not a command"));
            problems.AddRange(Arguments.SelectMany(a => a.Value.Where(l => !l.Split(' ').Contains(a.Key)).Select(l => $"{a.Key}: line \"{l}\" does not run it")));
            Assert.Empty(problems);
        }
    }
}
