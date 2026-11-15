// Test seams (docs/refactor-plan.md, Part 1 step P0a): internal accessors over private state of Inventory
// that the tests read or replace. The test assembly sees internal members (InternalsVisibleTo in
// LandmarkEmulator.WorldServer.csproj).
//
// Why they exist: the tests used to reach this state by reflection, with the member name as a string. The server
// rework moves and renames such members, and a string lookup then fails only when the test runs. With these accessors
// the tests name the member at compile time: a step that moves the field re-points the accessor (one line here), or
// the tests stop compiling; never a silent run-time break.
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its field); game code never calls them.
// Adding them changed no existing method (checked with tools/refactor/IlCompare).
namespace LandmarkEmulator.WorldServer.Game.Inventory
{
    public partial class Inventory
    {
        /// <summary>The next item guid handed out (<c>nextItemGuid</c>; on a server it continues from the database's highest).</summary>
        internal static ulong NextItemGuidForTests { get => nextItemGuid; set => nextItemGuid = value; }

        /// <summary>Resource-bag slots by item definition (<c>resourceSlots</c>, from the client's tables; null until loaded).</summary>
        internal static Dictionary<uint, (uint Slot, uint Max)> ResourceSlotsForTests { get => resourceSlots; set => resourceSlots = value; }

        /// <summary>Cost multipliers by item definition (<c>costMultipliers</c>, from the client's tables; null until loaded).</summary>
        internal static Dictionary<uint, float> CostMultipliersForTests { get => costMultipliers; set => costMultipliers = value; }

        /// <summary>The equipped container's (equipment slot, slot number) pairs (<c>equippedSlots</c>; null until loaded).</summary>
        internal static HashSet<(uint EquipSlotId, uint SlotNumber)> EquippedSlotsForTests { get => equippedSlots; set => equippedSlots = value; }

        /// <summary>Equipment slot to equipped-container slot (<c>equipSlotToContainerSlot</c>; null until loaded).</summary>
        internal static Dictionary<uint, uint> EquipSlotToContainerSlotForTests { get => equipSlotToContainerSlot; set => equipSlotToContainerSlot = value; }
    }
}
