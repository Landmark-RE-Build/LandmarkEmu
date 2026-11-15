// InGamePurchaseBase 0x45 sub 0x3A (S→C): the answer to following a creator (rewrite Phase 4 lane L8; written by hand
// in Game/Economy/Commerce.AccountStore.cs and the commerce service's ClientPackets before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AddFollowing, 0x45 sub 0x3A (0.589 0x39), S→C [P] (0.695 reader FUN_14322da80, handler part_0093 ~7340). Layout:
    /// <c>{u64 creator, bool result, str creator name}</c>. On success the client adds the creator to its following map
    /// (manager +0x232c88, FUN_143af9160), refreshes the store screen and calls Lua OnCommerceAccountAddFollowing. The
    /// answer to FollowCreator 0x35, from the world (Game/Economy/Commerce.Follow) or the commerce service.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.AddFollowing, Direction.ToClient)]
    public sealed class InGamePurchaseAddFollowing : ZoneMessage
    {
        public ulong Creator { get; set; }
        public bool Ok { get; set; }
        public string Name { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Creator = reader.ReadU64();
            Ok = reader.ReadBool();
            Name = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Creator);
            writer.WriteBool(Ok);
            writer.WriteStr(Name);
        }
    }
}
