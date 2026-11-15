// GuildBase 0x83 sub MotdUpdate (C>S): GuildMotdUpdateRequest (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildMotdUpdatePacket, 0x83 sub 0xB, C>S (the 0.589 and 0.695 clients' functions) [P class]: <c>{u64 guild, str motd, ...}</c>
    /// ("/guildmotd text"); the answer is <see cref="GuildMotdUpdate"/>. Strict, as the server always read it (a short body is dropped); bytes after the fields were never read and are
    /// the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.MotdUpdate, Direction.ToServer)]
    public sealed class GuildMotdUpdateRequest : ZoneMessage
    {
        /// <summary>Not checked by the server (the player's own guild).</summary>
        public ulong GuildId { get; set; }
        /// <summary>The message of the day as typed.</summary>
        public string Motd { get; set; } = "";
        /// <summary>Bytes after the fields: never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            GuildId = reader.ReadU64();
            Motd = reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(GuildId);
            writer.WriteStr(Motd);
            writer.WriteBytes(Tail);
        }
    }
}
