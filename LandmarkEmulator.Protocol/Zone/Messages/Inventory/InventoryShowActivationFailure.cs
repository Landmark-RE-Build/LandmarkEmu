// Inventory 0x2D sub 0x1E (S→C): an item use refused (rewrite Phase 4 lane L5; written by hand in Game/Items/ItemUses before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketShowActivationFailure, Inventory 0x2D sub 0x1E, S→C (vtable 1446e10f0), new in 0.695: the 0.589
    /// inventory reader FUN_142e81590 has no case 0x1E. Read by the 0.695 inventory dispatcher FUN_142f202e0 case 0x1E:
    /// <c>{u32 text id}</c> and nothing more (each field bounds-checked); the client shows the text in a modal box titled
    /// "Activation Failure" (Game/Items/ItemUses.Refuse).
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.ShowActivationFailure, Direction.ToClient)]
    public sealed class InventoryShowActivationFailure : ZoneMessage
    {
        /// <summary>The text shown.</summary>
        public uint TextId { get; set; }

        public override void Read(GamePacketReader reader) => TextId = reader.ReadU32();

        public override void Write(GamePacketWriter writer) => writer.WriteU32(TextId);
    }
}
