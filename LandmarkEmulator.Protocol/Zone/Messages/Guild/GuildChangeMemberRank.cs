// GuildBase 0x83 sub ChangeMemberRank (S>C): GuildChangeMemberRank (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildChangeMemberRankPacket, 0x83 sub 0xA, S>C (0.695 reader FUN_142ee4550, handler FUN_142ef15e0 moves the member in every
    /// online roster and shows the promote / demote line) [P]: <c>{u64 guild, u64 member, str member name, u64 changer, str
    /// changer name, u32 rank, str (+0x68), bool (+0x80), bool (+0x81, picks the message variant [I]), u32 (+0x84)}</c>. The
    /// client drops a body that is not read to its end; the last four are written as the client fills its own copy
    /// (FUN_142ef91f0): "", false, false, 0.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.ChangeMemberRank, Direction.ToClient)]
    public sealed class GuildChangeMemberRank : ZoneMessage
    {
        public ulong GuildId { get; set; }
        public ulong MemberGuid { get; set; }
        public string MemberName { get; set; } = "";
        public ulong ChangerGuid { get; set; }
        public string ChangerName { get; set; } = "";
        /// <summary>The new rank id.</summary>
        public uint Rank { get; set; }
        public string Unknown6 { get; set; } = "";
        public bool Unknown7 { get; set; }
        public bool Unknown8 { get; set; }
        public uint Unknown9 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            GuildId = reader.ReadU64();
            MemberGuid = reader.ReadU64();
            MemberName = reader.ReadStr();
            ChangerGuid = reader.ReadU64();
            ChangerName = reader.ReadStr();
            Rank = reader.ReadU32();
            Unknown6 = reader.ReadStr();
            Unknown7 = reader.ReadBool();
            Unknown8 = reader.ReadBool();
            Unknown9 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(GuildId);
            writer.WriteU64(MemberGuid);
            writer.WriteStr(MemberName);
            writer.WriteU64(ChangerGuid);
            writer.WriteStr(ChangerName);
            writer.WriteU32(Rank);
            writer.WriteStr(Unknown6);
            writer.WriteBool(Unknown7);
            writer.WriteBool(Unknown8);
            writer.WriteU32(Unknown9);
        }
    }
}
