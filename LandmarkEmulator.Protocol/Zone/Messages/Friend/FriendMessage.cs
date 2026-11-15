// FriendBase 0x4D sub 8 (S→C): a friend request's result line (rewrite Phase 4, lane L1a; the layout the world's
// Game/Social/Friends.cs and the social service wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FriendMessagePacket, 0x4D sub 8 as the server sends it, S→C (0.589 reader FUN_14348c3a0, handler FUN_143492e90;
    /// 0.695 handler FUN_143542b80) [P]. Layout: <c>{u8 code, u64 guid, NameBlock player, NameBlock new name}</c>. The
    /// client shows its own text for the code with the player's name as [*player*]: 1 accepted, 2 declined, 3 timed out,
    /// 5 "Friend request sent to [*player*].", 8 NoFriendSpam, 0x0C "Player [player] does not exist." The second name
    /// block (a new name, for a rename) is sent empty.
    /// </summary>
    [ZoneMessage(ZoneBase.Friend, FriendSub.Message, Direction.ToClient)]
    public sealed class FriendMessage : ZoneMessage
    {
        public byte Code { get; set; }
        public ulong Guid { get; set; }
        public NameBlock Player { get; set; } = new();
        public NameBlock NewName { get; set; } = new();

        /// <summary>The line both processes send: the player's name as the first part (null = empty), the new name empty
        /// unless given.</summary>
        public static FriendMessage Of(byte code, ulong guid, string player, string newName = "") => new()
        {
            Code = code,
            Guid = guid,
            Player = new NameBlock { First = player ?? "" },
            NewName = new NameBlock { First = newName ?? "" },
        };

        public override void Read(GamePacketReader reader)
        {
            Code = reader.ReadU8();
            Guid = reader.ReadU64();
            Player = reader.ReadRecord<NameBlock>();
            NewName = reader.ReadRecord<NameBlock>();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU8(Code);
            writer.WriteU64(Guid);
            writer.WriteRecord(Player);
            writer.WriteRecord(NewName);
        }
    }
}
