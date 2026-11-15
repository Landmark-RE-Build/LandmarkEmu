// ChatBase 0x13 sub 0x9 (S→C): PlayerPublicChatRoomInfoNotification and its ChatUser record (rewrite Phase 4, lane L1b;
// Game/Social/ChatRooms.cs and SocialServer/ChatService.cs wrote them by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerPublicChatRoomInfoNotificationPacket, 0x13 sub 0x9, S→C [P class; 0.589 reader FUN_1432aa2e0, room manager
    /// FUN_14357d8d0, and the 0.695 client's reader]: who is in a room. Layout: <c>{str room, u32 n, n × ChatUser, u32 kind}</c>; kind 1
    /// = you entered (the full user list; the client opens the room's tab), 2 = users joined, 5 = a user left (the player
    /// themselves: the room closes), 7 = room destroyed, 8 = ownership granted. Sent by the world (Game/Social/ChatRooms.cs)
    /// and the social service (SocialServer/ChatService.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Chat, ChatSub.RoomInfoNotification, Direction.ToClient)]
    public sealed class PlayerPublicChatRoomInfoNotification : ZoneMessage
    {
        /// <summary>The kinds the server sends.</summary>
        public const uint KindEntered = 1, KindUsersJoined = 2, KindUserLeft = 5;

        public string Room { get; set; } = "";
        public List<ChatUser> Users { get; set; } = new();
        public uint Kind { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Room = reader.ReadStr();
            Users = reader.ReadRecords<ChatUser>(ChatUser.MinimumSize);
            Kind = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Room);
            writer.WriteRecords(Users);
            writer.WriteU32(Kind);
        }
    }

    /// <summary>
    /// One user of <see cref="PlayerPublicChatRoomInfoNotification"/>, the client's ChatUser [P]: <c>{u64 guid, NameBlock
    /// name}</c>; the server sends the character's name as the first name.
    /// </summary>
    public sealed class ChatUser : IZoneRecord
    {
        /// <summary>The smallest user: the guid and an empty name block.</summary>
        public const uint MinimumSize = 8 + NameBlock.MinimumSize;

        public ulong Guid { get; set; }
        public NameBlock Name { get; set; } = new();

        /// <summary>A user as the server writes it (null name: empty).</summary>
        public static ChatUser Of(ulong guid, string name) => new() { Guid = guid, Name = PacketChat.NameOf(name) };

        public void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Name = reader.ReadRecord<NameBlock>();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteRecord(Name);
        }
    }
}
