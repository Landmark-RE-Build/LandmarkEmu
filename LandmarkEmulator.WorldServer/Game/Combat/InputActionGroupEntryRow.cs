// InputActionGroupEntryRow.cs: a row of the client's InputActionGroupEntries.txt as the Combat systems read it (step S10
// of the rework, docs/refactor-plan.md "Static data": the typed client-table reader, columns by header name).

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    /// <summary>
    /// One entry of an input action group (InputActionGroupEntries.txt): the columns WeaponAttacks (the attack kind of a
    /// cast id) and WeaponInputs (the slots an input system gives) read. Lenient: a missing or unreadable cell reads as 0,
    /// as the positional reader before it read it.
    /// </summary>
    [ClientTable("InputActionGroupEntries.txt", Lenient = true)]
    internal sealed class InputActionGroupEntryRow
    {
        public uint Id { get; set; }
        public uint GroupId { get; set; }
        /// <summary>The trigger: 9 basic, 10 power, 11 special attack (the other values are not attacks).</summary>
        public uint TriggerId { get; set; }
        /// <summary>1 = cast an ability (<see cref="ActionId"/>).</summary>
        public uint ActionType { get; set; }
        public uint ActionId { get; set; }
        /// <summary>0 for a combo follow-up (the client switches to it while the combo window is open).</summary>
        public uint DisplayOnTooltip { get; set; }
        public uint DisplayOrder { get; set; }
    }
}
