// IDefinitionSource.cs: where definition sets come from (docs/refactor-plan.md, "Static data"): the files
// (FileDefinitionSource) or, later, the world database with the server owner's edits.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// A place definition sets are loaded from. The files are the baseline, used by tests, the parser, the auth server
    /// and a server running without the definitions database; the database source (the world's effective documents:
    /// baseline plus the owner's patches) implements the same interface. A load either returns complete, validated
    /// sets or throws <see cref="DefinitionException"/>.
    /// </summary>
    public interface IDefinitionSource
    {
        /// <summary>What this source reads, for log lines ("files data/definitions (+ overlay ...)").</summary>
        string Description { get; }

        /// <summary>The kinds this source declares (the registry it reads entries with).</summary>
        DefinitionKinds Kinds { get; }

        /// <summary>Whether the source has data for this kind.</summary>
        bool Has(string kind);

        /// <summary>The set of a kind; throws when the source has no data for it.</summary>
        DefinitionSet Load(DefinitionKindInfo kind);

        /// <summary>The set of every declared kind the source has data for, ordered by kind id.</summary>
        IReadOnlyList<DefinitionSet> LoadAll();
    }
}
