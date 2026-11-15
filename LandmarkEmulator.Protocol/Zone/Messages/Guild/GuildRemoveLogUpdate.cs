// GuildBase 0x83 sub RemoveLogUpdate (S>C): GuildRemoveLogUpdate (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildRemoveLogUpdatePacket, 0x83 sub 0x1B, S>C (reader FUN_142ee5580, handler FUN_142ef3a50) [P]: <c>{u32 n x u32 row id,
    /// u64 guild}</c>. The client removes those rows from that guild's News tab. Sent when the News cap drops old rows. Consumed
    /// exactly.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.RemoveLogUpdate, Direction.ToClient)]
    public sealed class GuildRemoveLogUpdate : ZoneMessage
    {
        public List<uint> RowIds { get; set; } = new();
        public ulong GuildId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            RowIds = reader.ReadList(x => x.ReadU32(), 4);
            GuildId = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteList(RowIds, (x, v) => x.WriteU32(v));
            writer.WriteU64(GuildId);
        }
    }
}
