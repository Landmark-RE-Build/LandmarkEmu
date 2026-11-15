// DefinitionStoreTests.cs: the servers read their definitions from the shipped files (rewrite step S5;
// docs/refactor-plan.md, "Static data"; the database source of step S7 is tested in Seeding/): the Definitions
// settings, the store, the files in the build and publish layout, the packet bodies made from them, the NPC quest text
// lookup and the character-select looks.

using System.Xml.Linq;

namespace LandmarkEmulator.Tests.Definitions
{
    /// <summary>
    /// Where the definitions come from at run time. The world and the login server read <c>data/definitions</c> beside
    /// their program (their project files copy the repository's folder into the build and publish output); the replayed
    /// captures are test data only (<see cref="PacketDumps"/>).
    /// </summary>
    public sealed class DefinitionStoreTests
    {
        private static string Shipped => Path.Combine(AppContext.BaseDirectory, "data", "definitions");

        // ---- the settings ----------------------------------------------------------------------------------------

        [Fact]
        public void TheDefaultPath_IsDataDefinitions_BesideTheProgram()
        {
            Assert.Equal(Path.GetFullPath(Shipped), new DefinitionsConfig().ResolvedPath());
            Assert.Equal(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "mine")), new DefinitionsConfig { Path = "mine" }.ResolvedPath());
            string absolute = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "defs"));
            Assert.Equal(absolute, new DefinitionsConfig { Path = absolute }.ResolvedPath("/elsewhere"));
            Assert.Equal(DefinitionSourceKind.Files, new DefinitionsConfig().Source);
            Assert.Equal(DefinitionSourceKind.Files, new WorldServerConfiguration().Definitions.Source);
            Assert.Equal("", new LandmarkEmulator.AuthServer.AuthServerConfiguration().Definitions.Path);
        }

        /// <summary>
        /// The Database source reads a world database's definition tables (Tests/Definitions/Seeding); a server without
        /// them (the login server, a world without a world database) is refused with the way out.
        /// </summary>
        [Fact]
        public void TheDatabaseSource_NeedsTheWorldsDefinitionTables()
        {
            var e = Assert.Throws<DefinitionException>(() => DefinitionStore.SourceOf(new DefinitionsConfig { Source = DefinitionSourceKind.Database }, out _));
            Assert.Contains("set it to Files", e.Message);
        }

        [Fact]
        public void BothExampleSettingsFiles_NameTheDefaults()
        {
            foreach (string file in new[] { Repo.PathOf("LandmarkEmulator.WorldServer", "WorldServer.example.json"),
                Repo.PathOf("LandmarkEmulator.AuthServer", "AuthServer.example.json") })
            {
                using JsonDocument json = JsonDocument.Parse(File.ReadAllText(file));
                JsonElement definitions = json.RootElement.GetProperty("Definitions");
                Assert.Equal("", definitions.GetProperty("Path").GetString());
                Assert.Equal("Files", definitions.GetProperty("Source").GetString());
            }
        }

        // ---- the build and publish layout --------------------------------------------------------------------------

        /// <summary>
        /// The world and the login server copy <c>data/definitions/**</c> to <c>data/definitions/</c> in their build and
        /// publish output (the Docker images publish both projects), and neither copies a packet capture.
        /// </summary>
        [Theory]
        [InlineData("LandmarkEmulator.WorldServer")]
        [InlineData("LandmarkEmulator.AuthServer")]
        public void TheServerProject_ShipsTheDefinitionFiles_AndNoCapture(string project)
        {
            string csproj = File.ReadAllText(Repo.PathOf(project, project + ".csproj"));
            XElement item = XDocument.Parse(csproj).Descendants("ContentWithTargetPath")
                .Single(e => (string)e.Attribute("Include") == @"..\data\definitions\**");
            Assert.Equal(@"data\definitions\%(RecursiveDir)%(Filename)%(Extension)", (string)item.Element("TargetPath"));
            Assert.Equal("PreserveNewest", (string)item.Element("CopyToOutputDirectory"));
            Assert.Equal("PreserveNewest", (string)item.Element("CopyToPublishDirectory"));
            Assert.False(csproj.Contains("PacketDumps", StringComparison.Ordinal), $"{project}.csproj names a packet capture");
            Assert.False(Directory.Exists(Repo.PathOf(project, "Resources", "PacketDumps")), $"{project}/Resources/PacketDumps is back");
        }

        /// <summary>
        /// The output next to the test assembly (which the two servers' copies reach through the project references)
        /// holds exactly the repository's definition files, byte for byte: what a server finds beside its program.
        /// </summary>
        [Fact]
        public void TheOutput_HoldsTheRepositorysDefinitionFiles()
        {
            string repo = Repo.PathOf("data", "definitions");
            List<string> Files(string root) => Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal).ToList();
            List<string> expected = Files(repo);
            Assert.Contains("manifest.json", expected);
            Assert.Contains(ItemBlockCacheFile.FileName, expected);
            Assert.Equal(expected, Files(Shipped));
            Assert.All(expected, f => Assert.True(File.ReadAllBytes(Path.Combine(repo, f)).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(Shipped, f))),
                $"data/definitions/{f} differs in the output"));
        }

        /// <summary>The Docker build context keeps <c>data/definitions</c> (the rest of <c>data/</c> stays out).</summary>
        [Fact]
        public void TheDockerContext_KeepsTheDefinitionFiles()
        {
            List<string> lines = File.ReadAllLines(Repo.PathOf(".dockerignore")).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#')).ToList();
            Assert.DoesNotContain("data/", lines);
            int exclude = lines.IndexOf("data/*"), include = lines.IndexOf("!data/definitions/");
            Assert.True(exclude >= 0 && include > exclude, "the definitions are re-included after data/* is left out");
            string dockerfile = File.ReadAllText(Repo.PathOf("docker", "Dockerfile"));
            Assert.Contains("dotnet publish LandmarkEmulator.WorldServer/LandmarkEmulator.WorldServer.csproj", dockerfile);
            Assert.Contains("dotnet publish LandmarkEmulator.AuthServer/LandmarkEmulator.AuthServer.csproj", dockerfile);
        }

        /// <summary>No product code builds a path into a packet capture folder any more.</summary>
        [Fact]
        public void NoServerCode_ReadsAPacketCapture()
        {
            var offenders = new List<string>();
            foreach (string project in new[] { "LandmarkEmulator.WorldServer", "LandmarkEmulator.AuthServer", "LandmarkEmulator.Shared",
                "LandmarkEmulator.Definitions", "LandmarkEmulator.Protocol" })
                foreach (string file in Repo.SourcesUnder(project))
                    if (File.ReadAllText(Repo.PathOf(file)).Contains("\"PacketDumps\"", StringComparison.Ordinal))
                        offenders.Add(file);
            Assert.Empty(offenders);
        }

        // ---- the store -----------------------------------------------------------------------------------------

        /// <summary>A start-up load reads every kind of the shipped files, with the captured item blocks.</summary>
        [Fact]
        public void TheShippedFiles_LoadWhole()
        {
            DefinitionStore.Load(new DefinitionsConfig());
            Assert.Contains(Path.GetFullPath(Shipped), DefinitionStore.Description);
            Assert.True(Defs.Items.Count > 2885);
            Assert.Equal(960, Defs.Achievements.Count);
            Assert.Equal(1982, Defs.PropBase.Count);
            Assert.Equal(158, Defs.ItemCategories.Count);
            Assert.Equal(0, Defs.ItemClasses.Count);
            Assert.Equal(1, Defs.Profiles.Count);
            Assert.Equal(2885, Defs.ItemBlocks.Count);
            Assert.Same(Defs.PropBaseBody, Defs.PropBaseBody);   // made once per snapshot
        }

        /// <summary>
        /// The bodies the server sends are the captures' bytes: the reference data and the prop list as the login and the
        /// zone-in sent them before step S5 (the capture without its opcode), the tint palette as captured (the sender
        /// writes the recipient's guid over it), the item class list the four zero bytes the login sent.
        /// </summary>
        [Fact]
        public void TheSentBodies_AreTheCapturesBytes()
        {
            Assert.Equal(PacketDumps.Read("145-PropBase").AsSpan(2).ToArray(), Defs.PropBaseBody);
            Assert.Equal(PacketDumps.Read("39-ReferenceDataItemCategoryDefinitions").AsSpan(4).ToArray(), Defs.ItemCategoriesBody);
            Assert.Equal(PacketDumps.Read("41-ReferenceDataProfileDefinitions").AsSpan(4).ToArray(), Defs.ProfileDefinitionsBody);
            Assert.Equal(PacketDumps.Read("PropTints.bin"), Defs.PropTintPaletteBody);
            Assert.Equal(new byte[4], Defs.ItemClassesBody);
        }

        // ---- the NPC quest texts --------------------------------------------------------------------------------

        /// <summary>
        /// Without the client's texts the NPC quest goals keep the ids their file gives (goal 471's); the template is the
        /// goal list as written.
        /// </summary>
        [Fact]
        public void WithoutClientTexts_TheGoalTemplate_IsTheFilesList()
        {
            using var state = new DefinitionsStaticState(typeof(Achievements));
            using var world = new FakeWorld(deterministic: true);
            Achievements.Load(Defs.Achievements);
            Assert.Equal(DefinitionPackets.AchievementInitialize(Defs.Achievements), (byte[])Private.Field(typeof(Achievements), "template"));
            Achievements.Achievement layout = Achievements.Get(471);
            Assert.Equal(layout.NameId, Achievements.Get(Achievements.ScoutsErrand).NameId);
        }

        /// <summary>
        /// With the client's texts, the NPC quest goals take the name, description and first objective text ids of the
        /// goal whose objective reads the live text (as the builder did): only those twelve bytes per goal change.
        /// </summary>
        [Fact]
        public void WithClientTexts_TheNpcQuestGoals_TakeTheLiveGoalsTexts()
        {
            using var state = new DefinitionsStaticState(typeof(Achievements));
            using var world = new FakeWorld(deterministic: true);
            AchievementRecord source = Defs.Achievements.InOrder.First(a => a.Id != 471 && a.Objectives.Count > 0);
            uint wanted = source.Objectives[0].NameId;
            Achievements.ObjectiveTextForTests = id => id == wanted ? " Dispatch Explode-y Mushrooms " : "";
            Achievements.Load(Defs.Achievements);

            byte[] plain = DefinitionPackets.AchievementInitialize(Defs.Achievements);
            byte[] patched = (byte[])Private.Field(typeof(Achievements), "template");
            Assert.Equal(plain.Length, patched.Length);
            int changed = Enumerable.Range(0, plain.Length).Count(i => plain[i] != patched[i]);
            Assert.InRange(changed, 1, 2 * 12);
            foreach (uint id in new[] { Achievements.ScoutsErrand, Achievements.HerbalistsGift })
            {
                Achievements.Achievement goal = Achievements.Get(id);
                Assert.Equal(source.NameId, goal.NameId);
                Assert.Equal(wanted, goal.Objectives[0].TextId);
                Assert.Equal(source.DescriptionId, BinaryPrimitives.ReadUInt32LittleEndian(patched.AsSpan(goal.RecordStart + 9)));
            }
        }

        // ---- the character-select looks ---------------------------------------------------------------------------

        /// <summary>
        /// The login server's looks come from the same item definitions the world sends: each record's slot, model and tint
        /// alias, the world-made outfits on top. The other server-made items have no Char_ model, so character select
        /// shows nothing for them, as before the step.
        /// </summary>
        [Fact]
        public void TheLoginServersLooks_AreTheItemDefinitions()
        {
            using var state = new DefinitionsStaticState(typeof(ItemAppearances));
            ItemAppearances.Load(Defs.Items);
            var outfits = LandmarkEmulator.Shared.Game.Cosmetics.Outfits.Select(o => o.Id).ToHashSet();
            foreach (ItemDefinitionRecord item in Defs.Items.InOrder)
            {
                ItemAppearances.Appearance look = ItemAppearances.Get(item.Id).Value;
                if (outfits.Contains(item.Id))
                    continue;
                Assert.Equal(new ItemAppearances.Appearance(item.EquipSlotId, item.ModelFile, item.TintAlias), look);
            }
            Assert.All(Defs.Items.InOrder.Skip(2885).Where(i => !outfits.Contains(i.Id)), i => Assert.False(i.ModelFile.StartsWith("Char_", StringComparison.Ordinal), $"item {i.Id}"));
            Assert.All(LandmarkEmulator.Shared.Game.Cosmetics.Outfits, o => Assert.Equal(o.ModelFile, ItemAppearances.Get(o.Id).Value.Model));
        }
    }
}
