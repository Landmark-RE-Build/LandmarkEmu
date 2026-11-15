// GuildBase 0x83 sub Disband (S>C): GuildDisband (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildDisbandPacket, 0x83 sub 0x2, S>C [P class; the client's request has the same class, <see cref="GuildDisbandRequest"/>]:
    /// <c>{u64 guild}</c> to every online member ("[guild] has been disbanded.").
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.Disband, Direction.ToClient)]
    public sealed class GuildDisband : ZoneMessage
    {
        public ulong GuildId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            GuildId = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(GuildId);
        }
    }
}
