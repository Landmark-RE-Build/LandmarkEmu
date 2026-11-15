namespace LandmarkEmulator.SocialServer
{
    /// <summary>
    /// Guilds for every world (social-service.md §5.1 item 4, §6 step 5), moved out of the world server's Game/Social/Guilds.cs
    /// with the same client behaviour; now members on any world see each other online and in the roster (Location
    /// "world:zone"), as live's shared guilds did. Client side (traced, see Game/Social/Guilds.cs):
    /// GuildBase 0x83 (wire bytes 83 00, u16 sub; client dispatcher FUN_142e539f0):
    /// <list type="bullet">
    /// <item>client → server, handed on by the zone as ClientRequestForward (family 0x83): 1 Create {string}, 2 Disband,
    /// 4 Invite {u64 guild, u64, string name}, 5 InviteReply {u64, u8 accept}, 0x0A ChangeMemberRank, 0x0B Motd {u64,
    /// string}, 0x0C Kick {u64 guild, u64 member, string}, 0x0D Quit, 0x0E UpdateRank, 0x0F Description, 0x10 Mute, 0x11
    /// AppDataField.</item>
    /// <item>server → client: 2 Disband, 0x0A ChangeMemberRank, 0x0B Motd, 0x0E UpdateRank, 0x13 GuildData, 0x15 AddMember,
    /// 0x16 RemoveMember, 0x17 UpdateInvitation, 0x18 MemberOnlineStatus, 0x19 GuildNotification, and (OPEN-LEADS L174)
    /// 0x12 GuildDataFull (empty, at entry for a player in no guild), 0x14 GuildInvitations (at entry), 0x1B
    /// GuildRemoveLogUpdate (News rows the cap drops). The invitee's popup is queued by the client itself from an
    /// invitation of type 1 addressed to it (accepting sends InviteReply), as WorldServer Game/Social/Guilds.cs.</item>
    /// </list>
    /// Online means: counted online by presence (connected, or in its leave grace on a world change), on any world.
    /// The zone keeps what it needs for guild chat (while chat lines still go through the zone) from
    /// SocialStateForZone (guild id / name, officer-chat and mute bits), pushed whenever they change; the "join a guild"
    /// goal runs in the zone on GuildJoined. Mutes are kept while the service runs, as before.
    /// </summary>
    public sealed partial class GuildService
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        public const ushort CreateSub = 1, DisbandSub = 2, InviteSub = 4, InviteReplySub = 5, InviteRevokeSub = 6,
            ChangeMemberRankSub = 0x0A,
            MotdSub = 0x0B, KickSub = 0x0C, QuitSub = 0x0D, UpdateRankSub = 0x0E, DescriptionSub = 0x0F, MuteSub = 0x10,
            AppDataFieldSub = 0x11, DataFullSub = 0x12, DataSub = 0x13, InvitationsSub = 0x14, AddMemberSub = 0x15,
            RemoveMemberSub = 0x16, UpdateInvitationSub = 0x17, OnlineStatusSub = 0x18, NotificationSub = 0x19, RemoveLogSub = 0x1B;
        public const uint LeaderRank = 1, MemberRank = 2, OfficerRank = 3;
        /// <summary>Chat channels (ChatChannels.txt rows 6 / 7, wire ids 5 / 6): guild chat and officer chat.</summary>
        public const ushort ChatChannel = 5, OfficerChatChannel = 6;
        public const string JoinOfficerChat = "JoinOfficerChat", MuteGuildChat = "MuteGuildChat", MuteOfficerChat = "MuteOfficerChat";
        /// <summary>Client constant Guild.MaxMembers.</summary>
        private const int MaxMembers = 250;
        private static readonly TimeSpan InviteLifetime = TimeSpan.FromMinutes(5);

        private static readonly string[] OfficerPermissions =
            { "CreateGuildInvite", "ViewGuildInvites", "KickFromGuild", "ChangeMemberRank", "UpdateMotd", "ViewGuildLog",
              JoinOfficerChat, MuteGuildChat };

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

        private sealed class Guild
        {
            public SocialGuildModel Model;
            public List<Rank> Ranks = DefaultRanks();
            /// <summary>The News tab's rows, oldest first (<see cref="AddLog"/>).</summary>
            public List<LogEntry> Log = new();
            /// <summary>Character guid → (name, rank).</summary>
            public readonly Dictionary<ulong, (string Name, uint Rank)> Members = new();
        }

        private readonly SocialHub hub;
        private readonly Dictionary<ulong, Guild> guilds = new();
        private readonly Dictionary<ulong, ulong> guildOf = new();
        /// <summary>Invitee guid → (guild, inviter name, inviter guid, when).</summary>
        private readonly Dictionary<ulong, (ulong Id, ulong Guild, string From, ulong FromGuid, DateTime At)> invites = new();

        /// <summary>
        /// UpdateInvitation states (client FUN_142e56100; as WorldServer Game/Social/Guilds.cs): 0 adds the invitation to the
        /// player's list; 1 removes it with "…has been revoked." (9405), 2 silently, 3 with "You have declined…" (9415)
        /// for the invitee, "[target] has declined…" (9407) for anyone else.
        /// </summary>
        private const uint InvitationOpen = 0, InvitationRevoked = 1, InvitationClosed = 2, InvitationDeclined = 3;
        /// <summary>(guild, channel, member) → muted until (UTC; MaxValue = until unmuted).</summary>
        private readonly Dictionary<(ulong Guild, ushort Channel, ulong Member), DateTime> mutes = new();
        private ulong nextInviteId = 1;

        public GuildService(SocialHub hub) => this.hub = hub;

        /// <summary>Loads every guild and membership (at start).</summary>
        public void Load()
        {
            foreach (SocialGuildModel model in hub.Store.GetGuilds())
                guilds[model.Id] = new Guild { Model = model, Ranks = ParseRanks(model.Ranks), Log = ParseLog(model.Log) };
            IReadOnlyList<SocialGuildMemberModel> members = hub.Store.GetGuildMembers();
            var names = hub.Store.GetCharacters(members.Select(m => m.CharacterGuid).ToList()).ToDictionary(c => c.Guid, c => c.Name);
            foreach (SocialGuildMemberModel member in members)
                if (guilds.TryGetValue(member.GuildId, out Guild guild))
                {
                    guild.Members[member.CharacterGuid] = (names.GetValueOrDefault(member.CharacterGuid, "?"), member.RankId);
                    guildOf[member.CharacterGuid] = member.GuildId;
                }
            log.Info($"Loaded {guilds.Count} guild(s), {guildOf.Count} member(s).");
        }

        private void SaveGuild(Guild guild)
        {
            guild.Model.Ranks = System.Text.Json.JsonSerializer.Serialize(guild.Ranks);
            guild.Model.Log = System.Text.Json.JsonSerializer.Serialize(guild.Log);
            hub.Store.SaveGuild(guild.Model);
        }
    }
}
