// WorldClientTableTests.cs: the World lane's client-table reads through the shared readers (rewrite step S10, Phase 4
// lane L11; docs/refactor-plan.md, "Static data"): the old parse and the new one agree on synthetic fixtures
// (Data/ClientTables/L11/, made-up values in the client's header shapes, never a copy of a client file).

namespace LandmarkEmulator.Tests.Rules
{
    public sealed class WorldClientTableTests : IDisposable
    {
        private readonly CultureInfo culture = CultureInfo.CurrentCulture;

        public void Dispose() => CultureInfo.CurrentCulture = culture;

        /// <summary>
        /// The prop names the World spawns carry (NAME_STRING_ID by prop id: the Spire's props, the graveyards', the
        /// outposts', the landmarks', the underground portal crystals) are the same through the shared GameTables.PropDefs
        /// as through the old GameTable reader, on Data/ClientTables/L11/PropDefs.txt: a prop with a name, one with none,
        /// one with every column set, a repeated id (the first row is kept) and an id that is not in the table.
        /// </summary>
        [Fact]
        public void PropNames_ReadThroughGameTables_AreTheOldReadersNames()
        {
            string folder = ClientTableFixtures.Folder("L11");
            var old = new GameTable<PropDefEntry>(Path.Combine(folder, "PropDefs.txt"), true);
            IReadOnlyDictionary<Type, object> before = GameTables.SnapshotForTests();
            try
            {
                GameTables.UseForTests(KeyedClientTable<PropDefsRow>.Load(folder));
                uint[] ids = { 991_100, 991_101, 991_102, 991_199 };
                Assert.Equal(ids.Select(id => old.GetEntry(id)?.NameStringId ?? 0),
                    ids.Select(id => GameTables.PropDefs.GetEntry(id)?.NameStringId ?? 0));
                Assert.Equal(new uint[] { 701_100, 0, 701_102, 0 }, ids.Select(id => GameTables.PropDefs.GetEntry(id)?.NameStringId ?? 0));
            }
            finally
            {
                GameTables.RestoreForTests(before);
            }
        }

        /// <summary>The exception an action throws, or null.</summary>
        private static Exception Catch(Action action)
        {
            try
            {
                action();
                return null;
            }
            catch (Exception e)
            {
                return e;
            }
        }

        /// <summary>The cave property group reader Caves.Add had before step S10 (positions 0 and 1, rows of three cells or more).</summary>
        private static Dictionary<uint, uint> OldCavePropertyGroups(string gameDirectory)
        {
            var propertyGroups = new Dictionary<uint, uint>();
            string groupFile = Path.Combine(gameDirectory, "Resources", "VoxelLayerPropertyGroups.txt");
            if (File.Exists(groupFile))
                foreach (string line in File.ReadLines(groupFile))
                {
                    string[] f = line.Split('^');
                    if (f.Length >= 3 && uint.TryParse(f[0], out uint id) && uint.TryParse(f[1], out uint biome))
                        propertyGroups[id] = biome;
                }
            return propertyGroups;
        }

        /// <summary>The cave property group reader WarpNetwork.ReadCrystals had before step S10 (positions 0-2, strict numbers).</summary>
        private static Dictionary<uint, (uint Biome, int Tier)> OldWarpGroups(string gameDirectory)
        {
            var read = new Dictionary<uint, (uint Biome, int Tier)>();
            foreach (string line in File.ReadLines(Path.Combine(gameDirectory, "Resources", "VoxelLayerPropertyGroups.txt")))
            {
                string[] f = line.Split('^');
                if (f.Length >= 3 && uint.TryParse(f[0], out uint id))
                    read[id] = (uint.Parse(f[1]), int.Parse(f[2]));
            }
            return read;
        }

        private static Dictionary<uint, uint> NewCavePropertyGroups(string gameDirectory)
        {
            var groups = new Dictionary<uint, uint>();
            Caves.ReadPropertyGroups(gameDirectory, groups);
            return groups;
        }

