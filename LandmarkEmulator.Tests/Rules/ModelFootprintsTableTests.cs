// ModelFootprintsTableTests.cs: the client table Models.txt read through ClientTable<T> (step S10 of the rework,
// docs/refactor-plan.md "Static data") gives the footprints and names the hand-written reader before it gave.

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Step S10 moved Game/Construction/ModelFootprints from splitting Models.txt by position to the typed reader
    /// <see cref="ClientTable{T}"/> (columns by header name, invariant numbers). The synthetic table
    /// <c>Data/ClientTables/L7/Resources/Models.txt</c> (the client's column names, made-up rows; never a copy of a client
    /// file) has the cases a reader can differ on: comment and blank lines, short rows, an unreadable id, unreadable and
    /// empty numbers, a repeated id, an exponent, spaces, a comma decimal, a row without the trailing '^' and a negative
    /// id. The replaced reader is kept here as the reference; both run under a dot- and a comma-decimal machine culture.
    /// </summary>
    public sealed class ModelFootprintsTableTests : IDisposable
    {
        private readonly CultureInfo culture = CultureInfo.CurrentCulture;
        private readonly Dictionary<uint, string> savedNames = new(ModelFootprints.NamesForTests);
        private readonly Dictionary<uint, (float Radius, Vector3 Offset)> savedFootprints = new(ModelFootprints.FootprintsForTests);

        public void Dispose()
        {
            CultureInfo.CurrentCulture = culture;
            Restore(ModelFootprints.NamesForTests, savedNames);
            Restore(ModelFootprints.FootprintsForTests, savedFootprints);
        }

        private static void Restore<TValue>(Dictionary<uint, TValue> target, Dictionary<uint, TValue> saved)
        {
            target.Clear();
            foreach (KeyValuePair<uint, TValue> entry in saved)
                target[entry.Key] = entry.Value;
        }

        /// <summary>The reader ModelFootprints.Load had before step S10 (positions 0, 1 and 14-17, rows of 18 cells or more).</summary>
        private static (Dictionary<uint, string> Names, Dictionary<uint, (float Radius, Vector3 Offset)> Footprints) OldReader(string path)
        {
            var names = new Dictionary<uint, string>();
            var footprints = new Dictionary<uint, (float, Vector3)>();
            foreach (string line in File.ReadLines(path))
            {
                string[] f = line.Split('^');
                if (f.Length < 18 || !uint.TryParse(f[0], out uint id))
                    continue;
                float Parse(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0f;
                names[id] = f[1];
                float radius = Parse(f[14]);
                if (radius > 0f)
                    footprints[id] = (radius, new Vector3(Parse(f[15]), Parse(f[16]), Parse(f[17])));
            }
            return (names, footprints);
        }

        /// <summary>A float to the bit ("R"), so two readings compare exactly.</summary>
        private static string Text(float f) => f.ToString("R", CultureInfo.InvariantCulture);

        private static List<string> Lines(Dictionary<uint, string> names, Dictionary<uint, (float Radius, Vector3 Offset)> footprints)
            => names.OrderBy(n => n.Key).Select(n => $"{n.Key} name '{n.Value}'")
                .Concat(footprints.OrderBy(f => f.Key).Select(f => $"{f.Key} footprint {Text(f.Value.Radius)} "
                    + $"({Text(f.Value.Offset.X)}, {Text(f.Value.Offset.Y)}, {Text(f.Value.Offset.Z)})"))
                .ToList();

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void Models_GiveTheFootprintsTheOldReaderGave(string machineCulture)
        {
            string gameDirectory = ClientTableFixtures.Folder("L7");
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            var (oldNames, oldFootprints) = OldReader(Path.Combine(gameDirectory, "Resources", "Models.txt"));

            ModelFootprints.NamesForTests.Clear();
            ModelFootprints.FootprintsForTests.Clear();
            ModelFootprints.Load(gameDirectory);

            Assert.Equal(new uint[] { 10, 11, 13, 14, 15, 16, 17 }, oldNames.Keys.OrderBy(k => k).ToArray());
            Assert.Equal(Lines(oldNames, oldFootprints), Lines(ModelFootprints.NamesForTests, ModelFootprints.FootprintsForTests));
        }
    }
}
