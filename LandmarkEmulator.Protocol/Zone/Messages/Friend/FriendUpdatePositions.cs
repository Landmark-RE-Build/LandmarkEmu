// FriendBase 0x4D sub 5 (S→C): friends on the map (rewrite Phase 4, lane L1a; the layout Game/Social/FriendPositions.cs
// wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FriendUpdatePositionsPacket, 0x4D sub 5, S→C (0.695 reader FUN_14353d860, and the 0.589 one; handler 0.695
    /// FUN_143543760) [P]. Layout: <c>{u32 n × FriendPosition}</c>. The answer to the client's
    /// CommandPacketFriendsPositionRequest (Command 0x1E sub 0x18); the client finds each guid in its own friends list and
    /// copies hidden / x / y / z into that entry for the map; unknown guids are skipped.
    /// </summary>
    [ZoneMessage(ZoneBase.Friend, FriendSub.UpdatePositions, Direction.ToClient)]
    public sealed class FriendUpdatePositions : ZoneMessage
    {
        public List<FriendPosition> Friends { get; set; } = new();

        public override void Read(GamePacketReader reader) => Friends = reader.ReadRecords<FriendPosition>(FriendPosition.MinimumSize);

        public override void Write(GamePacketWriter writer) => writer.WriteRecords(Friends);
    }
}
