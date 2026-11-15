// BarbershopTableTests.cs: the Crimson Parlor's client tables read through ClientTable<T> (step S10 of the rework,
// docs/refactor-plan.md "Static data") give what the replaced index-based reader gave.

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Step S10 moved Game/Characters/Barbershop.cs from the untyped row reader (GameDataFiles.Rows: cells by index, U / F
    /// giving 0 for a missing cell or one that is no number) to typed row types read with <see cref="ClientTable{T}"/>
    /// (columns by header name). The synthetic tables <c>Data/ClientTables/L10/ParlorTables/</c> (the client's column names,
    /// made-up rows; never a copy of a client file) have the cases a reader can differ on: rows too short for a column, a
    /// row without the trailing '^', cells that are no number, a negative id, spaced cells, repeated keys, comment and blank
    /// lines. The replaced reader is kept here as the reference, and both run on the same folder.
    /// </summary>
    public sealed class BarbershopTableTests
    {
        private static string Folder => Path.Combine(ClientTableFixtures.Folder("L10"), "ParlorTables");

        /// <summary>GameDataFiles.Rows as it read before step S10: the lines that are not empty and do not start with '#'.</summary>
        private static List<string[]> OldRows(string file)
            => File.ReadLines(Path.Combine(Folder, file)).Where(l => l.Length > 0 && !l.StartsWith('#')).Select(l => l.Split('^')).ToList();

        private static uint U(string[] row, int i) => i < row.Length && uint.TryParse(row[i], out uint v) ? v : 0;

        private static float F(string[] row, int i)
            => i < row.Length && float.TryParse(row[i], NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0f;

        /// <summary>The slot costs the replaced reader made (Barbershop.Costs before step S10).</summary>
        private static Dictionary<(uint, uint), (uint, uint)> OldCosts() => OldRows("CharCustomizationSlotCost.txt")
            .Where(r => r.Length > 5)
            .ToDictionary(r => (uint.Parse(r[2]), uint.Parse(r[3])), r => (uint.Parse(r[4]), uint.Parse(r[5])));

        /// <summary>The multipliers, equalities and presets the replaced reader made (Barbershop.EnsurePresets before step S10).</summary>
        private static (Dictionary<(uint, uint), float>, Dictionary<uint, HashSet<uint>>, Dictionary<(uint, uint), (uint, Dictionary<uint, uint>)>) OldPresetTables()
        {
            var multipliers = OldRows("CharCustOptionMult.txt").GroupBy(r => (U(r, 2), U(r, 3))).ToDictionary(g => g.Key, g => F(g.First(), 4));
            var equalities = OldRows("CharCreateOptionEqualities.txt").GroupBy(r => U(r, 1)).ToDictionary(g => g.Key, g => g.Select(r => U(r, 2)).ToHashSet());
            var optionSlot = OldRows("CharacterCreateOptions.txt").GroupBy(r => U(r, 0)).ToDictionary(g => g.Key, g => U(g.First(), 3));
            var selection = OldRows("CharacterCreateSelectionDefinitions.txt").GroupBy(r => U(r, 0)).ToDictionary(g => g.Key, g => U(g.First(), 1));
            var mapping = OldRows("CharacterPresetToSelectionMappingDefinitions.txt");
            var result = new Dictionary<(uint, uint), (uint, Dictionary<uint, uint>)>();
            foreach (string[] preset in OldRows("CharacterCreatePresetDefinitions.txt"))
            {
                var slots = new Dictionary<uint, uint>();
                foreach (string[] m in mapping.Where(m => U(m, 1) == U(preset, 0)))
                    if (selection.TryGetValue(U(m, 2), out uint option) && optionSlot.TryGetValue(option, out uint slot))
                        slots[slot] = option;
                result[(U(preset, 1), U(preset, 2))] = (U(preset, 3), slots);
            }
            return (multipliers, equalities, result);
        }

        /// <summary>Runs <paramref name="read"/> with GameDataPath pointed at the fixture folder.</summary>
        private static T WithFixtures<T>(Func<T> read)
        {
            IConfiguration configuration = SharedConfiguration.ConfigurationForTests;
            SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = Folder })
                .Build();
            try
            {
                return read();
            }
            finally
            {
                SharedConfiguration.ConfigurationForTests = configuration;
            }
        }

        private static string Show<TKey, TValue>(Dictionary<TKey, TValue> d, Func<TValue, string> value)
            => string.Join("; ", d.Select(e => $"{e.Key}={value(e.Value)}").OrderBy(s => s, StringComparer.Ordinal));

        [Fact]
        public void SlotCosts_AreTheOldReadersRows()
        {
            var old = OldCosts();
            Assert.Equal(3, old.Count);
            var typed = WithFixtures(Barbershop.ReadCosts);
            Assert.Equal(Show(old, v => v.ToString()), Show(typed, v => v.ToString()));
        }

        [Fact]
        public void PresetTables_AreTheOldReadersRows()
        {
            var (oldMultipliers, oldEqualities, oldPresets) = OldPresetTables();
            var (multipliers, equalities, presets) = WithFixtures(Barbershop.ReadPresetTables);
            Assert.Equal(5, oldMultipliers.Count);
            Assert.Equal(Show(oldMultipliers, v => v.ToString("R", CultureInfo.InvariantCulture)),
                Show(multipliers, v => v.ToString("R", CultureInfo.InvariantCulture)));
            Assert.Equal(Show(oldEqualities, v => string.Join(",", v.OrderBy(x => x))), Show(equalities, v => string.Join(",", v.OrderBy(x => x))));
            Assert.Equal(3, oldPresets.Count);
            Assert.Contains(oldPresets, p => p.Value.Item2.Count > 0);
            Assert.Equal(Show(oldPresets, v => v.Item1 + ":" + Show(v.Item2, x => x.ToString())),
                Show(presets, v => v.Profile + ":" + Show(v.Slots, x => x.ToString())));
        }
    }
}