        /// <summary>
        /// VoxelLayerPropertyGroups.txt through ClientTable&lt;T&gt; gives the cavern biomes (Caves) and the portal crystals'
        /// biomes and tiers (WarpNetwork) the line readers gave, under a dot- and a comma-decimal machine culture, on
        /// Data/ClientTables/L11/Resources/VoxelLayerPropertyGroups.txt: a comment and a blank line, a row too short, an
        /// unreadable and a negative id, spaces around the cells, a repeated id (the later row wins), a row without the
        /// trailing '^'. On BadCells/ (an unreadable biome, an empty tier) Caves skips the bad biome and WarpNetwork throws
        /// the same exception; with no file Caves has no groups and WarpNetwork throws the same exception.
        /// </summary>
        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void PropertyGroups_ReadThroughClientTable_AreTheOldReadersGroups(string machineCulture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            string folder = ClientTableFixtures.Folder("L11");
            string bad = Path.Combine(folder, "BadCells");
            string none = Path.Combine(folder, "NoSuchFolder");

            Dictionary<uint, uint> caves = NewCavePropertyGroups(folder);
            Assert.Equal(OldCavePropertyGroups(folder).OrderBy(g => g.Key), caves.OrderBy(g => g.Key));
            Assert.Equal(new uint[] { 2, 3, 6, 7 }, caves.Keys.OrderBy(k => k).ToArray());
            Assert.Equal(11u, caves[3]);
            Dictionary<uint, (uint Biome, int Tier)> warp = WarpNetwork.ReadGroups(folder);
            Assert.Equal(OldWarpGroups(folder).OrderBy(g => g.Key), warp.OrderBy(g => g.Key));
            Assert.Equal((43u, -1), warp[7]);

            Assert.Equal(OldCavePropertyGroups(bad).OrderBy(g => g.Key), NewCavePropertyGroups(bad).OrderBy(g => g.Key));
            Assert.Equal(new uint[] { 2, 9 }, NewCavePropertyGroups(bad).Keys.OrderBy(k => k).ToArray());
            Exception oldBad = Catch(() => OldWarpGroups(bad)), newBad = Catch(() => WarpNetwork.ReadGroups(bad));
            Assert.IsType<FormatException>(oldBad);
            Assert.Equal(oldBad.GetType(), newBad?.GetType());

            Assert.Empty(NewCavePropertyGroups(none));
            Exception oldNone = Catch(() => OldWarpGroups(none)), newNone = Catch(() => WarpNetwork.ReadGroups(none));
            Assert.True(oldNone is IOException, oldNone?.GetType().Name);
            Assert.Equal(oldNone.GetType(), newNone?.GetType());
        }

        /// <summary>
        /// The cells Landscapes.Load took from each StaticZoneData row before step S10 (rows of 14 cells or more with an
        /// id: positions 3, 4, 5, 8-13 and the IS_NEWBIE_ZONE test on 14), in file order.
        /// </summary>
        private static List<string> OldStaticZones(string table)
        {
            static bool NewbieColumn(string[] f) => f.Length > 14 && f[14].Trim() == "1";
            var rows = new List<string>();
            foreach (string line in File.ReadLines(table))
            {
                string[] f = line.Split('^');
                if (f.Length < 14 || !uint.TryParse(f[0], out uint id))
                    continue;
                rows.Add(string.Join("|", id, f[3], f[4], f[5], f[8], f[9], f[10], f[11], f[12], f[13], NewbieColumn(f)));
            }
            return rows;
        }

        private static List<string> NewStaticZones(string table) =>
            Landscapes.ReadStaticZones(table).Select(r => string.Join("|", r.Id, r.NameId, r.Description, r.ContinentId,
                r.GeometryOffsetX, r.GeometryOffsetY, r.GeometryOffsetZ, r.ZoneExtentsX, r.ZoneExtentsY, r.ZoneExtentsZ, r.NewbieZone)).ToList();

        /// <summary>
        /// StaticZoneData.txt through ClientTable&lt;T&gt; gives Landscapes.Load the rows and cells the line reader gave
        /// (the cells stay text, parsed where they are used as before), under a dot- and a comma-decimal machine culture,
        /// on Data/ClientTables/L11/Resources/StaticZoneData.txt (a comment and a blank line, a short row, an unreadable and
        /// a negative id, a row without its IS_NEWBIE_ZONE cell, a spaced newbie flag, an unreadable continent, a repeated
        /// id, empty cells) and on NoNewbieColumn/ (a header without IS_NEWBIE_ZONE, a row without the trailing '^').
        /// </summary>
        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void StaticZones_ReadThroughClientTable_AreTheOldReadersRows(string machineCulture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            string table = Path.Combine(ClientTableFixtures.Folder("L11"), "Resources", "StaticZoneData.txt");
            string older = Path.Combine(ClientTableFixtures.Folder("L11"), "NoNewbieColumn", "Resources", "StaticZoneData.txt");

            List<string> rows = NewStaticZones(table);
            Assert.Equal(OldStaticZones(table), rows);
            Assert.Equal(new[] { "900", "901", "904", "905", "906", "900", "907" }, rows.Select(r => r.Split('|')[0]));
            Assert.Equal(new[] { "False", "True", "False", "True", "False", "True", "False" }, rows.Select(r => r.Split('|')[^1]));
            Assert.Equal(OldStaticZones(older), NewStaticZones(older));
            Assert.Equal(2, NewStaticZones(older).Count);
        }

