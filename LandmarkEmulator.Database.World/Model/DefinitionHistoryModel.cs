namespace LandmarkEmulator.Database.World.Model
{
    /// <summary>
    /// One change of this world's definitions (the <c>definition_history</c> table, append-only; docs/refactor-plan.md,
    /// "Static data"): the seed or merge of a kind, a row the merge inserted, replaced, retired or flagged, a schema
    /// upgrade of a patch, an admin's edit. The seeder's merge report is written here as well as to the log.
    /// </summary>
    public class DefinitionHistoryModel
    {
        public ulong Id { get; set; }
        /// <summary>The kind id.</summary>
        public string Kind { get; set; } = "";
        /// <summary>The row's key, or "" for a change of the kind as a whole (a seed, a merge summary).</summary>
        public string DefKey { get; set; } = "";
        public DateTime ChangedAt { get; set; }
        /// <summary>Who made it ("seed", "merge", "upgrade", an admin's name, "import:content").</summary>
        public string ChangedBy { get; set; } = "";
        /// <summary>What happened ("seed", "merge", "insert", "baseline", "retire", "restore", "conflict", "upgrade", ...).</summary>
        public string Action { get; set; } = "";
        /// <summary>The row's document (or the kind's summary) before the change, null when there was none.</summary>
        public string OldData { get; set; }
        /// <summary>The same after the change, null when there is none.</summary>
        public string NewData { get; set; }
    }
}
