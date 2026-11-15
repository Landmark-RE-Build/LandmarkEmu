// PropCategoryRow.cs: a row of the client table PropCategory.txt (the builder's prop palette categories), read with
// ClientTable<T> (step S10 of docs/refactor-plan.md, "Static data"; lane L8: Economy/Store.cs, the store's decoration
// groups).
namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// A prop category: its id and the text id of its name. Lenient, as the untyped row reader before it: a short row
    /// or an unreadable cell reads as 0.
    /// </summary>
    [ClientTable("PropCategory.txt", Lenient = true)]
    public sealed class PropCategoryRow
    {
        public uint Id { get; set; }
        public uint NameId { get; set; }
    }
}
