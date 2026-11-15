// FriendBase 0x4D sub 3 (S→C): a friend went offline (rewrite Phase 4, lane L1a).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FriendOfflinePacket, 0x4D sub 3, S→C (the 0.695 and 0.589 clients' readers; handler 0.589
    /// FUN_143490ae0) [P]. Layout: <c>{u64 guid}</c>. Sent only to the players who list the one who left.
    /// </summary>
    [ZoneMessage(ZoneBase.Friend, FriendSub.Offline, Direction.ToClient)]
    public sealed class FriendOffline : ZoneMessage
    {
        public ulong Guid { get; set; }

        public override void Read(GamePacketReader reader) => Guid = reader.ReadU64();

        public override void Write(GamePacketWriter writer) => writer.WriteU64(Guid);
    }
}