        /// <summary>The Models.txt reader ProceduralPlacement.ModelFile had before step S10 (positions 0 and 1, rows of two cells or more).</summary>
        private static Dictionary<uint, string> OldModelFiles(string path)
        {
            var modelFiles = new Dictionary<uint, string>();
            foreach (string line in File.ReadLines(path))
            {
                string[] f = line.Split('^');
                if (f.Length > 1 && uint.TryParse(f[0], out uint id))
                    modelFiles[id] = f[1];
            }
            return modelFiles;
        }

        /// <summary>
        /// Models.txt through ClientTable&lt;T&gt; gives the procedural placement the model file names the line reader gave,
        /// under a dot- and a comma-decimal machine culture, on Data/ClientTables/L11/Resources/Models.txt (a comment and a
        /// blank line, a row of one cell, an unreadable and a negative id, a spaced id, an empty name, a repeated id: the
        /// later row wins, a row without the trailing '^'); a missing file throws the same exception.
        /// </summary>
        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void ModelFiles_ReadThroughClientTable_AreTheOldReadersNames(string machineCulture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            string path = Path.Combine(ClientTableFixtures.Folder("L11"), "Resources", "Models.txt");
            var files = new Dictionary<uint, string>();
            ProceduralPlacement.ReadModelFiles(path, files);
            Assert.Equal(OldModelFiles(path).OrderBy(m => m.Key), files.OrderBy(m => m.Key));
            Assert.Equal(new uint[] { 20, 21, 23, 24, 25 }, files.Keys.OrderBy(k => k).ToArray());
            Assert.Equal("Biome_Synthetic_Trees_Fir02.adr", files[20]);

            string missing = Path.Combine(ClientTableFixtures.Folder("L11"), "Resources", "NoSuchModels.txt");
            Exception oldMissing = Catch(() => OldModelFiles(missing));
            Exception newMissing = Catch(() => ProceduralPlacement.ReadModelFiles(missing, new Dictionary<uint, string>()));
            Assert.IsType<FileNotFoundException>(oldMissing);
            Assert.Equal(oldMissing.GetType(), newMissing?.GetType());
            Assert.Equal(oldMissing.Message, newMissing.Message);
        }

        /// <summary>The gameData row reader ProceduralPlacement had before step S10 (the "#*" header line names the columns).</summary>
        private static List<Dictionary<string, string>> OldTable(string gameData, string name)
        {
            var rows = new List<Dictionary<string, string>>();
            string[] header = null;
            foreach (string line in File.ReadLines(Path.Combine(gameData, name)))
            {
                if (line.StartsWith("#*"))
                {
                    header = line[2..].Split('^');
                    continue;
                }
                if (line.Length == 0 || line[0] == '#' || header == null)
                    continue;
                string[] f = line.Split('^');
                var row = new Dictionary<string, string>();
                for (int i = 0; i < header.Length && i < f.Length; i++)
                    row[header[i]] = f[i];
                rows.Add(row);
            }
            return rows;
        }

        private static float OldF(Dictionary<string, string> row, string column) =>
            row.TryGetValue(column, out string s) && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0f;

        private static int OldI(Dictionary<string, string> row, string column) =>
            row.TryGetValue(column, out string s) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : 0;

        /// <summary>A cell as text: an int as is, a float to the bit ("R"), a text cell with "" for none (as the callers use it).</summary>
        private static string Cell(object value) => value switch
        {
            float f => f.ToString("R", CultureInfo.InvariantCulture),
            null => "",
            _ => Convert.ToString(value, CultureInfo.InvariantCulture),
        };

        /// <summary>
        /// One table both ways, row by row: the old reader's I / F / text value of each column the old code read, and the
        /// row type's property of that column. The row type must map exactly those columns.
        /// </summary>
        private static void AssertSameRows<T>(string gameData, params string[] oldColumns) where T : class, new()
        {
            PropertyInfo[] properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
            Assert.Equal(oldColumns.OrderBy(c => c), properties.Select(p => ClientTableNames.ToColumnName(p.Name)).OrderBy(c => c));
            string file = ClientTable<T>.DeclaredFileName;
            List<string> old = OldTable(gameData, file).Select(row => string.Join("|", oldColumns.Select(column =>
            {
                Type type = properties.Single(p => ClientTableNames.ToColumnName(p.Name) == column).PropertyType;
                return type == typeof(float) ? Cell(OldF(row, column))
                    : type == typeof(int) ? Cell(OldI(row, column))
                    : row.GetValueOrDefault(column, "");
            }))).ToList();
            List<string> now = ProceduralPlacement.Rows<T>(gameData).Select(row => string.Join("|", oldColumns.Select(column =>
                Cell(properties.Single(p => ClientTableNames.ToColumnName(p.Name) == column).GetValue(row))))).ToList();
            Assert.NotEmpty(old);
            Assert.Equal(old, now);
        }

