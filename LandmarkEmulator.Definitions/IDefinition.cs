// IDefinition.cs: the optional key contract of a definition entry (docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// A definition entry that names its own key (a composite key, or one that is not a single property). An entry type
    /// that does not implement it names its key property in <see cref="DefinitionKindAttribute.Key"/> instead.
    /// </summary>
    public interface IDefinition
    {
        /// <summary>The entry's key, unique within its kind ("3040", "herbalist"). Never null or empty.</summary>
        string Key { get; }
    }
}
