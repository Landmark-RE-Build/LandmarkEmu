// GuildBase 0x83 sub UpdateRank (S>C): GuildUpdateRank (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GuildUpdateRankPacket, 0x83 sub 0xE, S>C (0.589 FUN_142e46c20) [P class]: <c>{u64 guild, rank {u32 level, str name, u32,
    /// str, u32, u32 n x str permission, u32, u32, an empty u32 list (element layout not traced: Read refuses another count),
    /// str, u32 rank id}, u32 action (1 set, 2 removes)}</c>. Ranks carry the permission names the client checks itself.
    /// </summary>
    [ZoneMessage(ZoneBase.Guild, GuildSub.UpdateRank, Direction.ToClient)]
    public sealed class GuildUpdateRank : ZoneMessage
    {
        /// <summary>The actions.</summary>
        public const uint ActionSet = 1, ActionRemove = 2;

        public ulong GuildId { get; set; }
        /// <summary>1 is the highest.</summary>
        public uint Level { get; set; }
        public string Name { get; set; } = "";
        public uint Unknown3 { get; set; }
        public string Unknown4 { get; set; } = "";
        public uint Unknown5 { get; set; }
        public List<string> Permissions { get; set; } = new();
        public uint Unknown7 { get; set; }
        public uint Unknown8 { get; set; }
        public string Unknown10 { get; set; } = "";
        public uint RankId { get; set; }
        /// <summary>1 sets the rank, 2 removes it.</summary>
        public uint Action { get; set; }

        public override void Read(GamePacketReader reader)
        {
            GuildId = reader.ReadU64();
            Level = reader.ReadU32();
            Name = reader.ReadStr();
            Unknown3 = reader.ReadU32();
            Unknown4 = reader.ReadStr();
            Unknown5 = reader.ReadU32();
            Permissions = reader.ReadList(x => x.ReadStr(), 4);
            Unknown7 = reader.ReadU32();
            Unknown8 = reader.ReadU32();
            GuildWire.ReadEmptyList(reader);
            Unknown10 = reader.ReadStr();
            RankId = reader.ReadU32();
            Action = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(GuildId);
            writer.WriteU32(Level);
            writer.WriteStr(Name);
            writer.WriteU32(Unknown3);
            writer.WriteStr(Unknown4);
            writer.WriteU32(Unknown5);
            writer.WriteList(Permissions, (x, s) => x.WriteStr(s));
            writer.WriteU32(Unknown7);
            writer.WriteU32(Unknown8);
            writer.WriteU32(0);
            writer.WriteStr(Unknown10);
            writer.WriteU32(RankId);
            writer.WriteU32(Action);
        }
    }
}
