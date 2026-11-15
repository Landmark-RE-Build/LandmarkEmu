// PropHelpWindowTableTests.cs: the client tables PropHelpWindow.txt and PropHelpWindowMapping.txt read through
// ClientTable<T> (step S10 of the rework, docs/refactor-plan.md "Static data") give the props with a Help button the
// untyped row reader before it gave.

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Step S10 moved Game/ClientUi/RightClickMenus.HasHelpWindow from GameDataFiles.Rows (cells by index, current-culture
    /// numbers) to the typed reader <see cref="ClientTable{T}"/> (columns by header name, invariant numbers). The
    /// synthetic tables <c>Data/ClientTables/L12/PropHelpWindow*.txt</c> (the client's column names, made-up rows; never a
    /// copy of a client file) have the cases a reader can differ on: comment and blank lines, short rows, unreadable,
    /// zero, negative, spaced and too big numbers, a repeated prop and a row without the trailing '^'. The replaced reader
    /// is kept here as the reference; both run under a dot- and a comma-decimal machine culture.
    /// </summary>
    public sealed class PropHelpWindowTableTests : IDisposable
    {
        private readonly CultureInfo culture = CultureInfo.CurrentCulture;

        public void Dispose() => CultureInfo.CurrentCulture = culture;

        /// <summary>GameDataFiles.Rows on a file: every non-empty line not starting with '#', split on '^'.</summary>
        private static List<string[]> OldRows(string path)
            => File.ReadLines(path).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('^')).ToList();

        /// <summary>GameDataFiles' U: the cell as a uint, 0 when missing or not a number.</summary>
        private static uint U(string[] row, int i) => i < row.Length && uint.TryParse(row[i], out uint v) ? v : 0;

        /// <summary>The reader HasHelpWindow had before step S10.</summary>
        private static HashSet<uint> OldReader(string folder)
        {
            var windows = OldRows(Path.Combine(folder, "PropHelpWindow.txt")).Select(r => U(r, 0)).Where(id => id != 0).ToHashSet();
            return OldRows(Path.Combine(folder, "PropHelpWindowMapping.txt"))
                .Where(r => windows.Contains(U(r, 2)) && U(r, 3) != 0)
                .Select(r => U(r, 3))
                .ToHashSet();
        }

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void HelpWindows_GiveThePropsTheOldReaderGave(string machineCulture)
        {
            string folder = ClientTableFixtures.Folder("L12");
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            HashSet<uint> old = OldReader(folder);
            Assert.Equal(new uint[] { 1001, 1003, 1004, 1005, 2899, 4294967295 }, old.OrderBy(p => p).ToArray());
            Assert.Equal(old.OrderBy(p => p).ToArray(), RightClickMenus.LoadHelpProps(folder).OrderBy(p => p).ToArray());
        }

        /// <summary>A folder without the tables: no Help buttons, as before.</summary>
        [Fact]
        public void MissingTables_GiveNoHelpProps()
            => Assert.Empty(RightClickMenus.LoadHelpProps(Path.Combine(ClientTableFixtures.Folder("L12"), "missing")));
    }
}
