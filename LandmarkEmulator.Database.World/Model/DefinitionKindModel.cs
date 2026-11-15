namespace LandmarkEmulator.Database.World.Model
{
    /// <summary>
    /// One definition kind of this world (the <c>definition_kind</c> table; docs/refactor-plan.md, "Static data", the
    /// world's definition tables): which shipped baseline its rows were last merged from. The definition seeder
    /// (LandmarkEmulator.Definitions, Seeding/DefinitionSeeder) writes it on the world's first start with the database
    /// source, and again whenever the shipped files of the kind change.
    /// </summary>
    public class DefinitionKindModel
    {
        /// <summary>The kind id ("items", "prop-base", ...): the id of its [DefinitionKind] attribute.</summary>
        public string Kind { get; set; } = "";
        /// <summary>The schema version of the kind's documents (its rows' baselines and patches are upgraded to it).</summary>
        public int SchemaVersion { get; set; }
        /// <summary>The shipped baseline version (manifest.json <c>baselineVersion</c>) the rows were last merged from.</summary>
        public string BaselineVersion { get; set; } = "";
        /// <summary>The kind hash of that baseline (lower-case hex SHA-256 of its canonical JSON): another hash in the
        /// shipped files starts a merge.</summary>
        public string BaselineHash { get; set; } = "";
        /// <summary>The kind's envelope as shipped (a JSON object, <c>{}</c> when the kind has none). Not editable: it
        /// holds the header fields of a replayed packet.</summary>
        public string Envelope { get; set; } = "{}";
        /// <summary>When the kind's rows were first written.</summary>
        public DateTime SeededAt { get; set; }
        /// <summary>When a shipped baseline was last merged (the first seed counts).</summary>
        public DateTime MergedAt { get; set; }
        /// <summary>Whether an admin may edit the rows (false for a read-only snapshot of a client table).</summary>
        public bool Editable { get; set; } = true;
    }
}
