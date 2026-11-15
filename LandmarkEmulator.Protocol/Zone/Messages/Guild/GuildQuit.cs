// GuildBase 0x83 sub Quit (C>S): GuildQuit (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildQuitPacket, 0x83 sub 0xD, C>S (the 0.589 and 0.695 clients' functions) [P class]: <c>{u64 guild}</c> ("/guildquit").
    /// The server never read a field of it: the whole body is the <see cref="Tail"/> (any body is the request).
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.Quit, Direction.ToServer)]
    public sealed class GuildQuit : ZoneMessage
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
