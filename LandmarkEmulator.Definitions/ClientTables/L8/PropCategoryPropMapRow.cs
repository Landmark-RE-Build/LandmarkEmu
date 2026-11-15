// PropCategoryPropMapRow.cs: a row of the client table PropCategoryPropMap.txt (which props a prop category lists),
// read with ClientTable<T> (step S10 of docs/refactor-plan.md, "Static data"; lane L8: Economy/Store.cs).
namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// A prop (its PropDefs id, the client's PROP_NPC_ID column) listed in a prop category. Lenient, as the untyped row
    /// reader before it: a short row or an unreadable cell reads as 0.
    /// </summary>
    [ClientTable("PropCategoryPropMap.txt", Lenient = true)]
    public sealed class PropCategoryPropMapRow
    {
        public uint Id { get; set; }
        public uint PropCategoryId { get; set; }
        public uint PropNpcId { get; set; }
    }
}
