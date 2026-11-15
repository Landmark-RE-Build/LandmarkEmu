// FriendBase 0x4D sub 6 (S→C): one friend added to the list (rewrite Phase 4, lane L1a).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FriendAddPacket, 0x4D sub 6, S→C (the 0.695 and 0.589 clients' readers) [P]. Layout:
    /// <c>{FriendData}</c>. Sent when a friend request is accepted (to the asker, and with mutual lists to the one who
    /// accepted: the client shows "[X] has been added as a friend.") and on an admin's force-add.
    /// </summary>
    [ZoneMessage(ZoneBase.Friend, FriendSub.Add, Direction.ToClient)]
    public sealed class FriendAdd : ZoneMessage
    {
        public FriendData Friend { get; set; } = new();

        public override void Read(GamePacketReader reader) => Friend = reader.ReadRecord<FriendData>();

        public override void Write(GamePacketWriter writer) => writer.WriteRecord(Friend);
    }
}
