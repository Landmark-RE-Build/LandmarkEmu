// GuildBase 0x83 sub DescriptionUpdate (C>S): GuildDescriptionUpdate (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildDescriptionUpdatePacket, 0x83 sub 0xF, C>S (Lua Guild.SetDescription FUN_143506e40, RankSetDescription
    /// FUN_143509470) [P class]: <c>{u64 guild, str, str, str}</c>, the text in the last string that is not empty. Strict, as the server always read it (a short body is dropped); bytes after the fields were never read and are
    /// the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.DescriptionUpdate, Direction.ToServer)]
    public sealed class GuildDescriptionUpdate : ZoneMessage
    {
        /// <summary>The guild (must be the player's own).</summary>
        public ulong GuildId { get; set; }
        /// <summary>The first text field.</summary>
        public string Text1 { get; set; } = "";
        /// <summary>The second text field.</summary>
        public string Text2 { get; set; } = "";
        /// <summary>The third text field.</summary>
        public string Text3 { get; set; } = "";
        /// <summary>Bytes after the fields: never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            GuildId = reader.ReadU64();
            Text1 = reader.ReadStr();
            Text2 = reader.ReadStr();
            Text3 = reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(GuildId);
            writer.WriteStr(Text1);
            writer.WriteStr(Text2);
            writer.WriteStr(Text3);
            writer.WriteBytes(Tail);
        }
    }
}
