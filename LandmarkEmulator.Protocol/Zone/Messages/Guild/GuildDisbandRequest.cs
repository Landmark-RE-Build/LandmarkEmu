// GuildBase 0x83 sub Disband (C>S): GuildDisbandRequest (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildDisbandPacket, 0x83 sub 0x2, C>S (the 0.589 and 0.695 clients' functions) [P class] ("/guild_debug disband"); the server
    /// answers with <see cref="GuildDisband"/>. The server never read a field of it: the whole body is the <see cref="Tail"/> (any body is the request).
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.Disband, Direction.ToServer)]
    public sealed class GuildDisbandRequest : ZoneMessage
    {
        /// <summary>Bytes after the fields: never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBytes(Tail);
        }
    }
}
