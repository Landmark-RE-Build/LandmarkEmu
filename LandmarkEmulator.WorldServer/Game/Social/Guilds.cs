namespace LandmarkEmulator.WorldServer.Game.Social
{
    /// <summary>
    /// Guilds (stored in guild / guild_member). The client shows a guild in its guild window (N key), a Guild
    /// section in the Friends window, a Guild chat tab (chat channel 5) and its MOTD. Driven by slash commands
    /// ("/guild_debug create 'Name'", "/guildinvite Name", "/guild_debug accept|decline invite …", "/guildmotd text",
    /// "/guildquit", "/guild_debug disband").
    /// GuildBase 0x83, u16 sub (client dispatcher FUN_142e539f0):
    /// - client → server: 1 Create {string name}; 4 Invite {u64 guild, u64, string name}; 5 InviteReply;
    ///   0x0B Motd {u64 guild, string motd, …}; 0x0D Quit {u64 guild}.
    /// - server → client: 2 Disband {u64 guild}; 0x0B Motd {u64 guild, string motd, string by, u64};
    ///   0x0E UpdateRank {u64 guild, rank, u32 action}; 0x13 GuildData {guild, names}; 0x15 AddMember {u64 guild,
    ///   member, string, u64, u64, string}; 0x16 RemoveMember {u64 guild, string, u64, string};
    ///   0x17 UpdateInvitation {invitation, string from, string to, u32 state (0 new → "GAQGuildInvite" popup)};
    ///   0x18 MemberOnlineStatus {u64 guild, u64 member, u8 online}; at world entry 0x14 GuildInvitations (the player's
    ///   open invitations; empty for most) and, for a player in no guild, an empty 0x12 GuildDataFull; 0x1B
    ///   GuildRemoveLogUpdate when the News cap drops old rows (OPEN-LEADS L174).
    /// guild (FUN_142e459c0): core {u64 id, string name, 6 strings, u64 leader, string, u64, 3 × u32,
    /// string motd, string, u64} (FUN_142e45dc0), members u32 n × member, u32 n × invitation, u32 n × {u32 key, log},
    /// u64, u32 n × {…}, bool, {bool, string, u32 n × string}. member (FUN_142e463f0): {string guid in decimal (the
    /// client parses it, FUN_142b72df0), u64 guid, u32 rank id, u64, string, u8, u64}. names (FUN_142e48d10):
    /// u32 n × {u64 guid, string name}. invitation (FUN_142e46150): {u64 id, u64 guild, string guild name, string,
    /// string, u64, string invitee guid (decimal), u32, u32}.
    /// The invitee's Accept / Decline popup (Game Action Queue item GaqItemGuildInvite "GAQGuildInvite", kind 6) is
    /// queued by the client itself from an invitation of type 1 addressed to it (UpdateInvitation state 0 or
    /// GuildInvitations; FUN_142ef4e00 / FUN_142ef25f0 → FUN_1433da9d0), once per invitation id. Until 2026-10-18 the server
    /// sent type 0 plus a Notifications 0x01 ListNotifications kind-6 entry instead; that entry's "subject" (+0x180) is
    /// the invitation id (looked up in the invitation list, FUN_142ef0e10, for the guild and inviter names) [P], not the
    /// guild id it carried, so that popup showed no guild name. Notifications is the client's restore path for queue
    /// entries it saved at shutdown; it is no longer used for guilds.
    /// Ranks carry permission names the client checks itself (FUN_1439960b0); the server checks the same.
    /// Packets go only to the guild's online members.
    /// Part of the social service: callers outside it use <see cref="Social.SocialServices"/> (LocalSocialService runs
    /// this code; social-service.md §6 step 1).
    /// </summary>
    public static partial class Guilds
    {
        /// <summary>Size of each world's guild id range when worlds share the character database.</summary>
        private const ulong GuildIdRange = 0x100000ul;

        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        public const ushort CreateSub = 1, DisbandSub = 2, InviteSub = 4, InviteReplySub = 5, MotdSub = 0x0B,
            QuitSub = 0x0D, UpdateRankSub = 0x0E, DataFullSub = 0x12, DataSub = 0x13, InvitationsSub = 0x14, AddMemberSub = 0x15,
            RemoveMemberSub = 0x16, UpdateInvitationSub = 0x17, OnlineStatusSub = 0x18, InviteRevokeSub = 6, RemoveLogSub = 0x1B;

        /// <summary>
        /// UpdateInvitation states (client FUN_142e56100): 0 adds / updates the invitation in the player's list; 1, 2 and 3
        /// remove it — 1 with "The invitation to join [guild] has been revoked." (UI.GuildInvitationRevoked, text 9405),
        /// 2 silently, 3 with "You have declined the invitation to join [guild]." (9415) when the invitee field is the
        /// player, else "[target] has declined the invitation to join the Guild." (9407).
        /// </summary>
        private const uint InvitationOpen = 0, InvitationRevoked = 1, InvitationClosed = 2, InvitationDeclined = 3;
        public const uint LeaderRank = 1, MemberRank = 2, OfficerRank = 3;
        public const ushort ChangeMemberRankSub = 0x0A, KickSub = 0x0C, DescriptionSub = 0x0F, MuteSub = 0x10, AppDataFieldSub = 0x11;

        private static readonly string[] OfficerPermissions =
            { "CreateGuildInvite", "ViewGuildInvites", "KickFromGuild", "ChangeMemberRank", "UpdateMotd", "ViewGuildLog",
              JoinOfficerChat, MuteGuildChat };
        /// <summary>Chat channels (ChatChannels.txt rows 6 / 7, wire ids 5 / 6): guild chat and officer chat.</summary>
        public const ushort ChatChannel = 5, OfficerChatChannel = 6;
        /// <summary>
        /// Rank permissions the client checks but its rank editor never lists (string table at 0x145218798, next to
        /// Guild.MaxMembers): JoinOfficerChat makes the client join chat channel 6 (FUN_142e5c120, on every guild /
        /// rank update), MuteGuildChat / MuteOfficerChat allow "/guild mute_member" for channel 5 / 6 (FUN_142e5ae70).
        /// </summary>
        public const string JoinOfficerChat = "JoinOfficerChat", MuteGuildChat = "MuteGuildChat", MuteOfficerChat = "MuteOfficerChat";
        /// <summary>Client constant Guild.MaxMembers (250; the 2016 wiki's guild page says the same).</summary>
        private const int MaxMembers = 250;
        private static readonly TimeSpan InviteLifetime = TimeSpan.FromMinutes(5);

        public static readonly string[] AllPermissions =
        {
            "DisbandGuild", "CreateGuildInvite", "ReplyGuildPetition", "RevokeGuildInvite", "ViewGuildInvites",
            "TransferGuildLeadership", "ChangeMemberRank", "KickFromGuild", "ViewGuildLog", "ModifyGuildLog",
            "ModifyRanks", "UpdateMotd", "UpdateDesc", "RenameGuild", JoinOfficerChat, MuteGuildChat, MuteOfficerChat,
        };

        /// <summary>A guild rank: id (members carry it), level (1 highest), name and permission names.</summary>
        public sealed class Rank
        {
            public uint Id { get; set; }
            public uint Level { get; set; }
            public string Name { get; set; }
            public List<string> Permissions { get; set; } = new();
        }

        private class Guild
        {
            public GuildModel Model;
            public List<Rank> Ranks = DefaultRanks();
            /// <summary>The News tab's rows, oldest first (<see cref="AddLog"/>).</summary>
            public List<LogEntry> Log = new();
            /// <summary>Character id → (name, rank).</summary>
            public readonly Dictionary<ulong, (string Name, uint Rank)> Members = new();
        }

        private static readonly object sync = new();
        private static Dictionary<ulong, Guild> guilds;
        private static readonly Dictionary<ulong, ulong> guildOf = new();
        /// <summary>Invitee character id → (invitation id, guild id, inviter name and id, when).</summary>
        private static readonly Dictionary<ulong, (ulong Id, ulong Guild, string From, ulong FromGuid, DateTime At)> invites = new();
        private static ulong nextInviteId = 1;

        /// <summary>
        /// Loads all guilds and their members from the database the first time guilds are needed.
        /// </summary>
        private static void EnsureLoaded()
        {
            if (guilds != null)
                return;
            var database = Db.Characters;
            var loaded = database.GetGuilds().ToDictionary(g => g.Id, g => new Guild { Model = g, Ranks = ParseRanks(g.Ranks), Log = ParseLog(g.Log) });
            var members = database.GetGuildMembers();
            var names = database.GetCharacterNames(members.Select(m => m.CharacterId));
            foreach (GuildMemberModel member in members)
                if (loaded.TryGetValue(member.GuildId, out Guild guild))
                {
                    guild.Members[member.CharacterId] = (names.GetValueOrDefault(member.CharacterId, "?"), member.RankId);
                    guildOf[member.CharacterId] = member.GuildId;
                }
            guilds = loaded;
            log.Info($"Loaded {guilds.Count} guild(s).");
        }

        /// <summary>(guild, channel, member) -> muted until (UTC; MaxValue = until unmuted). Kept while the server runs.</summary>
        private static readonly Dictionary<(ulong Guild, ushort Channel, ulong Member), DateTime> mutes = new();
    }
}
