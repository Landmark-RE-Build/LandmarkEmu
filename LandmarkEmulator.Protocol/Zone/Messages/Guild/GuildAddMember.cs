// GuildBase 0x83 sub AddMember (S>C): GuildAddMember (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildAddMemberPacket, 0x83 sub 0x15, S>C (in the 0.695 client) [P]: <c>{u64 guild, GuildMember, str name, u64, u64, str}</c>:
    /// a new member for the online members' rosters.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.AddMember, Direction.ToClient)]
    public sealed class GuildAddMember : ZoneMessage
    {
        public ulong GuildId { get; set; }
        public GuildMember Member { get; set; } = new();
        public string Name { get; set; } = "";
        public ulong Unknown3 { get; set; }
        public ulong Unknown4 { get; set; }
        public string Unknown5 { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            GuildId = reader.ReadU64();
            Member = reader.ReadRecord<GuildMember>();
            Name = reader.ReadStr();
            Unknown3 = reader.ReadU64();
            Unknown4 = reader.ReadU64();
            Unknown5 = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(GuildId);
            writer.WriteRecord(Member);
            writer.WriteStr(Name);
            writer.WriteU64(Unknown3);
            writer.WriteU64(Unknown4);
            writer.WriteStr(Unknown5);
        }
    }
}
