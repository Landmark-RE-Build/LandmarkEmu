namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Dev commands (Game/Operations/DevCommands, DevCommands.Usage.cs): every command has a usage line, and a command missing a
    /// required argument, or given one that doesn't parse, answers "usage: …" instead of throwing.
    /// </summary>
    public class DevCommandUsageTests
    {
        private static readonly DevCommands.Source Console = new("test");

        /// <summary>
        /// Every case label of the command switches, as the wiki generator reads them: a <c>case "name":</c> on a line of its
        /// own, in every <c>DevCommands*.cs</c> part (the command groups DevCommands.&lt;Group&gt;.cs, each with its own
        /// switch). A switch nested inside a command writes its labels with code on the same line, so they are not read.
        /// </summary>
        private static List<string> CaseLabels()
            => Regex.Matches(Repo.ReadAll("LandmarkEmulator.WorldServer", "Game/Operations", "DevCommands*.cs"), "(?m)^\\s+case \"([^\"]+)\":\\s*$")
                .Select(m => m.Groups[1].Value).ToList();

        /// <summary>
        /// Each command is a case of exactly one group's switch: <c>DevCommands.RunGroups</c> asks the groups in a fixed
        /// order, so a name in two of them would only ever run in the first.
        /// </summary>
        [Fact]
        public void EveryCaseLabel_AppearsOnce_AcrossTheParts()
        {
            List<string> labels = CaseLabels();
            Assert.Equal(DevCommands.Usages.Count, labels.Count);
            Assert.Empty(labels.GroupBy(l => l).Where(g => g.Count() > 1).Select(g => $"{g.Key} x{g.Count()}"), "case labels found more than once");
        }

        [Fact]
        public void EveryCommand_HasAUsageLine_AndEveryUsageLineACommand()
        {
            List<string> labels = CaseLabels();
            Assert.True(labels.Count > 200, $"{labels.Count} case labels read");
            Assert.Empty(labels.Where(l => DevCommands.UsageOf(l) == null), "commands without a usage line");
            Assert.Empty(DevCommands.Usages.Keys.Where(k => !labels.Contains(k)), "usage lines without a command");
            Assert.Empty(DevCommands.Usages.Where(u => !u.Value.Contains(u.Key)).Select(u => u.Key), "usage lines that don't name their command");
        }

        [Fact]
        public void RequiredArguments_AreReadFromTheUsageLine()
        {
            Assert.Equal(2, DevCommands.RequiredArguments("give"));
            Assert.Equal(0, DevCommands.RequiredArguments("dig"));
            Assert.Equal(1, DevCommands.RequiredArguments("shutdown"));        // "<seconds> [message] | cancel"
            Assert.Equal(1, DevCommands.RequiredArguments("broadcast"));       // the shortest alternative
            Assert.Equal(1, DevCommands.RequiredArguments("terminal"));        // "<hub|c<index>|hex node>" is one group
            Assert.Equal(2, DevCommands.RequiredArguments("storyfaction"));    // "<0 enemy|1 neutral|2 ally>" is one group
            Assert.Equal(0, DevCommands.RequiredArguments("kick"));            // "@Name kick [seconds] …"
            Assert.Equal(0, DevCommands.RequiredArguments("tree"));            // nested optional groups
            Assert.Equal(10, DevCommands.RequiredArguments("blockcell"));
        }

        [Fact]
        public void EveryCommandWithRequiredArguments_AnswersItsUsage_OnEmptyArguments()
        {
            var noPlayers = new List<Player>();
            var problems = new List<string>();
            foreach (string command in DevCommands.Usages.Keys.Where(c => DevCommands.RequiredArguments(c) > 0))
                foreach (string line in new[] { command, "@Nobody " + command })
                {
                    List<string> replies;
                    try
                    {
                        replies = DevCommands.Run(new[] { (line, Console) }, noPlayers);
                    }
                    catch (System.Exception e)
                    {
                        problems.Add($"{line}: threw {e.GetType().Name}: {e.Message}");
                        continue;
                    }
                    if (replies.Count != 1 || replies[0] != "usage: " + DevCommands.UsageOf(command))
                        problems.Add($"{line}: replied [{string.Join(" / ", replies)}]");
                }
            Assert.Empty(problems);
        }

        [Fact]
        public void ABadArgument_AnswersTheUsage()
        {
            List<string> replies = DevCommands.Run(new[] { ("timeofday noon", Console) }, new List<Player>());
            Assert.Equal(1, replies.Count);
            Assert.True(replies[0].StartsWith("usage: timeofday <hour 0-24> (FormatException"), replies[0]);
        }
    }
}
