namespace LandmarkEmulator.Tests.Ticks
{
    /// <summary>
    /// Keeps the test tick (<see cref="WorldTick"/>, Support/TicksWorld.cs) in step with the server's
    /// (LandmarkEmulator.WorldServer/HostedService.cs). The world-tick goldens (<see cref="WorldTickGoldenTests"/>)
    /// record what the systems send in the order the server runs them; the server's tick is a lambda the tests cannot
    /// call, so the test tick repeats its list. This reads the server's list from the source (every
    /// <c>Run("name", ...)</c> call inside the tick, in order) and fails when the two differ, naming the first
    /// difference: a system added, removed, renamed or moved in HostedService.cs must be made in WorldTick.Systems too
    /// (and the goldens re-recorded only if that change was meant to change behaviour).
    /// </summary>
    public sealed class WorldTickListTests
    {
        /// <summary>The system names of the server's tick, in order, read from HostedService.cs.</summary>
        private static List<string> ServerTick()
        {
            string source = File.ReadAllText(Repo.PathOf("LandmarkEmulator.WorldServer", "HostedService.cs"));
            int start = source.IndexOf("ThreadManager.Instance.Initialise(", StringComparison.Ordinal);
            Assert.True(start >= 0, "HostedService.cs: the world tick (ThreadManager.Instance.Initialise) was not found; "
                + "point WorldTickListTests at wherever the tick lives now.");
            int end = source.IndexOf("RecordTick(", start, StringComparison.Ordinal);
            Assert.True(end > start, "HostedService.cs: the end of the world tick (AdminMonitor.RecordTick) was not found.");
            return Regex.Matches(source[start..end], @"\bRun\(""([^""]+)""").Select(m => m.Groups[1].Value).ToList();
        }

        [Fact]
        public void TheTestTick_RunsTheServersSystems_InTheServersOrder()
        {
            List<string> server = ServerTick();
            List<string> test = WorldTick.Systems.Select(s => s.Name).ToList();
            Assert.True(server.Count > 40, $"only {server.Count} systems read from HostedService.cs: the parse is wrong");
            for (int i = 0; i < Math.Max(server.Count, test.Count); i++)
            {
                string s = i < server.Count ? server[i] : "(end)", t = i < test.Count ? test[i] : "(end)";
                Assert.True(s == t, $"system {i + 1} of the tick: the server runs \"{s}\", WorldTick.Systems has \"{t}\" "
                    + "(Support/TicksWorld.cs must follow HostedService.cs)");
            }
        }

        [Fact]
        public void EverySystem_RunsInTests_OrIsLeftOutWithAReason()
        {
            var names = WorldTick.Systems.Select(s => s.Name).ToHashSet();
            foreach ((string name, string why) in WorldTick.NotRun)
            {
                Assert.True(names.Contains(name), $"WorldTick.NotRun names \"{name}\", which is not a system of the tick");
                Assert.False(string.IsNullOrWhiteSpace(why), $"WorldTick.NotRun: \"{name}\" has no reason");
            }
            foreach ((string name, Action update) in WorldTick.Systems)
                Assert.True(name == WorldTick.Network || update != null, $"system \"{name}\" has no update to call");
            // The network step is the scene's (feed, then flush); it is never left out.
            Assert.False(WorldTick.NotRun.ContainsKey(WorldTick.Network));
        }
    }
}
