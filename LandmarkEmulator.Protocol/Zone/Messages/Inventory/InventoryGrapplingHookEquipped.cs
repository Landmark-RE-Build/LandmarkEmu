// Inventory 0x2D sub 0x18 (S→C): the grappling hook flag of the zone-in burst (rewrite Phase 5 wave D1, lane L5; written
// by hand in Game/Sessions/ZoneIn.cs, lane L12's site, before: that site moves to this model in wave D2).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GrapplingHookEquipped, Inventory 0x2D sub 0x18, S→C (the client's Inventory dispatcher, 0.695 FUN_142f202e0, 0.589
    /// FUN_142e81590, case 0x18: one bool; the same in both builds) [P]. Layout: <c>{bool equipped}</c>. The client's
    /// packet-id tables do not list the family, so the sub is known from the dispatcher only. The server sends it once
    /// per zone-in with <c>true</c> (Game/Sessions/ZoneIn.ClientIsReady, a value copied from the live capture). What the
    /// client does with the flag beyond storing it is not traced yet.
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.GrapplingHookEquipped, Direction.ToClient)]
    public sealed class InventoryGrapplingHookEquipped : ZoneMessage
    {
        /// <summary>Whether the grappling hook is equipped (always true from the server).</summary>
        public bool Equipped { get; set; } = true;

        public override void Read(GamePacketReader reader) => Equipped = reader.ReadBool();

        public override void Write(GamePacketWriter writer) => writer.WriteBool(Equipped);
    }
}
