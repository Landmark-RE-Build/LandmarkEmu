// One entry of PlayerUpdate 0x26 sub 0x49's list (rewrite step W3.6; a record of this family only, so it lives next to
// its message).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>One currency of <see cref="PlayerUpdateCurrencyChange"/>: <c>{u8 currency, u32 amount}</c>.</summary>
    public sealed class PlayerUpdateCurrencyChangeEntry : IZoneRecord
    {
        /// <summary>The size of an entry on the wire.</summary>
        public const uint MinimumSize = 5;

        /// <summary>The currency id (Currency.txt; 1 = "Gold Coin", the Lumens).</summary>
        public byte Currency { get; set; }

        public uint Amount { get; set; }

        public void Read(GamePacketReader reader)
        {
            Currency = reader.ReadU8();
            Amount = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU8(Currency);
            writer.WriteU32(Amount);
        }
    }
}
