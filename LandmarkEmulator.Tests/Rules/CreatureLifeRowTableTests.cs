// CreatureLifeRowTableTests.cs: the creature health bar's Resources.txt Life rows read through ClientTable<T> (step S10 of
// the rework, docs/refactor-plan.md "Static data") are the rows the replaced index-based reader made.

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Step S10 moved Creatures.LifeRow (Game/Npc/Creatures.Network.cs) from the untyped row reader (GameDataFiles.Rows:
    /// cells 0, 1, 2 and 11 by index, U giving 0 for a missing cell or one that is no number) to a lenient row type read
    /// with <see cref="ClientTable{T}"/> (columns by header name). The synthetic table
    /// <c>Data/ClientTables/L10/Resources/Resources.txt</c> (the client's column names, made-up rows; never a copy of a
    /// client file) has the cases a reader can differ on: other names and types, maxima at and outside the limits, a
    /// maximum that is no number, a row too short for MAX_VALUE, a row without the trailing '^', a spaced cell, equal
    /// maxima, an id that is no number, a comment and a blank line. The replaced reader is kept here as the reference.
    /// </summary>
    public sealed class CreatureLifeRowTableTests
    {
        private static string Folder => Path.Combine(ClientTableFixtures.Folder("L10"), "Resources");

        private static uint U(string[] row, int i) => i < row.Length && uint.TryParse(row[i], out uint v) ? v : 0;

        /// <summary>The Life rows the replaced reader made (Creatures.LifeRow before step S10).</summary>
        private static List<(uint, uint)> OldLifeRows()
            => File.ReadLines(Path.Combine(Folder, "Resources.txt")).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('^'))
                .Where(r => U(r, 1) == CharacterResources.LifeType && U(r, 2) == 558897 && U(r, 11) > 0 && U(r, 11) < 100000)
                .Select(r => (U(r, 0), U(r, 11))).OrderBy(r => r.Item2).ToList();

        [Fact]
        public void LifeRows_AreTheOldReadersRows()
        {
            List<(uint, uint)> old = OldLifeRows();
            Assert.Equal(6, old.Count);
            IConfiguration configuration = SharedConfiguration.ConfigurationForTests;
            SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = Folder })
                .Build();
            try
            {
                Assert.Equal(old, Creatures.ReadLifeRows().Select(r => (r.Row, r.Max)).ToList());
            }
            finally
            {
                SharedConfiguration.ConfigurationForTests = configuration;
            }
        }
    }
}
