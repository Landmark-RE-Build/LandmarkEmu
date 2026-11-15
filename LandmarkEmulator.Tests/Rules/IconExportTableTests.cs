// IconExportTableTests.cs: the client tables Images.txt and ImageSetMappings.txt read through ClientTable<T> (step S10
// of the rework, docs/refactor-plan.md "Static data") give the icon export the file names the untyped reader gave.

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Step S10 moved Game/Operations/IconExport's image tables from its own row reader (cells by index, current-culture
    /// numbers) to the typed reader <see cref="ClientTable{T}"/> (columns by header name, invariant numbers). The
    /// synthetic tables <c>Data/ClientTables/L12/Images.txt</c> and <c>ImageSetMappings.txt</c> (the client's column
    /// names, made-up rows; never a copy of a client file) have the cases a reader can differ on: comment, blank and
    /// whitespace-only lines, short rows, an empty file name, unreadable, negative, spaced and too big numbers, repeated
    /// image ids and set/type pairs, mixed case and spaced file names and a row without the trailing '^'. The replaced
    /// reader is kept here as the reference; both run for every preferred size under a dot- and a comma-decimal culture.
    /// </summary>
    public sealed class IconExportTableTests : IDisposable
    {
        private readonly CultureInfo culture = CultureInfo.CurrentCulture;

        public void Dispose() => CultureInfo.CurrentCulture = culture;

        /// <summary>IconExport's Table before step S10.</summary>
        private static IEnumerable<string[]> OldTable(string path)
            => File.ReadLines(path, Encoding.UTF8).Where(l => l.Trim().Length > 0 && !l.StartsWith('#')).Select(l => l.Split('^'));

        /// <summary>The selection IconExport.Export made before step S10.</summary>
        private static SortedDictionary<uint, string> OldReader(string images, int size)
        {
            var files = new Dictionary<uint, string>();
            foreach (string[] r in OldTable(Path.Combine(images, "Images.txt")))
                if (r.Length > 1 && uint.TryParse(r[0], out uint id))
                    files[id] = r[1];
            var bySet = new Dictionary<uint, Dictionary<uint, uint>>();
            foreach (string[] r in OldTable(Path.Combine(images, "ImageSetMappings.txt")))
                if (r.Length > 2 && uint.TryParse(r[0], out uint set) && uint.TryParse(r[1], out uint type) && uint.TryParse(r[2], out uint image))
                {
                    if (!bySet.TryGetValue(set, out Dictionary<uint, uint> types))
                        bySet[set] = types = new Dictionary<uint, uint>();
                    types[type] = image;
                }
            uint[] order = new[] { (uint)size }.Concat(new uint[] { 6, 5, 4, 7 }.Where(t => t != size)).ToArray();
            var wanted = new SortedDictionary<uint, string>();
            foreach ((uint set, Dictionary<uint, uint> types) in bySet)
                foreach (uint t in order)
                    if (types.TryGetValue(t, out uint image) && files.TryGetValue(image, out string name))
                    {
                        wanted[set] = name.Trim().ToLowerInvariant();
                        break;
                    }
            return wanted;
        }

        [Theory]
        [InlineData("en-US", 6)]
        [InlineData("en-US", 5)]
        [InlineData("en-US", 4)]
        [InlineData("en-US", 7)]
        [InlineData("en-US", 3)]
        [InlineData("de-DE", 6)]
        [InlineData("de-DE", 4)]
        public void ImageTables_GiveTheFilesTheOldReaderGave(string machineCulture, int size)
        {
            string folder = ClientTableFixtures.Folder("L12");
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            SortedDictionary<uint, string> old = OldReader(folder, size);
            Assert.True(old.Count >= 10, $"the fixture selects {old.Count} sets");
            Assert.Equal(old.ToArray(), IconExport.IconFiles(folder, size).ToArray());
        }

        /// <summary>The fixture's selection for the default size, so a fixture edit that makes both readers empty fails.</summary>
        [Fact]
        public void ImageTables_DefaultSize_PickTheExpectedFiles()
        {
            SortedDictionary<uint, string> files = IconExport.IconFiles(ClientTableFixtures.Folder("L12"), 6);
            Assert.Equal("icon_big_128.dds", files[1]);
            Assert.Equal("icon_mid_64.dds", files[2]);
            Assert.Equal("type_seven.dds", files[4]);
            Assert.Equal("icon_none_64.dds", files[5]);
            Assert.Equal("spaced name.png", files[6]);
            Assert.Equal("", files[7]);
            Assert.Equal("second_of_repeat.dds", files[9]);
            Assert.Equal("icon_mid_64.dds", files[12]);
            Assert.False(files.ContainsKey(8));
        }
    }
}
