namespace LandmarkEmulator.WorldServer.Game.Operations
{
    /// <summary>
    /// Developer commands read from a text file next to the server (dev_commands.txt), so packets and items can be tried
    /// on live clients without restarting. Each line is run once against every player in the world, then the file is
    /// emptied. Local file only; nothing is exposed on the network (the admin page queues the same commands for admins,
    /// <see cref="Enqueue"/>). Every command has a usage line (DevCommands.Usage.cs): a missing or unreadable argument
    /// is answered "usage: …" in the log (and to the caller, when known) instead of failing.
    /// <list type="bullet">
    /// <item><c>give &lt;itemDefinitionId&gt; &lt;count&gt;</c></item>
    /// <item><c>send &lt;hex bytes&gt;</c>: raw zone packet, opcode bytes included (e.g. <c>9A 00 05 ...</c>)</item>
    /// <item><c>prop &lt;propId&gt; [dx dy dz]</c>: places that prop next to each player</item>
    /// <item><c>station &lt;stationId&gt;</c>: opens that station's crafting window, wherever the player is</item>
    /// </list>
    /// </summary>
    public static partial class DevCommands
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();
        /// <summary>
        /// Internal test switch, not an owner setting: no trees, plants or creatures are streamed (environment
        /// LANDMARK_NOSTREAM=1, read once at start; terrain-only client tests). Documented as internal in the wiki generator.
        /// </summary>
        public static readonly bool NoStreaming = System.Environment.GetEnvironmentVariable("LANDMARK_NOSTREAM") == "1";

        private static readonly string path = Path.Combine(AppContext.BaseDirectory, "dev_commands.txt");
        private static DateTime lastCheck = DateTime.MinValue;

        /// <summary>
        /// Where a command line came from, for the replies and the log: <see cref="Name"/> is the channel
        /// ("dev_commands.txt", "admin page"); <see cref="Caller"/> the player who ran it, when known (the admin page's
        /// admin, once <see cref="Admin.Run"/> passes it to <see cref="Enqueue"/>). With a caller, replies (usage lines,
        /// refusals) also go to that player as a system line; they always go to the log, the channel every command
        /// answers on.
        /// </summary>
        public sealed record Source(string Name, Player Caller = null)
        {
            public override string ToString() => Caller != null ? $"{Caller.CharacterName} ({Name})" : Name;
        }

        /// <summary>The local file: written by the server owner or the test harness on the server PC, no caller.</summary>
        public static readonly Source FileSource = new("dev_commands.txt");

        /// <summary>Commands from the admin page (<see cref="Admin"/>), run with the file's on the next tick.</summary>
        private static readonly System.Collections.Concurrent.ConcurrentQueue<(string Line, Source From)> queued = new();

        /// <summary>
        /// Queues one command line ("@Name command" for one player, else everyone). <paramref name="caller"/>: the admin who
        /// ran it (replies go to them; the client-code commands may always target them).
        /// </summary>
        public static void Enqueue(string line, Player caller = null, string source = "admin page")
            => queued.Enqueue((line, new Source(source, caller)));

        /// <summary>
        /// Runs the commands written to dev_commands.txt (checked at most once a second, then emptied) and the queued ones
        /// for every player online. One command per line; lines starting with # are ignored.
        /// </summary>
        public static void Update(IEnumerable<Player> players)
        {
            var batch = new List<(string Line, Source From)>();
            while (queued.TryDequeue(out var q))
                batch.Add(q);
            if (batch.Count == 0 && (GameClock.UtcNow - lastCheck).TotalSeconds < 1)
                return;
            if ((GameClock.UtcNow - lastCheck).TotalSeconds >= 1)
            {
                lastCheck = GameClock.UtcNow;
                if (File.Exists(path))
                {
                    try
                    {
                        string[] lines = File.ReadAllLines(path);
                        if (lines.Length > 0)
                            File.WriteAllText(path, "");
                        batch.InsertRange(0, lines.Select(l => (l, FileSource)));
                    }
                    catch (IOException)
                    {
                    }
                }
            }
            if (batch.Count > 0)
                Run(batch, players.ToList());
        }

