// InGamePurchaseBase 0x45 sub 0x3B (S→C): the answer to unfollowing a creator (rewrite Phase 4 lane L8; written by hand
// in Game/Economy/Commerce.AccountStore.cs and the commerce service's ClientPackets before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RemoveFollowing, 0x45 sub 0x3B (0.589 0x3A), S→C [P] (0.695 reader FUN_14322de50, handler part_0093 ~8005).
    /// Layout: <c>{u64 creator, bool result}</c>; on success the creator leaves the client's following map
    /// (FUN_143afb930). The answer to UnFollowCreator 0x36, from the world or the commerce service.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.RemoveFollowing, Direction.ToClient)]
    public sealed class InGamePurchaseRemoveFollowing : ZoneMessage
    {
        public ulong Creator { get; set; }
        public bool Ok { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Creator = reader.ReadU64();
            Ok = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Creator);
            writer.WriteBool(Ok);
        }
    }
}
