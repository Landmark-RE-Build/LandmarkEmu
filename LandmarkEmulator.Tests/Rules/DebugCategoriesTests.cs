using LandmarkEmulator.Shared.Logging;
using LandmarkEmulator.Tests.Support;
using LandmarkEmulator.WorldServer.Game;
using LandmarkEmulator.WorldServer.Network;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Opt-in Debug categories (<see cref="DebugCategories"/>) and the <c>debugcat</c> DevCommand.
    /// </summary>
    public class DebugCategoriesTests : IDisposable
    {
        public DebugCategoriesTests()
            => DebugCategories.Clear();

        public void Dispose()
            => DebugCategories.Clear();

        [Fact]
        public void Default_IsAllOff()
        {
            Assert.Empty(DebugCategories.Enabled);
            Assert.False(DebugCategories.IsEnabled(DebugCat.Network));
            Assert.Equal("(none)", DebugCategories.FormatEnabled());
        }

        [Fact]
        public void Enable_Disable_SetOnly_EnableAll()
        {
            DebugCategories.Enable(DebugCat.Claims, DebugCat.Trees);
            Assert.True(DebugCategories.IsEnabled(DebugCat.Claims));
            Assert.True(DebugCategories.IsEnabled(DebugCat.Trees));
            Assert.False(DebugCategories.IsEnabled(DebugCat.Network));
            Assert.Equal("claims, trees", DebugCategories.FormatEnabled());

            DebugCategories.Disable(DebugCat.Claims);
            Assert.False(DebugCategories.IsEnabled(DebugCat.Claims));
            Assert.True(DebugCategories.IsEnabled(DebugCat.Trees));

            DebugCategories.SetOnly(DebugCat.Network);
            Assert.True(DebugCategories.IsEnabled(DebugCat.Network));
            Assert.False(DebugCategories.IsEnabled(DebugCat.Trees));
            Assert.Single(DebugCategories.Enabled);

            DebugCategories.EnableAll();
            Assert.Equal(DebugCategories.All.Count, DebugCategories.Enabled.Count);

            DebugCategories.Clear();
            Assert.Empty(DebugCategories.Enabled);
        }

        [Theory]
        [InlineData("network", DebugCat.Network)]
        [InlineData("packets", DebugCat.Network)]
        [InlineData("PACKETS", DebugCat.Network)]
        [InlineData("clientlog", DebugCat.ClientLog)]
        [InlineData("trees", DebugCat.Trees)]
        [InlineData("gathering", DebugCat.Trees)]
        [InlineData("misc", DebugCat.Misc)]
        public void TryParse_NamesAndAliases(string name, DebugCat expected)
        {
            Assert.True(DebugCategories.TryParse(name, out DebugCat cat));
            Assert.Equal(expected, cat);
        }

        [Fact]
        public void TryParse_RejectsUnknown()
        {
            Assert.False(DebugCategories.TryParse("nope", out _));
            Assert.False(DebugCategories.TryParse("", out _));
            Assert.False(DebugCategories.TryParse(null, out _));
        }

        [Fact]
        public void DebugHelper_DoesNotInvokeFactory_WhenDisabled()
        {
            var log = NLog.LogManager.GetLogger("DebugCategoriesTests");
            bool invoked = false;
            DebugCategories.Debug(log, DebugCat.Network, () =>
            {
                invoked = true;
                return "should not run";
            });
            Assert.False(invoked);

            DebugCategories.Enable(DebugCat.Network);
            DebugCategories.Debug(log, DebugCat.Network, () =>
            {
                invoked = true;
                return "ok";
            });
            Assert.True(invoked);
        }

        [Fact]
        public void TraceHelper_DoesNotInvokeFactory_WhenDisabled()
        {
            var log = NLog.LogManager.GetLogger("DebugCategoriesTests");
            bool invoked = false;
            DebugCategories.Trace(log, DebugCat.Network, () =>
            {
                invoked = true;
                return "should not run";
            });
            Assert.False(invoked);
        }

        [Fact]
        public void Debugcat_OnOnlyOff_AndUnknownCategory()
        {
            var noPlayers = new List<WorldSession>();
            var from = new DevCommands.Source("test");

            Assert.Empty(DevCommands.Run(new[] { ("debugcat on claims trees", from) }, noPlayers));
            Assert.True(DebugCategories.IsEnabled(DebugCat.Claims));
            Assert.True(DebugCategories.IsEnabled(DebugCat.Trees));

            Assert.Empty(DevCommands.Run(new[] { ("debugcat only network", from) }, noPlayers));
            Assert.True(DebugCategories.IsEnabled(DebugCat.Network));
            Assert.False(DebugCategories.IsEnabled(DebugCat.Claims));

            Assert.Empty(DevCommands.Run(new[] { ("debugcat off", from) }, noPlayers));
            Assert.Empty(DebugCategories.Enabled);

            List<string> replies = DevCommands.Run(new[] { ("debugcat on notacategory", from) }, noPlayers);
            Assert.Single(replies);
            Assert.Contains("unknown category 'notacategory'", replies[0]);
            Assert.Empty(DebugCategories.Enabled);
        }

        [Fact]
        public void Debugcat_HasUsageLine_MatchingCase()
        {
            Assert.Equal("debugcat [list|on|off|only|all] [cat ...]", DevCommands.UsageOf("debugcat"));
            Assert.Contains("case \"debugcat\":", Repo.Read("LandmarkEmulator.WorldServer", "Game", "DevCommands.cs"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void TryConfigure_Empty_Clears(string text)
        {
            DebugCategories.Enable(DebugCat.Network);
            Assert.True(DebugCategories.TryConfigure(text, out string error));
            Assert.Null(error);
            Assert.Empty(DebugCategories.Enabled);
        }

        [Fact]
        public void TryConfigure_All_AndList_AndRejectsUnknown()
        {
            Assert.True(DebugCategories.TryConfigure("all", out _));
            Assert.Equal(DebugCategories.All.Count, DebugCategories.Enabled.Count);

            Assert.True(DebugCategories.TryConfigure("claims, trees", out _));
            Assert.Equal("claims, trees", DebugCategories.FormatEnabled());

            Assert.True(DebugCategories.TryConfigure("packets;gathering", out _));
            Assert.True(DebugCategories.IsEnabled(DebugCat.Network));
            Assert.True(DebugCategories.IsEnabled(DebugCat.Trees));

            DebugCategories.Clear();
            Assert.False(DebugCategories.TryConfigure("claims, nope", out string error));
            Assert.Contains("nope", error);
            Assert.Empty(DebugCategories.Enabled);
            Assert.NotNull(DebugCategories.CheckList("bogus"));
            Assert.Null(DebugCategories.CheckList("network, misc"));
        }

        [Fact]
        public void ServerDebugAndTrace_GoThroughDebugCategories()
        {
            var ungated = new Regex(@"(?<!DebugCategories)\.(Debug|Trace)\s*\(");
            var leftovers = new List<string>();
            foreach (string file in Directory.EnumerateFiles(Repo.Root, "*.cs", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(Repo.Root, file).Replace('\\', '/');
                if (relative.StartsWith("LandmarkEmulator.Tests/", StringComparison.OrdinalIgnoreCase)
                    || relative.StartsWith("LandmarkEmulator.Parser/", StringComparison.OrdinalIgnoreCase)
                    || relative.Equals("LandmarkEmulator.Shared/Logging/DebugCategories.cs", StringComparison.OrdinalIgnoreCase)
                    || relative.Contains("/bin/", StringComparison.OrdinalIgnoreCase)
                    || relative.Contains("/obj/", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!relative.StartsWith("LandmarkEmulator.", StringComparison.OrdinalIgnoreCase))
                    continue;

                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    string trimmed = line.TrimStart();
                    if (trimmed.StartsWith("//", StringComparison.Ordinal) || trimmed.StartsWith("///", StringComparison.Ordinal))
                        continue;
                    if (ungated.IsMatch(line))
                        leftovers.Add($"{relative}:{i + 1}: {trimmed}");
                }
            }
            Assert.True(leftovers.Count == 0, "Ungated Debug/Trace:\n" + string.Join("\n", leftovers));
        }
    }
}