        /// <summary>
        /// Runs command lines for the players in <paramref name="everyone"/> and returns the replies sent back (usage lines
        /// and refusals; also logged, and sent to the caller when known). Before a command runs: a missing argument is
        /// answered with its usage line (<see cref="UsageOf"/>, <see cref="RequiredArguments"/>), and the client-code
        /// commands are limited to allowed targets (<see cref="ClientCodeTargets"/>). An argument that doesn't parse
        /// (FormatException and the like) is answered with the usage line too, instead of an error.
        /// </summary>
        internal static List<string> Run(IReadOnlyList<(string Line, Source From)> lines, List<Player> everyone)
        {
            var replies = new List<string>();
            foreach ((string raw, Source commandSource) in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#"))
                    continue;
                // "@Name command" runs the command for that character only (tests run beside real players).
                List<Player> targets = everyone;
                if (line.StartsWith("@"))
                {
                    string[] split = line.Split(' ', 2);
                    targets = everyone.Where(t => string.Equals(t.CharacterName, split[0][1..], StringComparison.OrdinalIgnoreCase)).ToList();
                    line = split.Length > 1 ? split[1].Trim() : "";
                }
                string[] parts = line.Split(' ', 2);
                if (MissingArguments(parts) && UsageOf(parts[0]) is string usage)
                {
                    Reply(commandSource, replies, $"usage: {usage}");
                    continue;
                }
                if (ClientCodeCommands.Contains(parts[0]))
                {
                    targets = ClientCodeTargets(parts[0], parts.Length > 1 ? parts[1] : "", targets, commandSource, replies);
                    if (targets.Count == 0)
                        continue;
                }
                try
                {
                    switch (RunGroups(raw, line, parts, everyone, targets, commandSource, replies))
                    {
                        case Outcome.NotMine:
                            log.Warn($"Unknown dev command: {line}");
                            continue;
                        case Outcome.SkipLine:
                            continue;
                    }
                    log.Info($"Dev command run for {targets.Count} player(s): {line}");
                }
                catch (Exception exception) when (IsBadArgument(exception) && UsageOf(parts[0]) is string usageLine)
                {
                    // An argument that is not a number / hex / id where one is needed: the usage line, not an error.
                    Reply(commandSource, replies, $"usage: {usageLine} ({exception.GetType().Name}: {exception.Message})");
                }
                catch (Exception exception)
                {
                    log.Error(exception, $"Dev command failed ({commandSource}): {line}");
                }
            }
            return replies;
        }

        /// <summary>What a command group made of a command line (<see cref="RunGroups"/>).</summary>
        private enum Outcome
        {
            /// <summary>The group ran the command; <see cref="Run"/> logs "Dev command run for ...".</summary>
            Ran,
            /// <summary>The command stopped early: nothing more is logged for the line (the switch's old
            /// <c>continue</c>).</summary>
            SkipLine,
            /// <summary>The command is not one of the group's: the next group is asked.</summary>
            NotMine,
        }

        /// <summary>
        /// Runs a command line's command (<c>parts[0]</c>) in its group: the partial files DevCommands.&lt;Group&gt;.cs, one
        /// per command page of the wiki (tools/wiki_reference.py), asked in a fixed order. Every command is a case of
        /// exactly one group (LandmarkEmulator.Tests DevCommandUsageTests), so the order never decides which one runs.
        /// <see cref="Outcome.NotMine"/> when no group has the command.
        /// </summary>
        private static Outcome RunGroups(string raw, string line, string[] parts, List<Player> everyone,
            List<Player> targets, Source commandSource, List<string> replies)
        {
            Outcome outcome = RunCharacter(raw, line, parts, everyone, targets, commandSource, replies);
            if (outcome == Outcome.NotMine)
                outcome = RunItems(raw, line, parts, everyone, targets, commandSource, replies);
            if (outcome == Outcome.NotMine)
                outcome = RunTravel(raw, line, parts, everyone, targets, commandSource, replies);
            if (outcome == Outcome.NotMine)
                outcome = RunBuilding(raw, line, parts, everyone, targets, commandSource, replies);
            if (outcome == Outcome.NotMine)
                outcome = RunTerrain(raw, line, parts, everyone, targets, commandSource, replies);
            if (outcome == Outcome.NotMine)
                outcome = RunWorld(raw, line, parts, everyone, targets, commandSource, replies);
            if (outcome == Outcome.NotMine)
                outcome = RunSocial(raw, line, parts, everyone, targets, commandSource, replies);
            if (outcome == Outcome.NotMine)
                outcome = RunCommerce(raw, line, parts, everyone, targets, commandSource, replies);
            if (outcome == Outcome.NotMine)
                outcome = RunCombat(raw, line, parts, everyone, targets, commandSource, replies);
            if (outcome == Outcome.NotMine)
                outcome = RunGames(raw, line, parts, everyone, targets, commandSource, replies);
            if (outcome == Outcome.NotMine)
                outcome = RunServer(raw, line, parts, everyone, targets, commandSource, replies);
            if (outcome == Outcome.NotMine)
                outcome = RunDebug(raw, line, parts, everyone, targets, commandSource, replies);
            return outcome;
        }
    }
}
