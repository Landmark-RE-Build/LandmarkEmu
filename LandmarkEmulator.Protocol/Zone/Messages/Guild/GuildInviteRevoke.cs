// GuildBase 0x83 sub InviteRevoke (C>S): GuildInviteRevoke (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildInviteRevokePacket, 0x83 sub 0x6, C>S (the 0.589 and 0.695 clients' functions) [P class]: <c>{u64 invitation}</c>
    /// ("/guild_debug revoke invite &lt;id&gt;", Lua Guild.InviteRevoke). Strict, as the server always read it (a short body is dropped); bytes after the fields were never read and are
    /// the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.InviteRevoke, Direction.ToServer)]
    public sealed class GuildInviteRevoke : ZoneMessage
    {
        /// <summary>The invitation (its id in <see cref="GuildInvitation"/>).</summary>
        public ulong InvitationId { get; set; }
        /// <summary>Bytes after the fields: never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            InvitationId = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(InvitationId);
            writer.WriteBytes(Tail);
        }
    }
}
