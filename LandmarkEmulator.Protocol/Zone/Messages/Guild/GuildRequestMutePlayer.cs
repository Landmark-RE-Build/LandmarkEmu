// GuildBase 0x83 sub RequestMutePlayer (C>S): GuildRequestMutePlayer (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildRequestMutePlayerPacket, 0x83 sub 0x10, C>S (serializer FUN_142e44450; "/guild_debug mute_member" and
    /// unmute_member) [P class]: <c>{u64 guild, u32 channel (5 guild / 6 officer), u32 minutes (-1 = until unmuted), str member,
    /// str requester, u8 mute}</c>. Strict, as the server always read it (a short body is dropped); bytes after the fields were never read and are
    /// the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.RequestMutePlayer, Direction.ToServer)]
    public sealed class GuildRequestMutePlayer : ZoneMessage
    {
        /// <summary>The guild (must be the player's own).</summary>
        public ulong GuildId { get; set; }
        /// <summary>The chat channel: 5 guild, 6 officer.</summary>
        public uint Channel { get; set; }
        /// <summary>How long (uint.MaxValue or 0: until unmuted).</summary>
        public uint Minutes { get; set; }
        /// <summary>The member's name (the server trims it).</summary>
        public string Member { get; set; } = "";
        /// <summary>The requester's name (not used by the server).</summary>
        public string Requester { get; set; } = "";
        /// <summary>True mutes, false unmutes.</summary>
        public bool Mute { get; set; }
        /// <summary>Bytes after the fields: never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            GuildId = reader.ReadU64();
            Channel = reader.ReadU32();
            Minutes = reader.ReadU32();
            Member = reader.ReadStr();
            Requester = reader.ReadStr();
            Mute = reader.ReadBool();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(GuildId);
            writer.WriteU32(Channel);
            writer.WriteU32(Minutes);
            writer.WriteStr(Member);
            writer.WriteStr(Requester);
            writer.WriteBool(Mute);
            writer.WriteBytes(Tail);
        }
    }
}
