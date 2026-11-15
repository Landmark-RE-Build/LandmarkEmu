// StoreClientTableRuleTests.cs: the prop category tables the Showcase store reads through ClientTable<T> (step S10 of
// the rework, docs/refactor-plan.md "Static data"; lane L8) give the decoration groups the untyped row reader before
// them gave.
namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Step S10 moved Store's reading of PropCategory.txt, PropCategoryGroup.txt and PropCategoryPropMap.txt (the
    /// store's decoration groups, "Parent: Child") from the untyped row reader (columns by position) to the typed reader
    /// (columns by header name). Each test copies the lane's synthetic fixtures (Data/ClientTables/L8, never a copy of a
    /// client file: comment and blank lines, short rows, unreadable and padded cells, repeated ids) into a game data
    /// folder, runs the replaced code as it was (kept here as the reference) and the store's new one, and compares the
    /// two.
    /// </summary>
    public sealed class StoreClientTableRuleTests : IDisposable
    {
        private static readonly string[] Tables = { "PropCategory.txt", "PropCategoryGroup.txt", "PropCategoryPropMap.txt" };

        private readonly string folder = Path.Combine(Path.GetTempPath(), "lmemu-tests-" + Guid.NewGuid().ToString("N"));
        private readonly PropertyInfo shared = typeof(SharedConfiguration).GetProperty(nameof(SharedConfiguration.Configuration))!;
        private readonly object config;

        public StoreClientTableRuleTests()
        {
            Directory.CreateDirectory(folder);
            foreach (string table in Tables)
                File.Copy(Path.Combine(ClientTableFixtures.Folder("L8"), table), Path.Combine(folder, table));
            config = shared.GetValue(null);
            shared.GetSetMethod(true)!.Invoke(null, new object[] { new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = folder }).Build() });
        }

        public void Dispose()
        {
            shared.GetSetMethod(true)!.Invoke(null, new[] { config });
            try { Directory.Delete(folder, true); } catch (IOException) { }
        }

        /// <summary>The category names: text ids 0 and 106 have no text, as an unnamed category in the client data.</summary>
        private static string Text(uint id) => id == 0 || id == 106 ? "" : "N" + id;

        /// <summary>The untyped row reader before step S10 (EnvServer.Core GameDataFiles.Rows and U), as it was.</summary>
        private IEnumerable<string[]> OldRows(string fileName)
        {
            string path = Path.Combine(folder, fileName);
            if (!File.Exists(path))
                return Array.Empty<string[]>();
            return File.ReadLines(path).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('^')).ToList();
        }

        private static uint U(string[] row, int i) => i < row.Length && uint.TryParse(row[i], out uint v) ? v : 0;

        /// <summary>Store.Everything's prop categories before step S10, as they were.</summary>
        private Dictionary<uint, string> OldPropCategories()
        {
            var categoryName = OldRows("PropCategory.txt").ToDictionary(r => U(r, 0), r => Text(U(r, 1)));
            var parentOf = new Dictionary<uint, uint>();
            foreach (string[] r in OldRows("PropCategoryGroup.txt"))
                parentOf.TryAdd(U(r, 1), U(r, 0));
            var propCategory = new Dictionary<uint, string>();
            foreach (string[] r in OldRows("PropCategoryPropMap.txt"))
            {
                uint category = U(r, 1), prop = U(r, 2);
                string name = categoryName.GetValueOrDefault(category, "");
                if (parentOf.TryGetValue(category, out uint parent) && categoryName.TryGetValue(parent, out string parentName)
                    && parentName.Length > 0)
                    name = name.Length > 0 ? $"{parentName}: {name}" : parentName;
                if (name.Length > 0)
                    propCategory.TryAdd(prop, name);
            }
            return propCategory;
        }

        private static List<string> Lines(Dictionary<uint, string> categories) => categories.Select(e => $"{e.Key}={e.Value}").ToList();

        [Fact]
        public void PropCategories_AreTheGroupsTheOldReaderGave()
        {
            List<string> expected = Lines(OldPropCategories());
            // The fixture reaches every rule: a plain category, "Parent: Child", a child of an unnamed parent, a nameless
            // child of a named parent, a prop listed twice (the first wins), id 0 from an unreadable cell or a short row.
            Assert.Equal(new List<string>
            {
                "1001=N101", "1002=N101: N102", "1003=N101: N103", "1005=N105", "1006=N107", "0=N104: N107",
                "1009=N107: N104", "1010=N107: N104", "1011=N104: N107",
            }, expected);
            Assert.Equal(expected, Lines(Store.PropCategoriesForTests(Text)));
        }

        [Theory]
        [InlineData("PropCategory.txt")]
        [InlineData("PropCategoryGroup.txt")]
        [InlineData("PropCategoryPropMap.txt")]
        public void AMissingTable_GivesTheGroupsTheOldReaderGave(string missing)
        {
            File.Delete(Path.Combine(folder, missing));
            Assert.Equal(Lines(OldPropCategories()), Lines(Store.PropCategoriesForTests(Text)));
        }
    }
}
