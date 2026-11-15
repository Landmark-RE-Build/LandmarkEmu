// GuildBase 0x83 sub MemberOnlineStatus (S>C): GuildMemberOnlineStatus (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildMemberOnlineStatusPacket, 0x83 sub 0x18, S>C (in the 0.695 client) [P]: <c>{u64 guild, u64 member, u8 online}</c>.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.MemberOnlineStatus, Direction.ToClient)]
    public sealed class GuildMemberOnlineStatus : ZoneMessage
    {
        public ulong GuildId { get; set; }
        public ulong MemberGuid { get; set; }
        public bool Online { get; set; }

        public override void Read(GamePacketReader reader)
        {
            GuildId = reader.ReadU64();
            MemberGuid = reader.ReadU64();
            Online = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(GuildId);
            writer.WriteU64(MemberGuid);
            writer.WriteBool(Online);
        }
    }
}
