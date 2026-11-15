// GuildBase 0x83 sub 0x5 (C>S): GuildInviteReply (rewrite Phase 4, lane L1b; Game/Social/Guilds and
// SocialServer/GuildService read its byte at +8 by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildInviteReplyPacket, 0x83 sub 0x5, C>S (the 0.589 and 0.695 clients' functions; the GAQGuildInvite popup's
    /// Accept / Decline, "/guild_debug accept|decline invite &lt;id&gt;") [P class]: <c>{u64 invitation, u8 accept}</c>.
    /// The servers answer the player's own open invitation whatever id it names.
    /// <para>Lenient, as the server always read it: a body shorter than 9 bytes sets <see cref="ZoneMessage.Truncated"/>
    /// and reads as a decline (the whole body in the <see cref="Tail"/>). Bytes after the flag are the Tail.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.InviteReply, Direction.ToServer)]
    public sealed class GuildInviteReply : ZoneMessage
    {
        /// <summary>The invitation the popup was for (not used by the servers).</summary>
        public ulong InvitationId { get; set; }
        /// <summary>True accepts, false declines.</summary>
        public bool Accept { get; set; }
        /// <summary>Bytes after the flag (all of them when the body was short).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Truncated = reader.BytesRemaining < 9;
            if (!Truncated)
            {
                InvitationId = reader.ReadU64();
                Accept = reader.ReadU8() != 0;
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed no field, only the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(InvitationId);
                writer.WriteBool(Accept);
            }
            writer.WriteBytes(Tail);
        }
    }
}
