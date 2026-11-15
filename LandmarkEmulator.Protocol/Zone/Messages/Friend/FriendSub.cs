// The sub-opcodes of the Friend family 0x4D (rewrite Phase 4, lane L1a; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of FriendBase 0x4D (u8 sub; the client's ClientFriendsDataManager dispatcher, 0.589
    /// FUN_143493360). Written by hand, next to the family's messages: the client's packet-id tables do not list this
    /// family, so tools/refactor/zone_subs.py generates no <c>Zone/Subs/FriendSub.cs</c>. The numbers are the ones the
    /// server has always sent (List 1, Online 2, Offline 3, UpdatePositions 5, Add 6, Remove 7, Message 8) and the one
    /// request the client sends (UpdateExtraInfos 0x0B). The research trace's coverage table lists the client's
    /// FriendMessagePacket at 0 rather than 8 (an open lead; the server sends 8, as before).
    /// </summary>
    public static class FriendSub
    {
        public const uint List = 0x1;
        public const uint Online = 0x2;
        public const uint Offline = 0x3;
        public const uint UpdatePositions = 0x5;
        public const uint Add = 0x6;
        public const uint Remove = 0x7;
        public const uint Message = 0x8;
        public const uint UpdateExtraInfos = 0xB;
    }
}
