// GuildBase 0x83 record GuildInvitation (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One invitation (Guild::GuildInvitationDetails; 0.695 reader FUN_142ee4ee0) [P]: <c>{u64 id (+0x0, the client's list key and
    /// the popup's id), u64 guild (+0x8), str guild name (+0x10), str inviter id (+0xb0), str invitee id (+0xf0; decimal, compared
    /// with the player's own guid), u64 time (+0x130; Unix seconds, the popup's date line), str (+0x138; written as the invitee
    /// id, not read by the paths traced), u32 type (+0x150: 1 = an invitation to join, the only type the client queues a popup
    /// for), u32 (+0x154)}</c>.
    /// </summary>
    public sealed class GuildInvitation : IZoneRecord
    {
        /// <summary>The smallest invitation on the wire.</summary>
        public const uint MinimumSize = 48;

        /// <summary>Invitation type (+0x150): an invitation to join (petitions, the client's other kind, are not built).</summary>
        public const uint TypeInvite = 1;

        public ulong Id { get; set; }
        public ulong GuildId { get; set; }
        public string GuildName { get; set; } = "";
        /// <summary>Decimal guid.</summary>
        public string InviterId { get; set; } = "";
        /// <summary>Decimal guid.</summary>
        public string InviteeId { get; set; } = "";
        /// <summary>Unix seconds.</summary>
        public ulong Time { get; set; }
        /// <summary>Written as the invitee id; not read by the paths traced.</summary>
        public string Unknown6 { get; set; } = "";
        /// <summary>1 = an invitation to join.</summary>
        public uint Type { get; set; }
        /// <summary>Written as 0; meaning open.</summary>
        public uint Unknown8 { get; set; }

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU64();
            GuildId = reader.ReadU64();
            GuildName = reader.ReadStr();
            InviterId = reader.ReadStr();
            InviteeId = reader.ReadStr();
            Time = reader.ReadU64();
            Unknown6 = reader.ReadStr();
            Type = reader.ReadU32();
            Unknown8 = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Id);
            writer.WriteU64(GuildId);
            writer.WriteStr(GuildName);
            writer.WriteStr(InviterId);
            writer.WriteStr(InviteeId);
            writer.WriteU64(Time);
            writer.WriteStr(Unknown6);
            writer.WriteU32(Type);
            writer.WriteU32(Unknown8);
        }
    }
}
