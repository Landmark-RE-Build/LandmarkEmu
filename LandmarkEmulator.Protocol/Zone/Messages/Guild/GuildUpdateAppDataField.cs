// GuildBase 0x83 sub UpdateAppDataField (C>S): GuildUpdateAppDataField (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildUpdateAppDataFieldPacket, 0x83 sub 0x11, C>S (the 0.589 and 0.695 clients' functions; Lua Guild.SetTag) [P class]:
    /// <c>{u64 guild, str xml}</c>, the whole GuildGameData XML. Strict, as the server always read it (a short body is dropped); bytes after the fields were never read and are
    /// the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.UpdateAppDataField, Direction.ToServer)]
    public sealed class GuildUpdateAppDataField : ZoneMessage
    {
        /// <summary>The guild (must be the player's own).</summary>
        public ulong GuildId { get; set; }
        /// <summary>The GuildGameData element.</summary>
        public string Xml { get; set; } = "";
        /// <summary>Bytes after the fields: never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            GuildId = reader.ReadU64();
            Xml = reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(GuildId);
            writer.WriteStr(Xml);
            writer.WriteBytes(Tail);
        }
    }
}
