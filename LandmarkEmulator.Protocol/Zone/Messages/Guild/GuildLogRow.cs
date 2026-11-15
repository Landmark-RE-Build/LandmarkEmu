// GuildBase 0x83 record GuildLogRow (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One News row of a guild's data (list reader FUN_142e47de0) [P]: <c>{u32 key, GuildLogEntry}</c>; the servers write the
    /// row's id as the key.
    /// </summary>
    public sealed class GuildLogRow : IZoneRecord
    {
        /// <summary>The smallest row on the wire.</summary>
        public const uint MinimumSize = 4 + GuildLogEntry.MinimumSize;

        public uint Key { get; set; }
        public GuildLogEntry Entry { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            Key = reader.ReadU32();
            Entry = reader.ReadRecord<GuildLogEntry>();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Key);
            writer.WriteRecord(Entry);
        }
    }
}
