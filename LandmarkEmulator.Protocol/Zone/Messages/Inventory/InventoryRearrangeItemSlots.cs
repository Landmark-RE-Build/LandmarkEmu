// Inventory 0x2D sub 0xE (C→S): the bag's "sort by" (rewrite Phase 4 lane L5; read by hand in InventoryHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InventoryPacketRearrangeItemSlots, Inventory 0x2D sub 0xE, C→S [P] (Lua ClientInventory.SetItemsToSlots, the bag's
    /// "sort by"). Layout: <c>{u32 container, u32 n, n × InventoryRearrangeSlotEntry}</c>. As the server always read it,
    /// entries are read while whole ones remain (a short list is not an error; what is left over is <see cref="Tail"/>), and
    /// the count on the wire is kept as it came, so the body writes back the same.
    /// Lenient: a body shorter than the container and the count is not read (<see cref="ZoneMessage.Truncated"/>, every
    /// byte in <see cref="Tail"/>) and the handler does nothing, as the old length check did.
    /// </summary>
    [ZoneMessage(ZoneBase.Inventory, InventorySub.RearrangeItemSlots, Direction.ToServer)]
    public sealed class InventoryRearrangeItemSlots : ZoneMessage
    {
        /// <summary>The count as it came (it can be more than the entries read); null for a model built in code.</summary>
        private uint? wireCount;

        /// <summary>The container sorted (the bag or the vault).</summary>
        public uint Container { get; set; }
        /// <summary>Where each item goes.</summary>
        public List<InventoryRearrangeSlotEntry> Entries { get; set; } = new();
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Entries = new List<InventoryRearrangeSlotEntry>();
            if (reader.BytesRemaining < 8)
                Truncated = true;
            else
            {
                Container = reader.ReadU32();
                uint count = reader.ReadU32();
                wireCount = count;
                for (uint i = 0; i < count && reader.BytesRemaining >= InventoryRearrangeSlotEntry.MinimumSize; i++)
                    Entries.Add(reader.ReadRecord<InventoryRearrangeSlotEntry>());
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(Container);
                writer.WriteU32(wireCount ?? (uint)Entries.Count);
                foreach (InventoryRearrangeSlotEntry entry in Entries)
                    entry.Write(writer);
            }
            writer.WriteBytes(Tail);
        }
    }
}
