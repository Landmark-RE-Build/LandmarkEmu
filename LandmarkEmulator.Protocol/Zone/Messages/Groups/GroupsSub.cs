// The sub-opcodes of the Groups family 0x2B (rewrite Phase 4, lane L1a; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of GroupsBase 0x2B (u8 sub; the client's dispatcher 0.695 FUN_142deaa10, 0.589 FUN_142d4c840, 24
    /// cases). Written by hand, next to the family's messages: the client's packet-id tables do not name this family's
    /// subs (the research trace's coverage table lists its classes without their numbers), so tools/refactor/zone_subs.py
    /// generates no <c>Zone/Subs/GroupsSub.cs</c>. The numbers are the ones the server has always used (the world's
    /// Game/Social/Groups.cs and the social service's GroupService.cs).
    /// </summary>
    public static class GroupsSub
    {
        public const uint Invite = 0x1;
        public const uint Join = 0x2;
        public const uint AutoGroup = 0x3;
        public const uint Leave = 0x4;
        public const uint Kick = 0x5;
        public const uint Disband = 0x6;
        public const uint SetGroupFlags = 0x7;
        public const uint SetGroupOwner = 0x8;
        public const uint SetGroupDescription = 0x9;
        public const uint FindLookingForMoreGroup = 0xD;
        public const uint GetGroupInfo = 0xE;
        public const uint JoinLookingForMore = 0x10;
        public const uint AddGroup = 0x11;
        public const uint AddMember = 0x12;
        public const uint UpdateMember = 0x13;
        public const uint RemoveGroup = 0x15;
        public const uint RemoveMember = 0x16;
        public const uint RemoveInvitation = 0x17;
        public const uint InviteToGroupContent = 0x24;
        public const uint AcceptTeleport = 0x26;
    }
}
