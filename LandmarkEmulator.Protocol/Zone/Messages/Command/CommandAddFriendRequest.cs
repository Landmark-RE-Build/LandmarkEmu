// Command 0x1E sub 0x10 (C→S): ask a player to be friends (rewrite Phase 5, lane L13; the world's Game/Social/Friends.cs,
// RemoteSocialService and the social service's FriendService read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketAddFriendRequest, Command 0x1E sub 0x10, C→S [P]. Layout: <c>{string name, u64 guid, tail}</c>.
    /// "/friend add Name" sends a name; a player's menu sends an empty name and the guid. The name is read strictly (a
    /// body without one is dropped, as every reader dropped it); the guid only when 8 bytes are left, else it is 0 and
    /// <see cref="GuidTruncated"/> is set (the old readers' <c>BytesRemaining &gt;= 8</c>). <see cref="Tail"/>: bytes the
    /// server never read. Handled where the friends lists live (Game/Social/Friends.HandleAdd in process, the social
    /// service's FriendService.HandleAdd remote, which reads the bytes the client sent with this model).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.AddFriendRequest, Direction.ToServer)]
    public sealed class CommandAddFriendRequest : ZoneMessage
    {
        public string Name { get; set; } = "";
        public ulong Guid { get; set; }
        /// <summary>Fewer than 8 bytes followed the name: no guid was read (0), the bytes are in <see cref="Tail"/>.</summary>
        public bool GuidTruncated { get; private set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Name = reader.ReadStr();
            GuidTruncated = !reader.TryReadU64(out ulong guid);
            Guid = guid;
            Truncated = GuidTruncated;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Name);
            if (!GuidTruncated)
                writer.WriteU64(Guid);
            writer.WriteBytes(Tail);
        }
    }
}
