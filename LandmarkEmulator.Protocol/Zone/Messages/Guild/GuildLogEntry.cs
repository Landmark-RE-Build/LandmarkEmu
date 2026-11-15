// GuildBase 0x83 record GuildLogEntry (rewrite Phase 4, lane L1b; Game/Social/Guilds*.cs and SocialServer/GuildService*.cs
// wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One row of the guild window's News tab (entry reader FUN_142e45fe0) [P]: <c>{u32 id, str source, str target, str type,
    /// u64 time (Unix seconds), u32 rank, u32 new rank, str comment, str app data}</c>. The client turns the type into text
    /// (Guild.Joined, Guild.Quit, Guild.Kicked, Guild.Promoted, Guild.Demoted, Guild.NewLeader, CreateRank, UpdateRank,
    /// DeleteRank).
    /// </summary>
    public sealed class GuildLogEntry : IZoneRecord
    {
        /// <summary>The smallest row on the wire.</summary>
        public const uint MinimumSize = 40;

        public uint Id { get; set; }
        public string Source { get; set; } = "";
        public string Target { get; set; } = "";
        public string Type { get; set; } = "";
        /// <summary>Unix seconds.</summary>
        public ulong Time { get; set; }
        public uint Rank { get; set; }
        public uint NewRank { get; set; }
        /// <summary>Written empty.</summary>
        public string Comment { get; set; } = "";
        /// <summary>Written empty.</summary>
        public string AppData { get; set; } = "";

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU32();
            Source = reader.ReadStr();
            Target = reader.ReadStr();
            Type = reader.ReadStr();
            Time = reader.ReadU64();
            Rank = reader.ReadU32();
            NewRank = reader.ReadU32();
            Comment = reader.ReadStr();
            AppData = reader.ReadStr();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Id);
            writer.WriteStr(Source);
            writer.WriteStr(Target);
            writer.WriteStr(Type);
            writer.WriteU64(Time);
            writer.WriteU32(Rank);
            writer.WriteU32(NewRank);
            writer.WriteStr(Comment);
            writer.WriteStr(AppData);
        }
    }
}
