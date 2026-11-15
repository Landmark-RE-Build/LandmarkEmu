namespace LandmarkEmulator.WorldServer.Game.Combat
{
    /// <summary>
    /// Display names of calculated stats (CalculatedStatDefinitions.txt: ID, PARENT_STAT_ID, NAME, …, NAME_ID),
    /// e.g. 3 Harvesting Area, 12 Harvesting Damage, 13 Harvest Speed. Item tooltips carry the name text id with each stat.
    /// </summary>
    public static class StatNames
    {
        private static Dictionary<uint, uint> names;

        /// <summary>
        /// A row of the client's CalculatedStatDefinitions.txt as the server reads it (step S10 of the rework: the typed
        /// client-table reader, columns by header name). Lenient: an id that does not read is null, and NAME_ID stays
        /// text (null when the row ends before it), so the rows taken, the first of each id, and a name that does not
        /// read (0) are the positional reader's before it.
        /// </summary>
        [ClientTable("CalculatedStatDefinitions.txt", Lenient = true)]
        private sealed class CalculatedStatRow
        {
            public uint? Id { get; set; }
            [ClientColumn("NAME_ID")]
            public string NameIdCell { get; set; }
        }

        public static uint NameText(uint stat)
        {
            names ??= GameDataTables.Rows<CalculatedStatRow>().Where(r => r.NameIdCell != null && r.Id.HasValue)
                .GroupBy(r => r.Id.Value).ToDictionary(g => g.Key, g => uint.TryParse(g.First().NameIdCell, out uint n) ? n : 0u);
            return names.GetValueOrDefault(stat);
        }
    }
}
