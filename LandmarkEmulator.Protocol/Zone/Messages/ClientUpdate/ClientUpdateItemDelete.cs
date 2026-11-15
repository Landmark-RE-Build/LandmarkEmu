// ClientUpdate 0x29 sub 0x4 (S→C): an item leaves the inventory (rewrite Phase 4 lane L5; a legacy-form model on the ClientUpdateItemDelete opcode before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClientUpdatePacketItemDelete, ClientUpdate 0x29 sub 4, S→C [P]. Layout: <c>{u64 item guid}</c>. Removes the item
    /// (by guid) from the player's inventory view: a stack used up, deleted, merged into another or expired from the
    /// overflow. Sent by the Player (Player.Items, through the EnqueueMessage alias), the fixtures (Props.Placement, lane
    /// L3) and the item systems (ItemTransfers, InventoryRequests, OverflowExpiry).
    /// </summary>
    [ZoneMessage(ZoneBase.ClientUpdate, ClientUpdateSub.ItemDelete, Direction.ToClient)]
    public sealed class ClientUpdateItemDelete : ZoneMessage
    {
        /// <summary>The item instance.</summary>
        public ulong Guid { get; set; }

        public override void Read(GamePacketReader reader) => Guid = reader.ReadU64();

        public override void Write(GamePacketWriter writer) => writer.WriteU64(Guid);
    }
}
