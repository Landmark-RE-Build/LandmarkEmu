// Command 0x1E sub 0x18 (C→S): where are my friends (rewrite Phase 5, lane L13; Game/Social/FriendPositions.cs answers).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketFriendsPositionRequest, Command 0x1E sub 0x18, C→S (the map) [P]: no fields; <see cref="Tail"/> keeps
    /// any bytes, which the server never read. Answered with FriendUpdatePositions (FriendBase 0x4D sub 5).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.FriendsPositionRequest, Direction.ToServer)]
    public sealed class CommandFriendsPositionRequest : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}
