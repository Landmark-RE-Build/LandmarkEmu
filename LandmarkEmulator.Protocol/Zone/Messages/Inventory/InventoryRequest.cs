namespace LandmarkEmulator.Protocol.Zone.Messages
{
// The item locations and the move request the Inventory 0x2D models read (rewrite Phase 4 lane L5: the legacy
// SubRequest16 model InventoryRequest that this file was named after is retired; the family's new-form models and the
// [ZoneFamily] class InventoryHandler take every client packet of the family).
    /// <summary>
    /// Where an item is: owner type, inventory (container), slot, and an owner guid for some owner types.
    /// </summary>
    public struct ItemLocation
    {
        public uint OwnerType;
        public uint Container;
        public uint Slot;
        public ulong OwnerGuid;

        public static ItemLocation Read(GamePacketReader reader)
        {
            var location = new ItemLocation
            {
                OwnerType = reader.ReadUInt(),
                Container = reader.ReadUInt(),
                Slot = reader.ReadUInt()
            };
            if (((location.OwnerType - 2) & 0xFFFFFFFC) == 0 && location.OwnerType != 4)
                location.OwnerGuid = reader.ReadULong();
            return location;
        }

        /// <summary>Whether an owner guid follows (owner types 2, 3 and 5), as <see cref="Read"/> tests it.</summary>
        public bool HasOwnerGuid => ((OwnerType - 2) & 0xFFFFFFFC) == 0 && OwnerType != 4;

        /// <summary>The mirror image of <see cref="Read"/> (rewrite Phase 4 lane L5: the TransferItem models write it).</summary>
        public void Write(GamePacketWriter writer)
        {
            writer.Write(OwnerType);
            writer.Write(Container);
            writer.Write(Slot);
            if (HasOwnerGuid)
                writer.Write(OwnerGuid);
        }
    }

    /// <summary>
    /// Move (or use) an item: to, from, item guid (0 when it's implied by the source), quantity, swap.
    /// The destination comes first (the client checks the first location's container for space before sending). A
    /// slot of <see cref="AnySlot"/> means "wherever": as a source, find the item by guid; as a destination, the first
    /// free slot. A transfer onto its own location is what a double-click sends; using a tool from the action bar
    /// sends bag (any slot) → main hand.
    /// </summary>
    public class TransferItemRequest
    {
        public const uint AnySlot = uint.MaxValue;

        public ItemLocation Destination;
        public ItemLocation Source;
        public ulong ItemGuid;
        public uint Quantity;
        public bool Swap;

        public static TransferItemRequest Read(byte[] body) => Read(new GamePacketReader(body));

        /// <summary>Reads the move at the reader's place (the model <see cref="InventoryRequestTransferItem"/>).</summary>
        public static TransferItemRequest Read(GamePacketReader reader)
        {
            return new TransferItemRequest
            {
                Destination = ItemLocation.Read(reader),
                Source = ItemLocation.Read(reader),
                ItemGuid = reader.ReadULong(),
                Quantity = reader.ReadUInt(),
                Swap = reader.ReadBool()
            };
        }

        /// <summary>The mirror image of <see cref="Read(GamePacketReader)"/>.</summary>
        public void Write(GamePacketWriter writer)
        {
            Destination.Write(writer);
            Source.Write(writer);
            writer.Write(ItemGuid);
            writer.Write(Quantity);
            writer.Write(Swap);
        }
    }
}
