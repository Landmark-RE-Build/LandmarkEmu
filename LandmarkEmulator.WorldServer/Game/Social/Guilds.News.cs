// Guilds.News.cs: part of the partial class Guilds (main file: Guilds.cs).
//
// The guild window's News tab: log rows (kept, saved as JSON, capped) and their AddLog / RemoveLog packets.

namespace LandmarkEmulator.WorldServer.Game.Social
{
    public static partial class Guilds
    {
        // ---- News (guild log) -----------------------------------------------------------------------------------------

        /// <summary>
        /// One row of the guild window's News tab (GameData.Character.GuildLogEntries; 0.589 / 0.695 NewsView). Wire
        /// (entry reader FUN_142e45fe0): u32 id, string source, string target, string type, u64 time (Unix seconds, shown
        /// in local time, FUN_142ab5cc0), u32 rank, u32 new rank, string comment, string app data. The client turns the
        /// type into text (FUN_142e5c9a0): Guild.Joined / Guild.Quit "[source] …", Guild.Kicked "[target] … by [source]",
        /// Guild.Promoted / Guild.Demoted "[target] … to [new rank] by [source]", Guild.NewLeader "[target] …", and
        /// CreateRank / UpdateRank / DeleteRank naming the rank (looked up in the guild's ranks).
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
        /// <summary>Rows kept per guild [I: live's limit isn't known].</summary>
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

        /// <summary>Adds a News row: kept (newest <see cref="MaxLog"/>), saved, and sent to the online members.</summary>
        private static void AddLog(Guild guild, string type, string source, string target, uint rank = 0, uint newRank = 0)
        {
            LogEntry entry;
            string json;
            List<uint> dropped = null;
            lock (sync)
            {
                entry = new LogEntry
                {
                    Id = guild.Log.Count == 0 ? 1 : guild.Log.Max(e => e.Id) + 1,
                    Type = type, Source = source ?? "", Target = target ?? "",
                    Time = GameClock.UtcNowOffset.ToUnixTimeSeconds(), Rank = rank, NewRank = newRank
                };
                guild.Log.Add(entry);
                if (guild.Log.Count > MaxLog)
                {
                    dropped = guild.Log.Take(guild.Log.Count - MaxLog).Select(e => e.Id).ToList();
                    guild.Log.RemoveRange(0, guild.Log.Count - MaxLog);
                }
                json = System.Text.Json.JsonSerializer.Serialize(guild.Log);
            }
            guild.Model.Log = json;
            ulong id = guild.Model.Id;
            Db.Characters.SaveFields(new GuildModel { Id = id },
                model => model.Log = json, nameof(GuildModel.Log));
            // The oldest rows the cap dropped leave the online members' News tab too (it kept them until a relog).
            if (dropped is { Count: > 0 })
                SendToMembers(guild, BuildRemoveLog(id, dropped));
            // GuildAddLogUpdate (sub 0x1A, reader FUN_142e454f0): a row, then u64 guild.
            SendToMembers(guild, new GuildAddLogUpdate { Entry = LogRecord(entry), GuildId = id });
        }

        /// <summary>
        /// GuildRemoveLogUpdate (sub 0x1B; reader FUN_142ee5580, handler FUN_142ef3a50) [P]: u32 n × u32 row id
        /// (FUN_142ee79b0), u64 guild. The client removes those rows from that guild's News map (guild +0x88, row id at
        /// +0xb8) and from the GuildLogEntries data source. Consumed exactly.
        /// </summary>
        public static GuildRemoveLogUpdate BuildRemoveLog(ulong guildId, IReadOnlyCollection<uint> rowIds)
            => new() { RowIds = rowIds.ToList(), GuildId = guildId };
    }
}
