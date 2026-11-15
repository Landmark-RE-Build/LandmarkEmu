// One attachment of PacketMailComposeRequest (rewrite Phase 4, lane L1b; Game/Social/Mail.ReadCompose read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One attachment of <see cref="MailComposeRequest"/> (0.589 writer FUN_143581400) [P]: <c>{u64 id, u32 type, ...}</c>;
    /// type 1 = <c>{u64 item guid, u32 count, u32 definition, u32}</c>, a bag item, or coins when the guid is 0 (count = the
    /// coins); type 5 = <c>{u32 coins asked on delivery}</c> (the compose window's coin pane: send money / cash on
    /// delivery). The layout of any other type is not known: nothing after its type is read (<see cref="IsKnown"/>), and
    /// the compose's read stops there. The id and the type-1 entry's last u32 are not used by the server (OPEN-LEADS).
    /// </summary>
    public sealed class MailComposeAttachment : IZoneRecord
    {
        /// <summary>The smallest entry: id and type.</summary>
        public const uint MinimumSize = 12;

        public const uint ItemType = 1, CashOnDeliveryType = 5;

        /// <summary>The client's id for the entry (not used by the server).</summary>
        public ulong Id { get; set; }

        /// <summary><see cref="ItemType"/>, <see cref="CashOnDeliveryType"/>, or a type whose layout is not known.</summary>
        public uint Type { get; set; }

        /// <summary>Type 1: the bag item's guid, 0 for coins.</summary>
        public ulong ItemGuid { get; set; }

        /// <summary>Type 1: how many (the coins when <see cref="ItemGuid"/> is 0); type 5: the coins asked on delivery.</summary>
        public uint Count { get; set; }

        /// <summary>Type 1: the item's definition (not used by the server).</summary>
        public uint Definition { get; set; }

        /// <summary>Type 1: not used by the server; meaning open (OPEN-LEADS).</summary>
        public uint Unknown0 { get; set; }

        /// <summary>Is the layout after the type known (types 1 and 5)?</summary>
        public bool IsKnown => Type is ItemType or CashOnDeliveryType;

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU64();
            Type = reader.ReadU32();
            if (Type == CashOnDeliveryType)
                Count = reader.ReadU32();
            else if (Type == ItemType)
            {
                ItemGuid = reader.ReadU64();
                Count = reader.ReadU32();
                Definition = reader.ReadU32();
                Unknown0 = reader.ReadU32();
            }
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Id);
            writer.WriteU32(Type);
            if (Type == CashOnDeliveryType)
                writer.WriteU32(Count);
            else if (Type == ItemType)
            {
                writer.WriteU64(ItemGuid);
                writer.WriteU32(Count);
                writer.WriteU32(Definition);
                writer.WriteU32(Unknown0);
            }
        }
    }
}
