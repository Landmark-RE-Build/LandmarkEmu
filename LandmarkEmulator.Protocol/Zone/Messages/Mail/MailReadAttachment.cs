// One attachment of PacketMailReadMsgResponse (rewrite Phase 4, lane L1b; Game/Social/Mail.SendRead wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One attachment of <see cref="MailReadMsgResponse"/> (0.589 reader FUN_1432c6c60) [P]: <c>{u64 attachment id, u32 type,
    /// ...}</c>; type 2 = a full item record (the inventory's, 0.589 FUN_142b87110, without the login list's extra byte) so the
    /// reading window shows the real item; 6 = coins to take, 5 = coins to pay first (cash on delivery), both <c>{u32
    /// coins}</c> and shown in the coin pane. The server sends only these three; the attachment id is the slot + 1.
    /// </summary>
    public sealed class MailReadAttachment : IZoneRecord
    {
        public const uint ItemType = 2, CashOnDeliveryType = 5, CoinsType = 6;

        /// <summary>The slot + 1.</summary>
        public ulong Id { get; set; }

        /// <summary><see cref="ItemType"/>, <see cref="CoinsType"/> or <see cref="CashOnDeliveryType"/>.</summary>
        public uint Type { get; set; }

        /// <summary>Types 5 and 6: the coins.</summary>
        public uint Count { get; set; }

        /// <summary>Type 2: the item (its count is the count attached).</summary>
        public InventoryItem Item { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU64();
            Type = reader.ReadU32();
            if (Type != ItemType)
            {
                Count = reader.ReadU32();
                return;
            }
            Item = new InventoryItem();
            Item.Read(reader);
            if (Item.HasExtra)
            {
                // InventoryItem.Read took the login list's extra byte, which belongs to what follows the record here.
                reader.ReverseBytePosition(1);
                Item.Extra = new InventoryItem.ExtraData();
            }
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Id);
            writer.WriteU32(Type);
            if (Type != ItemType)
                writer.WriteU32(Count);
            else
                Item.WriteRecord(writer);
        }
    }
}
