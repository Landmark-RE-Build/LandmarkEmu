// DevCommands.Games.cs: part of the partial class DevCommands (main file: DevCommands.cs).
//
// The dev commands of the Games group (the wiki's Games commands page, tools/wiki_reference.py). Site games and story
// tools: describing, joining, editing, starting and ending games, spawn teleports, the Game Finder, scores, control
// points, story props, links, factions, weapons, clicks, creature text and Play Mode.

namespace LandmarkEmulator.WorldServer.Game.Operations
{
    public static partial class DevCommands
    {
        /// <summary>
        /// Runs the line's command if it is one of the Games group (<see cref="RunGroups"/>): each case runs it for
        /// <paramref name="targets"/>. <see cref="Outcome.NotMine"/> when the command is not one of this group's.
        /// </summary>
        private static Outcome RunGames(string raw, string line, string[] parts, List<Player> everyone,
            List<Player> targets, Source commandSource, List<string> replies)
        {
            switch (parts[0])
            {
                case "game":
                    // game: the site game here (or the player's) and its players; "game rules": the rule sets.
                    foreach (Player session in targets)
                    {
                        string text = parts.Length > 1 && parts[1] == "rules" ? InstancedGames.DescribeRules() : InstancedGames.Describe(session);
                        Chat.System(session, text);
                        log.Info($"game ({session.CharacterName}): {text}");
                    }
                    break;
                case "gamejoin":
                    foreach (Player session in targets)
                        InstancedGames.Join(session);
                    break;
                case "gameleave":
                    foreach (Player session in targets)
                        InstancedGames.Leave(session);
                    break;
                case "gameedit":
                    // gameedit [off]: opens (closes) the client's game editor for the site's game, as the
                    // client's Claims.RequestGainActiveAuthorshipOfGame does.
                    foreach (Player session in targets)
                        InstancedGames.Edit(session, !(parts.Length > 1 && parts[1] == "off"));
                    break;
                case "gamestart":
                    // gamestart: start the round now (no minimum players, no countdown).
                    foreach (Player session in targets)
                        InstancedGames.DevStart(session);
                    break;
                case "gametp":
                    InstancedGames.SpawnTeleports = parts.Length < 2 || parts[1] != "off";
                    break;
                case "finderwaiting":
                    // finderwaiting <table guid hex> [off] | off: this world publishes that game to the shared Game
                    // Finder as if someone were waiting in it (a cross-world match without a second client, L31).
                    log.Info(InstancedGames.DevFinderWaiting(parts.Length > 1 ? parts[1] : ""));
                    break;
                case "story":
                    foreach (Player session in targets)
                    {
                        string text = StoryTools.Describe(session);
                        Chat.System(session, text);
                        log.Info($"story ({session.CharacterName}): {text}");
                    }
                    break;
                case "storyfire":
                {
                    // storyfire <prop guid hex> <event id>: raises a prop's event (Play Mode).
                    string[] a = parts[1].Split(' ');
                    foreach (Player session in targets)
                        StoryTools.DevFire(session, Convert.ToUInt64(a[0], 16), uint.Parse(a[1]));
                    break;
                }
                case "npctext":
                {
                    // npctext <mode> <text>: DisplayPropText spoken by the nearest creature (L96 bubble test).
                    string[] a = parts[1].Split(' ', 2);
                    foreach (Player session in targets)
                        log.Info($"npctext: speaker {Creatures.DevTextNearest(session, uint.Parse(a[0]), a.Length > 1 ? a[1] : "", 40f):X}");
                    break;
                }
                case "storyfaction":
                {
                    // storyfaction <creature guid hex> <0 enemy | 1 neutral | 2 ally>: a story creature's faction.
                    string[] f = parts[1].Split(' ');
                    Creatures.StoryFaction(ulong.Parse(f[0], System.Globalization.NumberStyles.HexNumber), int.Parse(f[1]));
                    break;
                }
                case "storyweapons":
                {
                    // storyweapons <creature guid hex> <1 equipped | 0 sheathed>: a story creature's weapon visuals
                    // (AnimationSelection 352 / 353, Creatures.StoryWeapons); logs whether anything changed.
                    string[] f = parts[1].Split(' ');
                    bool changed = Creatures.StoryWeapons(ulong.Parse(f[0], System.Globalization.NumberStyles.HexNumber), f.Length > 1 && f[1] != "0");
                    log.Info($"storyweapons {parts[1]}: {(changed ? "changed" : "no change (already so, dead or not a story creature)")}");
                    break;
                }
                case "storylink":
                {
                    // storylink <source hex> <event> <target hex> <action>: adds a Link as the player would (logs the result code).
                    string[] a = parts[1].Split(' ');
                    foreach (Player session in targets)
                        log.Info($"storylink result {StoryTools.Add(session, Convert.ToUInt64(a[0], 16), uint.Parse(a[1]), Convert.ToUInt64(a[2], 16), uint.Parse(a[3]))}");
                    break;
                }
                case "storyclick":
                    foreach (Player session in targets)
                        if (!StoryTools.Click(session, Convert.ToUInt64(parts[1], 16)))
                            StoryTools.ClickCreature(session, Convert.ToUInt64(parts[1], 16));
                    break;
                case "playmode":
                    // playmode on|off: as the Play Mode button for the site the player stands on.
                    foreach (Player session in targets)
                        if (Claims.ClaimAt(session.ZoneId, session.Position) is ulong site)
                            Claims.SetAdventureStatus(session, site, parts.Length > 1 && parts[1] == "off" ? Claims.EditMode : Claims.PlayMode);
                    break;
                case "gamepoint":
                    foreach (Player session in targets)
                    {
                        string text = InstancedGames.DescribePoints(session);
                        Chat.System(session, text);
                        log.Info($"gamepoint ({session.CharacterName}): {text}");
                    }
                    break;
                case "gamescore":
                    foreach (Player session in targets)
                        InstancedGames.DevScore(session, int.Parse(parts[1]));
                    break;
                case "gameend":
                    foreach (Player session in targets)
                        InstancedGames.DevEnd(session);
                    break;
                default:
                    return Outcome.NotMine;
            }
            return Outcome.Ran;
        }
    }
}
