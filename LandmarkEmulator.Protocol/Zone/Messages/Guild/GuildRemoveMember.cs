// GuildBase 0x83 sub RemoveMember (S>C): GuildRemoveMember (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildRemoveMemberPacket, 0x83 sub 0x16, S>C (reader FUN_142ee5650, consumed exactly) [P]: <c>{u64 guild, u64 member, str
    /// name}</c>. About the player themselves it takes the guild off their client ("You have been removed from the Guild.").
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.RemoveMember, Direction.ToClient)]
    public sealed class GuildRemoveMember : ZoneMessage
    {
        public ulong GuildId { get; set; }
        public ulong MemberGuid { get; set; }
        public string Name { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            GuildId = reader.ReadU64();
            MemberGuid = reader.ReadU64();
            Name = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(GuildId);
            writer.WriteU64(MemberGuid);
            writer.WriteStr(Name);
        }
    }
}
