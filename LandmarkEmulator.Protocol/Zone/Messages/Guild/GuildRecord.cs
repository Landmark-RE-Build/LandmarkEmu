// GuildBase 0x83 record GuildRecord (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One guild as GuildData and GuildDataFull carry it (element reader FUN_142ee4750; core FUN_142e45dc0) [P]: the core <c>{u64
    /// id, str name, str alias (+0xa8, the members' nameplate tag: the servers write the name), 4 str, str description (+0x108),
    /// u64 leader, str app data (+0x168, GuildGameData XML), u64, 3 u32, str motd, str, u64}</c>, then u32 n members, u32 n
    /// invitations, u32 n News rows, u64, an empty u32 list (element layout not traced: Read refuses another count), bool,
    /// bool, str, u32 n str.
    /// </summary>
    public sealed class GuildRecord : IZoneRecord
    {
        /// <summary>The smallest guild on the wire.</summary>
        public const uint MinimumSize = 118;

        public ulong Id { get; set; }
        public string Name { get; set; } = "";
        /// <summary>The nameplate tag (the guild name).</summary>
        public string Alias { get; set; } = "";
        public string Unknown3 { get; set; } = "";
        public string Unknown4 { get; set; } = "";
        public string Unknown5 { get; set; } = "";
        public string Unknown6 { get; set; } = "";
        public string Description { get; set; } = "";
        public ulong LeaderGuid { get; set; }
        /// <summary>GuildGameData XML.</summary>
        public string AppData { get; set; } = "";
        public ulong Unknown10 { get; set; }
        public uint Unknown11 { get; set; }
        public uint Unknown12 { get; set; }
        public uint Unknown13 { get; set; }
        public string Motd { get; set; } = "";
        public string Unknown15 { get; set; } = "";
        public ulong Unknown16 { get; set; }
        public List<GuildMember> Members { get; set; } = new();
        /// <summary>Written empty by the servers.</summary>
        public List<GuildInvitation> Invitations { get; set; } = new();
        public List<GuildLogRow> News { get; set; } = new();
        public ulong Unknown20 { get; set; }
        public bool Unknown22 { get; set; }
        public bool Unknown23 { get; set; }
        public string Unknown24 { get; set; } = "";
        public List<string> Unknown25 { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU64();
            Name = reader.ReadStr();
            Alias = reader.ReadStr();
            Unknown3 = reader.ReadStr();
            Unknown4 = reader.ReadStr();
            Unknown5 = reader.ReadStr();
            Unknown6 = reader.ReadStr();
            Description = reader.ReadStr();
            LeaderGuid = reader.ReadU64();
            AppData = reader.ReadStr();
            Unknown10 = reader.ReadU64();
            Unknown11 = reader.ReadU32();
            Unknown12 = reader.ReadU32();
            Unknown13 = reader.ReadU32();
            Motd = reader.ReadStr();
            Unknown15 = reader.ReadStr();
            Unknown16 = reader.ReadU64();
            Members = reader.ReadRecords<GuildMember>(GuildMember.MinimumSize);
            Invitations = reader.ReadRecords<GuildInvitation>(GuildInvitation.MinimumSize);
            News = reader.ReadRecords<GuildLogRow>(GuildLogRow.MinimumSize);
            Unknown20 = reader.ReadU64();
            GuildWire.ReadEmptyList(reader);
            Unknown22 = reader.ReadBool();
            Unknown23 = reader.ReadBool();
            Unknown24 = reader.ReadStr();
            Unknown25 = reader.ReadList(x => x.ReadStr(), 4);
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Id);
            writer.WriteStr(Name);
            writer.WriteStr(Alias);
            writer.WriteStr(Unknown3);
            writer.WriteStr(Unknown4);
            writer.WriteStr(Unknown5);
            writer.WriteStr(Unknown6);
            writer.WriteStr(Description);
            writer.WriteU64(LeaderGuid);
            writer.WriteStr(AppData);
            writer.WriteU64(Unknown10);
            writer.WriteU32(Unknown11);
            writer.WriteU32(Unknown12);
            writer.WriteU32(Unknown13);
            writer.WriteStr(Motd);
            writer.WriteStr(Unknown15);
            writer.WriteU64(Unknown16);
            writer.WriteRecords(Members);
            writer.WriteRecords(Invitations);
            writer.WriteRecords(News);
            writer.WriteU64(Unknown20);
            writer.WriteU32(0);
            writer.WriteBool(Unknown22);
            writer.WriteBool(Unknown23);
            writer.WriteStr(Unknown24);
            writer.WriteList(Unknown25, (x, s) => x.WriteStr(s));
        }
    }
}
