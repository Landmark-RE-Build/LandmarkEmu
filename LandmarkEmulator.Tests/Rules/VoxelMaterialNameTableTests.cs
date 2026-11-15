// VoxelMaterialNameTableTests.cs: the dev command matname's VoxelMaterials.txt rows read through ClientTable<T> (step
// S10 of the rework, docs/refactor-plan.md "Static data") are the rows the untyped line reader listed.

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Step S10 moved the dev command matname (Game/Operations/DevCommands.Terrain.cs) from splitting each line of
    /// VoxelMaterials.txt (cells 0, 1, 2 and 40 by index, rows shorter than 41 cells skipped) to the typed reader
    /// <see cref="ClientTable{T}"/> (columns by header name, cells as text). The synthetic table
    /// <c>Data/ClientTables/L12/VoxelMaterials.txt</c> (the client's column names, made-up rows; never a copy of a client
    /// file) has the cases a reader can differ on: a match by ID, by ARRAY_INDEX and by both, a matching row too short
    /// for ITEM_ID, a row of exactly 41 cells without the trailing '^', a spaced cell, an empty ITEM_ID, an id that is
    /// not a number, a comment and a blank line. The replaced reader is kept here as the reference.
    /// </summary>
    public sealed class VoxelMaterialNameTableTests
    {
        /// <summary>The rows matname listed before step S10: (ID, ARRAY_INDEX, NAME_STRING_ID, ITEM_ID) as text.</summary>
        private static List<(string, string, string, string)> OldReader(string folder, string n)
        {
            var rows = new List<(string, string, string, string)>();
            foreach (string row in File.ReadLines(Path.Combine(folder, "VoxelMaterials.txt")))
            {
                string[] f = row.Split('^');
                if (f.Length < 41 || (f[0] != n && f[1] != n))
                    continue;
                rows.Add((f[0], f[1], f[2], f[40]));
            }
            return rows;
        }

        [Theory]
        [InlineData("1", 3)]
        [InlineData("26", 2)]
        [InlineData("7", 1)]
        [InlineData("8", 0)]
        [InlineData("9", 0)]
        [InlineData("10", 1)]
        [InlineData("11", 1)]
        [InlineData("13", 1)]
        [InlineData("x", 1)]
        [InlineData("99", 0)]
        public void MaterialRows_AreTheRowsTheOldReaderListed(string n, int expected)
        {
            string folder = ClientTableFixtures.Folder("L12");
            List<(string, string, string, string)> old = OldReader(folder, n);
            Assert.Equal(expected, old.Count);
            Assert.Equal(old, DevCommands.MaterialRows(folder, n).Select(r => (r.Id, r.ArrayIndex, r.NameStringId, r.ItemId)).ToList());
        }
    }
}
