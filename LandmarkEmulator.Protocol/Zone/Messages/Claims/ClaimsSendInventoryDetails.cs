// Claims 0xF9 sub 0xD (S→C): a site's inventory (rewrite Phase 4 lane L2; written by hand in
// Game/Sites/ClaimInventory.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SendInventoryDetails, ClaimsBase 0xF9 sub 0xD (u8), S→C [P layout] (reader FUN_142da0d70, list FUN_142da3c70;
    /// case 0xC of the Claims dispatcher FUN_142dbecb0, which prints "Claims Inventory for claim: %llu" and
    /// "\tItemGuid: %llu" per item to the client's console): <c>{u64 claim guid (+0x18), u64 (+0x20), u32 n, n ×
    /// ClaimItemDetails}</c>. The second u64 is 0 [I].
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.SendInventoryDetails, Direction.ToClient)]
    public sealed class ClaimsSendInventoryDetails : ZoneMessage
    {
        public ulong Claim { get; set; }
        public ulong Unknown0 { get; set; }
        public List<ClaimsItemDetails> Items { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Claim = reader.ReadU64();
            Unknown0 = reader.ReadU64();
            Items = reader.ReadRecords<ClaimsItemDetails>(ClaimsItemDetails.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Claim);
            writer.WriteU64(Unknown0);
            writer.WriteRecords(Items);
        }
    }
}
