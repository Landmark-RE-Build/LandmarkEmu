// ChatBase 0x13 subs 0xB and 0xD (S→C): the join and leave answers (rewrite Phase 4, lane L1b; Game/Social/ChatRooms.cs and
// SocialServer/ChatService.cs wrote them by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerPublicChatJoinRoomResponsePacket, 0x13 sub 0xB, S→C [P class; 0.589 reader FUN_1432aa140, and the 0.695 client's reader]: the
    /// answer to <see cref="PlayerPublicChatJoinRoomRequest"/>. Layout: <c>{str room, u32 result}</c>; 1 = success, the
    /// errors are the client's PlayerPublicChat table (Game/Social/ChatRooms.cs lists them), shown by FUN_1432c0770. Sent by
    /// the world (Game/Social/ChatRooms.cs, RemoteSocialService.cs) and the social service (SocialServer/ChatService.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Chat, ChatSub.JoinRoomResponse, Direction.ToClient)]
    public sealed class PlayerPublicChatJoinRoomResponse : ZoneMessage
    {
        public string Room { get; set; } = "";
        public uint Result { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Room = reader.ReadStr();
            Result = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Room);
            writer.WriteU32(Result);
        }
    }

    /// <summary>
    /// PlayerPublicChatLeaveRoomResponsePacket, 0x13 sub 0xD, S→C [P class; the 0.589 and 0.695 clients' readers]: the
    /// answer to <see cref="PlayerPublicChatLeaveRoomRequest"/>, the same layout as the join answer: <c>{str room, u32
    /// result}</c> (1 success, 22 room no longer exists, 23 not in room). Sent by the world (Game/Social/ChatRooms.cs) and the
    /// social service (SocialServer/ChatService.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Chat, ChatSub.LeaveRoomResponse, Direction.ToClient)]
    public sealed class PlayerPublicChatLeaveRoomResponse : ZoneMessage
    {
        public string Room { get; set; } = "";
        public uint Result { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Room = reader.ReadStr();
            Result = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Room);
            writer.WriteU32(Result);
        }
    }
}
