// The sub-opcodes of the Guild family 0x83 (rewrite Phase 4, lane L1b; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of GuildBase 0x83 (u16 sub; client dispatcher FUN_142e539f0, and the other client version's). Written by hand, next
    /// to the family's messages: the client's packet-id tables do not name this family's subs (the research trace's
    /// coverage table does, the same in 0.589 and 0.695), so tools/refactor/zone_subs.py generates no
    /// <c>Zone/Subs/GuildSub.cs</c>. Subs 2, 0xA, 0xB and 0xE carry the same packet class both ways (the client's request
    /// and the server's answer); 3 (rename) and 7 to 9 (petitions) are client requests the server does not answer.
    /// </summary>
    public static class GuildSub
    {
        public const uint Create = 0x1;
        public const uint Disband = 0x2;
        public const uint Rename = 0x3;
        public const uint Invite = 0x4;
        public const uint InviteReply = 0x5;
        public const uint InviteRevoke = 0x6;
        public const uint Petition = 0x7;
        public const uint PetitionReply = 0x8;
        public const uint PetitionRevoke = 0x9;
        public const uint ChangeMemberRank = 0xA;
        public const uint MotdUpdate = 0xB;
        public const uint Kick = 0xC;
        public const uint Quit = 0xD;
        public const uint UpdateRank = 0xE;
        public const uint DescriptionUpdate = 0xF;
        public const uint RequestMutePlayer = 0x10;
        public const uint UpdateAppDataField = 0x11;
        public const uint DataFull = 0x12;
        public const uint Data = 0x13;
        public const uint Invitations = 0x14;
        public const uint AddMember = 0x15;
        public const uint RemoveMember = 0x16;
        public const uint UpdateInvitation = 0x17;
        public const uint MemberOnlineStatus = 0x18;
        public const uint Notification = 0x19;
        public const uint AddLogUpdate = 0x1A;
        public const uint RemoveLogUpdate = 0x1B;
        public const uint UpdateAppData = 0x1C;
    }

    /// <summary>Reading helpers the Guild models share.</summary>
    internal static class GuildWire
    {
        /// <summary>
        /// A u32 list the servers always write empty and whose element layout is not traced: any other count is refused
        /// (the bytes after it could not be read).
        /// </summary>
        public static void ReadEmptyList(GamePacketReader reader)
        {
            uint count = reader.ReadU32();
            if (count != 0)
                throw new InvalidDataException($"A guild list of {count} entries: its element layout is not traced.");
        }
    }
}
