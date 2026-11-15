namespace LandmarkEmulator.WorldServer.Game.Construction
{
    /// <summary>
    /// Each model's ground footprint from the client's Resources/Models.txt: PATH_BLOCK_RADIUS (metres) and
    /// PATH_BLOCK_OFFSET_X/Y/Z, the area the model blocks for path finding. Used to keep arrivals out of tree trunks.
    /// Also each model's file name (MODEL_FILE_NAME), from which a tree's size is read (Gathering.TreeSize).
    /// </summary>
    public static partial class ModelFootprints
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();
        private static readonly Dictionary<uint, (float Radius, Vector3 Offset)> footprints = new();
        private static readonly Dictionary<uint, string> names = new();

        /// <summary>
        /// A row of the client's Models.txt as the server reads it (step S10 of the rework: the typed client-table reader,
        /// columns by header name, invariant numbers). Lenient: a number that does not read is 0, as the hand-written
        /// reader before it made it; the id is nullable and the last column is also read as text
        /// (<see cref="LastCell"/>), so a row with no id or too short for every column is told apart and skipped, as that
        /// reader skipped one.
        /// </summary>
        [ClientTable("Models.txt", Lenient = true)]
        private sealed class ModelRow
        {
            public uint? Id { get; set; }
            public string ModelFileName { get; set; }
            public float PathBlockRadius { get; set; }
            public float PathBlockOffsetX { get; set; }
            public float PathBlockOffsetY { get; set; }
            public float PathBlockOffsetZ { get; set; }
            /// <summary>The PATH_BLOCK_OFFSET_Z cell as text: null when the row ends before it.</summary>
            [ClientColumn("PATH_BLOCK_OFFSET_Z")]
            public string LastCell { get; set; }
        }

        public static void Load(string gameDirectory)
        {
            string folder = Path.Combine(gameDirectory ?? "", "Resources");
            string path = Path.Combine(folder, "Models.txt");
            if (!File.Exists(path))
            {
                log.Warn($"No {path}; model footprints unknown.");
                return;
            }
            ClientTable<ModelRow> table;
            try
            {
                table = ClientTable<ModelRow>.Load(folder);
            }
            catch (ClientTableException e)
            {
                log.Warn($"{path} unreadable ({e.Message}); model footprints unknown.");
                return;
            }
            // A later row of the same id replaces an earlier one.
            foreach (ModelRow row in table.Rows)
            {
                if (row.Id is not uint id || row.LastCell == null)
                    continue;
                names[id] = row.ModelFileName;
                if (row.PathBlockRadius > 0f)
                    footprints[id] = (row.PathBlockRadius, new Vector3(row.PathBlockOffsetX, row.PathBlockOffsetY, row.PathBlockOffsetZ));
            }
            log.Info($"{footprints.Count} model footprints.");
        }

        /// <summary>The model's blocking radius and its centre offset, or null when the model doesn't block.</summary>
        public static (float Radius, Vector3 Offset)? Of(uint model) =>
            footprints.TryGetValue(model, out var f) ? f : null;

        /// <summary>The model's file name (e.g. Biome_JaggedPine_Trees_DiamondPine_Large01.adr), or null when unknown.</summary>
        public static string NameOf(uint model) => names.GetValueOrDefault(model);
    }
}
