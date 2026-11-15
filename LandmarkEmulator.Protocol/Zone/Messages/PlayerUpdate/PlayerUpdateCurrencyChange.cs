// PlayerUpdate 0x26 sub 0x49 (S→C): the player's currency amounts (rewrite step W3.6; Game/Entities/Player.Items.cs
// SendCurrencies wrote these bytes by hand and queued them with the PlayerUpdateCurrencyChangeWire opcode before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerCurrencyChange, PlayerUpdate 0x26 sub 0x49, S→C [P]. Layout: <c>{u64 guid, u32 n × {u8 currency, u32
    /// amount}}</c>, the bytes the server always wrote. It fills the player's currency table, which backs the UI's
    /// "Character.Currencies" data source (the HUD's Lumen counter, the barbershop, the store windows). The server sends one
    /// entry, currency 1 "Gold Coin" (the Lumens) with the coin count, at login and whenever the coin stack changes
    /// (Player.SendCurrencies).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.PlayerUpdateCurrency, Direction.ToClient)]
    public sealed class PlayerUpdateCurrencyChange : ZoneMessage
    {
        /// <summary>The player the amounts belong to.</summary>
        public ulong Guid { get; set; }

        public List<PlayerUpdateCurrencyChangeEntry> Currencies { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Currencies = reader.ReadRecords<PlayerUpdateCurrencyChangeEntry>(PlayerUpdateCurrencyChangeEntry.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteRecords(Currencies);
        }
    }
}
