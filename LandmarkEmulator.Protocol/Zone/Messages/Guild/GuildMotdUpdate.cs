// GuildBase 0x83 sub MotdUpdate (S>C): GuildMotdUpdate (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildMotdUpdatePacket, 0x83 sub 0xB, S>C [P class]: <c>{u64 guild, str motd, str by, u64}</c> to every online member.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.MotdUpdate, Direction.ToClient)]
    public sealed class GuildMotdUpdate : ZoneMessage
    {
        public ulong GuildId { get; set; }
        public string Motd { get; set; } = "";
        /// <summary>Who set it.</summary>
        public string By { get; set; } = "";
        /// <summary>Written as 0.</summary>
        public ulong Unknown3 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            GuildId = reader.ReadU64();
            Motd = reader.ReadStr();
            By = reader.ReadStr();
            Unknown3 = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(GuildId);
            writer.WriteStr(Motd);
            writer.WriteStr(By);
            writer.WriteU64(Unknown3);
        }
    }
}
