// GuildService.News.cs: part of the partial class GuildService (main file: GuildService.cs).
//
// The guild window's News tab: log rows (kept, saved with the guild, capped) and their AddLog / RemoveLog packets.

namespace LandmarkEmulator.SocialServer
{
    public sealed partial class GuildService
    {
        // ---- News (guild log; as WorldServer Game/Social/Guilds.cs) ----------------------------------------------------------

        /// <summary>
        /// One News row: u32 id, string source, string target, string type, u64 time (Unix seconds), u32 rank, u32 new
        /// rank, string comment, string app data (client entry reader FUN_142e45fe0; texts by type, FUN_142e5c9a0).
        /// </summary>
        private sealed class LogEntry
        {
            public uint Id { get; set; }
            public string Type { get; set; } = "";
            public string Source { get; set; } = "";
            public string Target { get; set; } = "";
            public long Time { get; set; }
            public uint Rank { get; set; }
            public uint NewRank { get; set; }
        }

        private const string LogJoined = "Guild.Joined", LogQuit = "Guild.Quit", LogKicked = "Guild.Kicked",
            LogPromoted = "Guild.Promoted", LogDemoted = "Guild.Demoted", LogNewLeader = "Guild.NewLeader",
            LogCreateRank = "CreateRank", LogUpdateRank = "UpdateRank", LogDeleteRank = "DeleteRank";
        /// <summary>Rows kept per guild [I].</summary>
        private const int MaxLog = 100;

        private static List<LogEntry> ParseLog(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new List<LogEntry>();
            try
            {
                return System.Text.Json.JsonSerializer.Deserialize<List<LogEntry>>(json) ?? new List<LogEntry>();
            }
            catch (System.Text.Json.JsonException)
            {
                return new List<LogEntry>();
            }
        }

        /// <summary>A News row as the client reads it (<see cref="GuildLogEntry"/>).</summary>
        private static GuildLogEntry LogRecord(LogEntry entry) => new()
        {
            Id = entry.Id,
            Source = entry.Source ?? "",
            Target = entry.Target ?? "",
            Type = entry.Type ?? "",
            Time = (ulong)entry.Time,
            Rank = entry.Rank,
            NewRank = entry.NewRank,
        };

        /// <summary>Adds a News row: kept (newest <see cref="MaxLog"/>), saved with the guild, sent to the online members.</summary>
        private void AddLog(Guild guild, string type, string source, string target, uint rank = 0, uint newRank = 0)
        {
            var entry = new LogEntry
            {
                Id = guild.Log.Count == 0 ? 1 : guild.Log.Max(e => e.Id) + 1,
                Type = type, Source = source ?? "", Target = target ?? "",
                Time = DateTimeOffset.UtcNow.ToUnixTimeSeconds(), Rank = rank, NewRank = newRank
            };
            guild.Log.Add(entry);
            List<uint> dropped = null;
            if (guild.Log.Count > MaxLog)
            {
                dropped = guild.Log.Take(guild.Log.Count - MaxLog).Select(e => e.Id).ToList();
                guild.Log.RemoveRange(0, guild.Log.Count - MaxLog);
            }
            SaveGuild(guild);
            ulong id = guild.Model.Id;
            // The rows the cap dropped leave the online members' News tab too (GuildRemoveLogUpdate 0x1B).
            if (dropped is { Count: > 0 })
                SendToMembers(guild, BuildRemoveLog(id, dropped));
            SendToMembers(guild, new GuildAddLogUpdate { Entry = LogRecord(entry), GuildId = id });
        }

        /// <summary>GuildRemoveLogUpdate (0x1B; reader FUN_142ee5580) [P]: u32 n × u32 row id, u64 guild.</summary>
        private static GuildRemoveLogUpdate BuildRemoveLog(ulong guildId, IReadOnlyCollection<uint> rowIds)
            => new() { RowIds = rowIds.ToList(), GuildId = guildId };
    }
}
