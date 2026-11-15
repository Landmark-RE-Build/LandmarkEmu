namespace LandmarkEmulator.Database.World.Model
{
    /// <summary>
    /// One definition of this world (the <c>definition</c> table; docs/refactor-plan.md, "Static data"): the shipped
    /// document (<see cref="Baseline"/>) and the server owner's change to it (<see cref="Patch"/>, an RFC 7386 JSON merge
    /// patch). An upgrade of the shipped files replaces the baseline, so every field the owner did not touch takes the
    /// upgrade while the owner's fields keep winning. The world loads the effective documents at start (the definition
    /// store's database source); no game code reads this table.
    /// <para>Effective document: <see cref="DefinitionRowState.Added"/> → <see cref="Patch"/> (a whole document);
    /// <see cref="DefinitionRowState.Baseline"/> and <see cref="DefinitionRowState.Edited"/> → <see cref="Baseline"/>
    /// with <see cref="Patch"/> applied (no patch: the baseline); <see cref="DefinitionRowState.Removed"/> and
    /// <see cref="DefinitionRowState.Retired"/> → left out.</para>
    /// </summary>
    public class DefinitionModel
    {
        /// <summary>The kind id (<see cref="DefinitionKindModel.Kind"/>).</summary>
        public string Kind { get; set; } = "";
        /// <summary>The definition's key as text, unique in its kind ("3040", "herbalist").</summary>
        public string DefKey { get; set; } = "";
        /// <summary>The position in the kind: the shipped files' order (the wire order), then the rows outside the
        /// shipped baseline.</summary>
        public int SortOrder { get; set; }
        /// <summary>The shipped document (a JSON object), null for a row an admin added.</summary>
        public string Baseline { get; set; }
        /// <summary>Lower-case hex SHA-256 of the baseline's canonical JSON, null without a baseline.</summary>
        public string BaselineHash { get; set; }
        /// <summary>The admin's RFC 7386 merge patch over the baseline (a whole document for an added row), or null.</summary>
        public string Patch { get; set; }
        /// <summary>One of <see cref="DefinitionRowState"/>.</summary>
        public string State { get; set; } = DefinitionRowState.Baseline;
        /// <summary>A merge changed a field the patch also sets, or the shipped baseline dropped an edited row: an admin
        /// should look. Nothing is lost either way (the patch still wins).</summary>
        public bool Conflict { get; set; }
        /// <summary>The schema version of <see cref="Baseline"/> and <see cref="Patch"/>.</summary>
        public int SchemaVersion { get; set; }
        /// <summary>Who wrote the row last ("seed", "merge", "upgrade", an admin's name, "import:content").</summary>
        public string UpdatedBy { get; set; } = "";
        /// <summary>When the row was written last.</summary>
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>The states of a <see cref="DefinitionModel"/> row (the values of the <c>state</c> column).</summary>
    public static class DefinitionRowState
    {
        /// <summary>The shipped document; a patch, if any, is empty.</summary>
        public const string Baseline = "baseline";
        /// <summary>The shipped document with an admin's patch.</summary>
        public const string Edited = "edited";
        /// <summary>Added by an admin: the patch is the whole document.</summary>
        public const string Added = "added";
        /// <summary>Removed by an admin: left out of the world's definitions, and it stays removed across upgrades.</summary>
        public const string Removed = "removed";
        /// <summary>An unedited row the shipped baseline no longer has: left out; back to baseline when it returns.</summary>
        public const string Retired = "retired";

        /// <summary>Every state.</summary>
        public static readonly string[] All = [Baseline, Edited, Added, Removed, Retired];

        /// <summary>Whether a row in this state is part of the world's definitions.</summary>
        public static bool IsLoaded(string state) => state is Baseline or Edited or Added;
    }
}
