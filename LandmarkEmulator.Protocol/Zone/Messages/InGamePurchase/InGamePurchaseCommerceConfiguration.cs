// InGamePurchaseBase 0x45 sub 0x2E (S→C): the Player Studio listing fee and minimum price (rewrite Phase 4 lane L8;
// written by hand in Game/Economy/Commerce.Wallet.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommerceConfiguration, 0x45 sub 0x2E, S→C, no request [P] (0.695 reader FUN_14322db60, handler FUN_143252250,
    /// dispatcher FUN_143258f50 case 0x2e; 0.589 FUN_1431830a0 / FUN_1431a7380, the same). Layout: <c>{u32 minimum
    /// listing fee, u32 fee percent, u32 minimum price}</c> (manager +0x230578, +0x23057c, +0x230580). ProductInit
    /// (FUN_1432636a0) copies them into each new product; the submission window shows them and the listing fee =
    /// max(minimum fee, percent × 0.01 × price); ProductSetPrice (FUN_143263c60) refuses a price below the minimum.
    /// Sent at world entry by Game/Economy/Commerce.SendConfiguration.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.CommerceConfiguration, Direction.ToClient)]
    public sealed class InGamePurchaseCommerceConfiguration : ZoneMessage
    {
        public uint MinimumListingFee { get; set; }
        public uint ListingFeePercent { get; set; }
        public uint MinimumPrice { get; set; }

        public override void Read(GamePacketReader reader)
        {
            MinimumListingFee = reader.ReadU32();
            ListingFeePercent = reader.ReadU32();
            MinimumPrice = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(MinimumListingFee);
            writer.WriteU32(ListingFeePercent);
            writer.WriteU32(MinimumPrice);
        }
    }
}
