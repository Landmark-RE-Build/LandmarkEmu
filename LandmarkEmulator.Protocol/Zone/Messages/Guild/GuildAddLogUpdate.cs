// GuildBase 0x83 sub AddLogUpdate (S>C): GuildAddLogUpdate (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildAddLogUpdatePacket, 0x83 sub 0x1A, S>C (reader FUN_142e454f0, and the other client version's) [P]: a News row
    /// (<see cref="GuildLogEntry"/>), then u64 guild.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.AddLogUpdate, Direction.ToClient)]
    public sealed class GuildAddLogUpdate : ZoneMessage
    {
        public GuildLogEntry Entry { get; set; } = new();
        public ulong GuildId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Entry = reader.ReadRecord<GuildLogEntry>();
            GuildId = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecord(Entry);
            writer.WriteU64(GuildId);
        }
    }
}
