// DefinitionKindAttribute.cs: marks a type as one kind of static definition (docs/refactor-plan.md, "Static data").
// Kinds are found by this attribute (DefinitionKinds scans for it), so there is no central list to edit.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// How the entry order of a kind is used. The store keeps the file order in both cases and never re-sorts a kind by
    /// key on its own: an implicit sort would change wire bytes (the item login list, the achievement template offsets
    /// and the PropBase list are all sent in file order).
    /// </summary>
    public enum OrderMode
    {
        /// <summary>The order is meaningful (it is the wire order, or code depends on it). Tools never reorder.</summary>
        File = 0,

        /// <summary>The order carries no meaning (a lookup table). Kept as in the file all the same.</summary>
        Free = 1,
    }

    /// <summary>
    /// Declares a kind of definition: <c>[DefinitionKind("daily-goals", Key = nameof(Id))]</c>.
    ///
    /// <para><b>Where it goes.</b> On the entry type itself when that type lives in this project
    /// (<c>Kinds/&lt;Module&gt;/&lt;Kind&gt;.cs</c>). The wire records of the definitions that are sent to the client
    /// (the 0x4B item record, an achievement, a PropBase entry ...) live in <c>LandmarkEmulator.Protocol</c>
    /// (<c>Zone/Records/Definitions/</c>), which cannot see this attribute; such a kind is declared on a small class
    /// in this project instead, naming the record as <see cref="Entry"/>:
    /// <c>[DefinitionKind("items", Entry = typeof(ItemDefinitionRecord), Key = "Id")] internal static class ItemsKind { }</c>.</para>
    ///
    /// <para><b>Keys.</b> Every entry has a key, unique within its kind: the value of the property named by
    /// <see cref="Key"/> (numbers in invariant form, "3040"), or <see cref="IDefinition.Key"/> when the entry type
    /// implements it. A kind with neither is refused when the kinds are scanned.</para>
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class DefinitionKindAttribute : Attribute
    {
        /// <param name="kind">The kind id: kebab-case, unique (<c>items</c>, <c>prop-base</c>, <c>loot-creature-kills</c>).</param>
        public DefinitionKindAttribute(string kind) => Kind = kind;

        /// <summary>The kind id, as written in the files' <c>"kind"</c> field and the manifest.</summary>
        public string Kind { get; }

        /// <summary>
        /// The schema version the code reads (the files' <c>"schemaVersion"</c>). A change of an entry's fields bumps it
        /// and ships an upgrader for older documents; a file with another version is refused until then.
        /// </summary>
        public int Schema { get; set; } = 1;

        /// <summary>
        /// The name of the entry property that holds the natural key (<c>nameof(Id)</c>). Leave it unset when the entry
        /// type implements <see cref="IDefinition"/>.
        /// </summary>
        public string Key { get; set; }

        /// <summary>How the entry order is used (default <see cref="OrderMode.File"/>).</summary>
        public OrderMode Order { get; set; } = OrderMode.File;

        /// <summary>
        /// The entry type, when the attribute sits on a declaring class rather than on the entry type itself (a wire
        /// record from <c>LandmarkEmulator.Protocol</c>). Unset: the type carrying the attribute is the entry type.
        /// </summary>
        public Type Entry { get; set; }

        /// <summary>
        /// The type of the kind's envelope (<see cref="DefinitionFile.Envelope"/>), when it has one: the header fields of
        /// a replayed packet kept verbatim (PropBase's captured u64 and reply status). Unset: the kind has no envelope.
        /// Read typed with <see cref="DefinitionSet.GetEnvelope{TEnvelope}"/>; the generated schema describes it.
        /// </summary>
        public Type Envelope { get; set; }

        /// <summary>
        /// Lets the kind hold NaN and infinite floats (written as <c>{"$f32": "&lt;hex bits&gt;"}</c> so the exact bits
        /// survive). Off by default: a non-finite float is refused, in a file and when one is written. Only for wire
        /// records whose captured bytes really hold such values.
        /// </summary>
        public bool AllowNonFinite { get; set; }
    }
}
