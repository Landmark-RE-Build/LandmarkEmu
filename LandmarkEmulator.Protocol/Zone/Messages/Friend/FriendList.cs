// FriendBase 0x4D sub 1 (S→C): the whole friends list (rewrite Phase 4, lane L1a; the layout the world's
// Game/Social/Friends.cs and the social service wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FriendListPacket, 0x4D sub 1, S→C (the 0.695 and 0.589 clients' readers) [P]. Layout:
    /// <c>{u32 n × FriendData}</c>. Sent on world entry (the world in process; the social service on every entry and when
    /// a friend's world reconnects); the client replaces its friends list with it.
    /// </summary>
    [ZoneMessage(ZoneBase.Friend, FriendSub.List, Direction.ToClient)]
    public sealed class FriendList : ZoneMessage
    {
        public List<FriendData> Friends { get; set; } = new();

        public override void Read(GamePacketReader reader) => Friends = reader.ReadRecords<FriendData>(FriendData.MinimumSize);

        public override void Write(GamePacketWriter writer) => writer.WriteRecords(Friends);
    }
}
