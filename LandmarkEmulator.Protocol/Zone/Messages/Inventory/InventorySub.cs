// The sub-opcodes of the Inventory family 0x2D (rewrite Phase 4 lane L5; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of InventoryBase 0x2D (u16 sub) the server reads or sends. Written by hand, next to the family's
    /// messages: the client's packet-id tables do not list this family, so tools/refactor/zone_subs.py generates no
    /// <c>Zone/Subs/InventorySub.cs</c>. The names are the client's classes (InventoryPacket..., the research trace's family
    /// table); EquippedRemove (2) is the server's name, which the trace does not list.
    /// </summary>
    public static class InventorySub
    {
        public const uint EquippedRemove = 0x2;
        public const uint EquipByGuid = 0x3;
        public const uint EquipByItemRecord = 0x8;
        public const uint RequestDeleteItem = 0xB;
        public const uint ToggleAutoResupply = 0xD;
        public const uint RearrangeItemSlots = 0xE;
        public const uint ItemInstanceTooltipRequest = 0xF;
        public const uint ItemInstanceFullTooltipRequest = 0x10;
        public const uint ItemDefinitionTooltipRequest = 0x11;
        public const uint ItemTooltipReply = 0x12;
        public const uint ActivateItem = 0x15;
        public const uint RequestTransferItem = 0x16;
        public const uint SetSize = 0x17;
        /// <summary>Not in the client's id tables: the client's Inventory dispatcher case 0x18 (0.695 FUN_142f202e0).</summary>
        public const uint GrapplingHookEquipped = 0x18;
        public const uint TransferItemResponse = 0x19;
        public const uint LootNotification = 0x1A;
        public const uint RequestOverflowAbsorb = 0x1C;
        public const uint SetVoxelStorage = 0x1D;
        public const uint ShowActivationFailure = 0x1E;
    }
}
