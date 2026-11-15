// PacketCatalogTests.cs: the packet catalog docs/packets (the parser's `catalog` verb, LandmarkEmulator.Parser/
// ZoneCatalog.cs; docs/refactor-plan.md "Packet models") is what the generator writes from the models and their XML
// docs, names every model, and never prints a client address. A model or doc change fails here until the pages are
// regenerated: `dotnet run --project LandmarkEmulator.Parser -- catalog` from the repository root.

using CatalogFile = LandmarkEmulator.Parser.CatalogFile;
using ParserProgram = LandmarkEmulator.Parser.Parser;
using ZoneCatalog = LandmarkEmulator.Parser.ZoneCatalog;

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The committed docs/packets pages against <see cref="ZoneCatalog.Generate"/> (the check <c>catalog --check</c>
    /// runs), the verb's write and check on a scratch folder, and the content rules: every model of the registry has its
    /// section and its source file, and no page holds a client function or address (<see cref="ZoneCatalog.ClientReference"/>)
    /// or a reference into the private research notes (<see cref="ZoneCatalog.NoteReference"/>).
    /// </summary>
    public sealed class PacketCatalogTests
    {
        private static readonly Lazy<List<CatalogFile>> generated = new(() => ZoneCatalog.Generate(Repo.Root));

        private static string Folder => Repo.PathOf("docs", "packets");

        [Fact]
        public void TheCommittedCatalog_IsWhatTheGeneratorWrites()
        {
            List<string> problems = ZoneCatalog.Differences(generated.Value, Folder);
            Assert.True(problems.Count == 0, "docs/packets is out of date (" + string.Join(", ", problems)
                + "); run `dotnet run --project LandmarkEmulator.Parser -- catalog` from the repository root and commit the pages.");
        }

        [Fact]
        public void TheCheckVerb_PassesOnTheCheckout()
            => Assert.Equal(0, ParserProgram.Verb("catalog").RunArgs(new[] { "catalog", "--src", Repo.Root, "--check" }));

        /// <summary>The verb writes the pages, its check then passes; a changed page, a missing page and a stale
        /// generated page each fail the check, and a hand-written file beside them is left alone.</summary>
        [Fact]
        public void TheVerb_Writes_AndItsCheck_FindsEachDifference()
        {
            string root = Path.Combine(Path.GetTempPath(), "lmemu-catalog-" + Guid.NewGuid().ToString("N"));
            try
            {
                Func<string[], int> run = ParserProgram.Verb("catalog").RunArgs;
                string[] write = { "catalog", "--src", Repo.Root, "--out", root };
                string[] check = { "catalog", "--src", Repo.Root, "--out", root, "--check" };
                File.WriteAllText(Directory.CreateDirectory(root).FullName + "/recipe.md", "hand-written\n");

                Assert.Equal(0, run(write));
                Assert.Equal(0, run(check));
                Assert.Equal(generated.Value.Select(f => f.Name).Append("recipe.md").OrderBy(n => n, StringComparer.Ordinal).ToArray(),
                    Directory.GetFiles(root).Select(Path.GetFileName).OrderBy(n => n, StringComparer.Ordinal).ToArray());

                string page = Path.Combine(root, generated.Value[1].Name);
                string text = File.ReadAllText(page);
                File.WriteAllText(page, text + "edited\n");
                Assert.Equal(1, run(check));
                File.Delete(page);
                Assert.Equal(1, run(check));
                Assert.Equal(0, run(write));

                string stale = Path.Combine(root, "0xFFFF-Gone.md");
                File.WriteAllText(stale, ZoneCatalog.Marker + "\n# Gone\n");
                Assert.Equal(1, run(check));
                Assert.Equal(0, run(write));
                Assert.False(File.Exists(stale), "the write deletes a stale generated page");
                Assert.Equal("hand-written\n", File.ReadAllText(Path.Combine(root, "recipe.md")));
                Assert.Equal(0, run(check));

                Assert.Equal(2, run(new[] { "catalog", "--bogus" }));
            }
            finally
            {
                if (Directory.Exists(root))
                    Directory.Delete(root, recursive: true);
            }
        }

        /// <summary>Every model of the protocol's registry (new form and legacy form) has a section on its family's page,
        /// with the file it is declared in.</summary>
        [Fact]
        public void EveryModel_HasItsSection_AndItsSource()
        {
            Dictionary<string, string> pages = generated.Value.ToDictionary(f => f.Name, f => f.Text);
            List<ZoneCatalog.Entry> entries = ZoneCatalog.Entries();
            Assert.True(entries.Count >= 680, $"{entries.Count} models");
            Assert.Equal(ZoneMessageRegistry.Default.Keys.Count + ZoneMessageRegistry.Default.LegacyOpcodes.Count, entries.Count);
            Assert.All(entries, e =>
            {
                string page = pages[ZoneCatalog.PageName(e.Family)];
                Assert.Contains($"\n## {e.Type.Name}\n", page);
                Assert.Contains($"[{e.Type.Name}](#{e.Type.Name.ToLowerInvariant()})", page);
            });
            Assert.All(generated.Value, f => Assert.False(f.Text.Contains("Source not found", StringComparison.Ordinal), f.Name));
            Assert.Equal(pages.Count - 1, entries.Select(e => e.Family).Distinct().Count());
        }

        [Fact]
        public void NoPage_NamesAClientAddress()
            => Assert.All(generated.Value, f => Assert.False(ZoneCatalog.ClientReference.IsMatch(f.Text),
                $"{f.Name}: {ZoneCatalog.ClientReference.Match(f.Text).Value}"));

        [Fact]
        public void NoPage_NamesAPrivateNote()
            => Assert.All(generated.Value, f => Assert.False(ZoneCatalog.NoteReference.IsMatch(f.Text),
                $"{f.Name}: {ZoneCatalog.NoteReference.Match(f.Text).Value}"));

        [Fact]
        public void EveryPage_StartsWithTheMarker_AndTheIndexListsEveryFamily()
        {
            Assert.All(generated.Value, f => Assert.True(f.Text.StartsWith(ZoneCatalog.Marker + "\n", StringComparison.Ordinal), f.Name));
            Assert.Equal(ZoneCatalog.IndexFile, generated.Value[0].Name);
            string index = generated.Value[0].Text;
            Assert.All(ZoneFamilies.All.Keys, family => Assert.Contains($"| `0x{(ushort)family:X}` | ", index));
            Assert.All(generated.Value.Skip(1), f => Assert.Contains($"]({f.Name})", index));
        }

        /// <summary>The XML doc conversion: code, references, paragraphs and lists, and the client references left out.</summary>
        [Fact]
        public void TheDocs_BecomeMarkdown_WithoutTheClientReferences()
        {
            const string summary = "IgnoreAddPacket, 0x72 sub 2, S→C (0.695 reader FUN_140001000, 0.589 FUN_140002000) [P]. Layout:\n"
                + "<c>{u64 guid, str name}</c>. The answer to <see cref=\"CommandIgnoreRequest\"/>; see\n"
                + "<paramref name=\"x\"/> &lt;out&gt;.<para>Second (vtable 1446e10f0 and <c>a</c>) paragraph, called by FUN_142c351d0.</para>"
                + "<list type=\"bullet\"><item><b>One</b>: first.</item><item>Two.</item></list>";
            Assert.Equal("{u64 guid, str name}", ZoneCatalog.Layout(summary));
            Assert.Equal("IgnoreAddPacket, 0x72 sub 2, S→C [P]. Layout: `{u64 guid, str name}`. The answer to `CommandIgnoreRequest`; "
                + "see `x` &lt;out&gt;.\n\nSecond paragraph, called by a client function.\n- **One**: first.\n- Two.",
                ZoneCatalog.Prose(summary));
            Assert.Equal("{u32 n × {u64 a}}", ZoneCatalog.Layout("A list. <c>{u32 n × {u64 a}}</c>"));
            Assert.Null(ZoneCatalog.Layout("No layout here, only <c>code</c>."));
            Assert.Equal("ranges a client function.", ZoneCatalog.Redact("ranges FUN_1431a8000-1431b2000."));
            // Partly masked addresses, and paths into the private notes: in a group the group goes, outside one they are
            // replaced; repository paths (docs/...) stay.
            Assert.Equal("A command [P]: x.", ZoneCatalog.Redact("A command (0.695 command FUN_140001xxx) [P]: x."));
            Assert.Equal("a client function self branch.", ZoneCatalog.Redact("FUN_140001c.. self branch."));
            Assert.Equal("Layout `{u32}` (docs/unknowns.md).", ZoneCatalog.Redact("Layout `{u32}` (trace/0695/notes-695.md L3) (docs/unknowns.md)."));
            Assert.Equal("Seen in the research notes and the research notes.", ZoneCatalog.Redact("Seen in re/out/packet_ids.tsv and part_0001 ~123."));
            Assert.Equal("As the notes say.", ZoneCatalog.Redact("As the notes say (packets-695.md §8, agent-chat.md)."));
            Assert.Equal("Game/Store/Shop.cs and Network/Handlers stay.", ZoneCatalog.Redact("Game/Store/Shop.cs and Network/Handlers stay."));
        }
    }
}
