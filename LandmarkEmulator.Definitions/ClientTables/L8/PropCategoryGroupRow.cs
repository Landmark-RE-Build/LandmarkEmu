// PropCategoryGroupRow.cs: a row of the client table PropCategoryGroup.txt (which prop category sits inside which),
// read with ClientTable<T> (step S10 of docs/refactor-plan.md, "Static data"; lane L8: Economy/Store.cs).
namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// A prop category inside a parent category. Lenient, as the untyped row reader before it: a short row or an
    /// unreadable cell reads as 0.
    /// </summary>
    [ClientTable("PropCategoryGroup.txt", Lenient = true)]
    public sealed class PropCategoryGroupRow
    {
        public uint ParentPropCategoryId { get; set; }
        public uint PropCategoryId { get; set; }
    }
}
