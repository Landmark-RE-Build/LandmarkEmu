// FriendBase 0x4D sub 7 (S→C): a friend taken off the list (rewrite Phase 4, lane L1a).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FriendRemovePacket, 0x4D sub 7, S→C (the 0.695 and 0.589 clients' readers) [P]. Layout:
    /// <c>{u64 guid}</c>. The client drops the row (Character.FriendsList); sent for a RemoveFriendRequest, an admin's
    /// force-remove and a deleted character.
    /// </summary>
    [ZoneMessage(ZoneBase.Friend, FriendSub.Remove, Direction.ToClient)]
    public sealed class FriendRemove : ZoneMessage
    {
        public ulong Guid { get; set; }

        public override void Read(GamePacketReader reader) => Guid = reader.ReadU64();

        public override void Write(GamePacketWriter writer) => writer.WriteU64(Guid);
    }
}