        /// <summary>
        /// The procedural placement set tables and the VoxelBiomes / VoxelMaterials tables through ClientTable&lt;T&gt; give
        /// the values the row reader gave (I / F: an
        /// invariant number, 0 when it does not read or the row ends before it; MASK "" when missing), under a dot- and a
        /// comma-decimal machine culture, on Data/ClientTables/L11/GameDataTables/ (comment and blank lines, short rows,
        /// unreadable and empty numbers, an exponent, a comma decimal, spaces, a negative id, a repeated id, rows without
        /// the trailing '^'); a missing table throws the same exception.
        /// </summary>
        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void PlacementSets_ReadThroughClientTable_AreTheOldReadersValues(string machineCulture)
        {
            CultureInfo.CurrentCulture = new CultureInfo(machineCulture);
            string gameData = Path.Combine(ClientTableFixtures.Folder("L11"), "GameDataTables");
            AssertSameRows<ProceduralPlacement.SetEntityRow>(gameData, "ID", "PROP_ID", "SPAWN_CHANCE", "MAX_SPAWNS", "OFFSET_X",
                "OFFSET_Y", "OFFSET_Z", "OFFSET_HEADING", "OFFSET_PITCH", "OFFSET_ROLL", "SCALE");
            AssertSameRows<ProceduralPlacement.SetLinkRow>(gameData, "SETS_ID", "SET_ENTITIES_ID");
            AssertSameRows<ProceduralPlacement.SetMaterialRow>(gameData, "SET_ID", "MATERIAL_ID", "SOIL_SUITABILITY");
            AssertSameRows<ProceduralPlacement.SetRow>(gameData, "ID", "PLACEMENT_DATA_GROUP_ID", "BIOME_ID", "MIN_SITE_ANGLE",
                "MAX_SITE_ANGLE", "MIN_SITE_ALTITUDE", "MAX_SITE_ALTITUDE", "MAX_SPAWNS", "MIN_RESPAWN_MINUTES", "MAX_RESPAWN_MINUTES",
                "MIN_OFFSET_X", "MIN_OFFSET_Y", "MIN_OFFSET_Z", "MAX_OFFSET_X", "MAX_OFFSET_Y", "MAX_OFFSET_Z", "MIN_OFFSET_HEADING",
                "MAX_OFFSET_HEADING", "MIN_OFFSET_PITCH", "MAX_OFFSET_PITCH", "MIN_OFFSET_ROLL", "MAX_OFFSET_ROLL", "MIN_SCALE",
                "MAX_SCALE", "AVERAGE_DISTANCE", "MINIMUM_DISTANCE", "ORIENT_TO_SURFACE", "MASK", "MASK_SCALE", "ENCROACHMENT_PRIORITY");
            Assert.Equal(new[] { "Synthetic_Mask01.bmp", "", "", "" },
                ProceduralPlacement.Rows<ProceduralPlacement.SetRow>(gameData).Select(r => r.Mask ?? ""));
            AssertSameRows<ProceduralPlacement.BiomeRow>(gameData, "ID", "NAME", "BIOME_TYPE_ID");
            AssertSameRows<ProceduralPlacement.MaterialRow>(gameData, "ID", "ARRAY_INDEX");
            Assert.Equal(new[] { "Synthetic_Desert_Large_001", "OLD_Synthetic", "", "", "Synthetic_Repeated" },
                ProceduralPlacement.Rows<ProceduralPlacement.BiomeRow>(gameData).Select(r => r.Name ?? ""));

            string none = Path.Combine(gameData, "NoSuchFolder");
            Exception oldNone = Catch(() => OldTable(none, "ProceduralPlacementSets.txt"));
            Exception newNone = Catch(() => ProceduralPlacement.Rows<ProceduralPlacement.SetRow>(none));
            Assert.True(oldNone is IOException, oldNone?.GetType().Name);
            Assert.Equal(oldNone.GetType(), newNone?.GetType());
        }
    }
}
