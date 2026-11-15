// GuildBase 0x83 record GuildMember (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One member of a guild (0.589 reader FUN_142e463f0) [P]: <c>{str guid in decimal (the client parses it), u64 guid, u32 rank
    /// id, u64, str game data, bool online, u64}</c>. Used by <see cref="GuildRecord"/> and <see cref="GuildAddMember"/>.
    /// </summary>
    public sealed class GuildMember : IZoneRecord
    {
        /// <summary>The smallest member on the wire.</summary>
        public const uint MinimumSize = 37;

        /// <summary>A member as the servers write it.</summary>
        public static GuildMember Of(ulong guid, uint rank, string gameData, bool online)
            => new() { GuidText = guid.ToString(), Guid = guid, Rank = rank, GameData = gameData ?? "", Online = online };

        /// <summary>The guid as a decimal string.</summary>
        public string GuidText { get; set; } = "";
        public ulong Guid { get; set; }
        /// <summary>The rank id.</summary>
        public uint Rank { get; set; }
        /// <summary>Written as 0; meaning open.</summary>
        public ulong Unknown3 { get; set; }
        /// <summary>The MemberGameData XML element the roster shows (LastOnline, LastZone, LastWorld).</summary>
        public string GameData { get; set; } = "";
        public bool Online { get; set; }
        /// <summary>Written as 0; meaning open.</summary>
        public ulong Unknown6 { get; set; }

        public void Read(GamePacketReader reader)
        {
            GuidText = reader.ReadStr();
            Guid = reader.ReadU64();
            Rank = reader.ReadU32();
            Unknown3 = reader.ReadU64();
            GameData = reader.ReadStr();
            Online = reader.ReadBool();
            Unknown6 = reader.ReadU64();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteStr(GuidText);
            writer.WriteU64(Guid);
            writer.WriteU32(Rank);
            writer.WriteU64(Unknown3);
            writer.WriteStr(GameData);
            writer.WriteBool(Online);
            writer.WriteU64(Unknown6);
        }
    }
}
