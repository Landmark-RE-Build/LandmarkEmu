// ClientTableAttributes.cs: the attributes of the typed reader of the client's own tables (ClientTable<T>; tier B of
// docs/refactor-plan.md, "Static data"): which file a row type reads, and which header column a property takes.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// Marks a row type of a client table: <c>[ClientTable("Recipes.txt", Key = nameof(Id))]</c>. The file is one of
    /// the client's <c>Resources/*.txt</c> tables in the server's game data folder (never a copy in the repository).
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class ClientTableAttribute : Attribute
    {
        /// <param name="fileName">The table's file name (<c>Recipes.txt</c>).</param>
        public ClientTableAttribute(string fileName) => FileName = fileName;

        /// <summary>The table's file name.</summary>
        public string FileName { get; }

        /// <summary>
        /// The property that <see cref="ClientTable{T}.Get"/> looks rows up by (an integer column). The first row with a
        /// key wins, as the old table loader kept it. Unset: no key lookup.
        /// </summary>
        public string Key { get; set; }

        /// <summary>
        /// Read the way the untyped row reader of the terrain and game code reads (it gives a missing or unparsable
        /// number as 0 and a missing text as ""): a cell that does not parse, or a row too short for a column, gives the
        /// property's default. Off (strict, the way the typed table loader reads): such a cell is an error naming the
        /// file, line and column.
        /// </summary>
        public bool Lenient { get; set; }
    }

    /// <summary>
    /// The header column a property reads, when it is not the property name in upper snake case
    /// (<c>SortOrder</c> → <c>SORT_ORDER</c>, <c>Param1</c> → <c>PARAM1</c>; no '_' is put before a digit).
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class ClientColumnAttribute : Attribute
    {
        /// <param name="name">The column name as in the header, without the '#' and '*' marks (<c>FLOAT_1</c>).</param>
        public ClientColumnAttribute(string name) => Name = name;

        /// <summary>The column name.</summary>
        public string Name { get; }

        /// <summary>
        /// The column may be missing from the header (an older or newer client): the property then keeps its default.
        /// Without it a missing column is an error, so a renamed column is never read as zeros.
        /// </summary>
        public bool Optional { get; set; }
    }

    /// <summary>A property of a row type that no column fills.</summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class ClientColumnIgnoreAttribute : Attribute
    {
    }

    /// <summary>A client table that cannot be read as its row type: a bad header, a missing column, a bad cell.</summary>
    public sealed class ClientTableException : Exception
    {
        public ClientTableException(string message) : base(message) { }

        public ClientTableException(string message, Exception inner) : base(message, inner) { }
    }
}
