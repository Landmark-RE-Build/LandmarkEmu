// GuildBase 0x83 sub Create (C>S): GuildCreate (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildCreatePacket, 0x83 sub 0x1, C>S (the 0.589 and 0.695 clients' functions) [P class]: <c>{str name}</c>
    /// ("/guild_debug create 'Name'"). Handled by WorldServer Network/Handlers/Social/GuildHandler (Game/Social/Guilds), the
    /// social service reads the forwarded body with it (SocialServer/GuildService). Strict, as the server always read it (a short body is dropped); bytes after the fields were never read and are
    /// the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.Create, Direction.ToServer)]
    public sealed class GuildCreate : ZoneMessage
    {
        /// <summary>The name typed (the server trims it).</summary>
        public string Name { get; set; } = "";
        /// <summary>Bytes after the fields: never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Name = reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Name);
            writer.WriteBytes(Tail);
        }
    }
}
