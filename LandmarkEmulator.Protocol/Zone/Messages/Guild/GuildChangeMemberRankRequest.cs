// GuildBase 0x83 sub ChangeMemberRank (C>S): GuildChangeMemberRankRequest (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildChangeMemberRankPacket, 0x83 sub 0xA, C>S (writer FUN_142e442b0; Lua Guild.PromoteMember / DemoteMember /
    /// ChangeMemberRank, Internal/Social/GuildRankChanges.cs has the senders) [P class]: <c>{u64 guild, u64 member, str, u64,
    /// str rank name, u32, str comment, u8, u8, u32}</c>; the server reads up to the comment. The server's answer has the same
    /// layout (<see cref="GuildChangeMemberRank"/>). Strict, as the server always read it (a short body is dropped); bytes after the fields were never read and are
    /// the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.ChangeMemberRank, Direction.ToServer)]
    public sealed class GuildChangeMemberRankRequest : ZoneMessage
    {
        /// <summary>The guild (not checked: the changer's own guild is used).</summary>
        public ulong GuildId { get; set; }
        /// <summary>The member whose rank changes.</summary>
        public ulong MemberGuid { get; set; }
        /// <summary>Not read by the server.</summary>
        public string MemberName { get; set; } = "";
        /// <summary>Not read by the server.</summary>
        public ulong ChangerGuid { get; set; }
        /// <summary>The rank name asked for (argument 3).</summary>
        public string Rank { get; set; } = "";
        /// <summary>Not read by the server (the answer's rank id field).</summary>
        public uint Unknown5 { get; set; }
        /// <summary>Argument 4: a comment, or a rank name (the server tries both).</summary>
        public string Comment { get; set; } = "";
        /// <summary>Bytes after the fields: never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            GuildId = reader.ReadU64();
            MemberGuid = reader.ReadU64();
            MemberName = reader.ReadStr();
            ChangerGuid = reader.ReadU64();
            Rank = reader.ReadStr();
            Unknown5 = reader.ReadU32();
            Comment = reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(GuildId);
            writer.WriteU64(MemberGuid);
            writer.WriteStr(MemberName);
            writer.WriteU64(ChangerGuid);
            writer.WriteStr(Rank);
            writer.WriteU32(Unknown5);
            writer.WriteStr(Comment);
            writer.WriteBytes(Tail);
        }
    }
}
