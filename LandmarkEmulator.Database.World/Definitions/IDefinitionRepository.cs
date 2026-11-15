// IDefinitionRepository.cs: how the definition store reads and writes this world's definition tables
// (docs/refactor-plan.md, "Static data" and "Project references"). The interface lives here, not in
// LandmarkEmulator.Definitions, so this project never needs to know the definition kinds; Definitions uses it.

namespace LandmarkEmulator.Database.World
{
    /// <summary>
    /// The world's definition tables (<c>definition_kind</c>, <c>definition</c>, <c>definition_history</c>) as the
    /// definition seeder and the database source see them. Rows are plain models; the JSON in them is text this layer
    /// never parses. Implementations: <see cref="WorldDefinitionRepository"/> (the world database) and an in-memory one
    /// in the tests.
    /// </summary>
    public interface IDefinitionRepository
    {
        /// <summary>What the repository reads, for log lines ("world database lmemu_world_1").</summary>
        string Description { get; }

        /// <summary>Every kind row, ordered by kind id (ordinal).</summary>
        IReadOnlyList<DefinitionKindModel> Kinds();

        /// <summary>The kind row, or null when the kind was never seeded.</summary>
        DefinitionKindModel Kind(string kind);

        /// <summary>A kind's rows, in <see cref="DefinitionModel.SortOrder"/> order (then by key, ordinal).</summary>
        IReadOnlyList<DefinitionModel> Rows(string kind);

        /// <summary>A kind's history (or one row's when <paramref name="defKey"/> is given), oldest first.</summary>
        IReadOnlyList<DefinitionHistoryModel> History(string kind, string defKey = null);

        /// <summary>
        /// Writes one kind's change in one transaction: the kind row (inserted or replaced), every row of
        /// <see cref="DefinitionKindChange.Rows"/> (inserted or replaced by kind and key) and the history entries
        /// (appended). Either all of it is written or none.
        /// </summary>
        void Save(DefinitionKindChange change);
    }

    /// <summary>One kind's writes for <see cref="IDefinitionRepository.Save"/>.</summary>
    public sealed class DefinitionKindChange
    {
        /// <summary>The kind row as it is to be stored (its <see cref="DefinitionKindModel.Kind"/> names the kind).</summary>
        public DefinitionKindModel Kind { get; init; }

        /// <summary>Rows to insert or replace (every one of <see cref="Kind"/>'s kind).</summary>
        public List<DefinitionModel> Rows { get; } = new();

        /// <summary>History entries to append.</summary>
        public List<DefinitionHistoryModel> History { get; } = new();
    }
}
