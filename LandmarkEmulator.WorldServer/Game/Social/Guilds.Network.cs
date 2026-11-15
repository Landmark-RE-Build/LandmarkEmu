// Guilds.Network.cs: part of the partial class Guilds (main file: Guilds.cs).
//
// GuildBase packets to the clients: guild data and members, invitations, ranks, rank changes, notifications, and
// sending to a guild's online members (the models in Protocol/Zone/Messages/Guild/).

namespace LandmarkEmulator.WorldServer.Game.Social
{
    public static partial class Guilds
    {
        /// <summary>
        /// The whole guild again to every online member: GuildData resets the client's guild (its rank definitions too),
        /// so the ranks follow it — without them the window's own permission checks fail ("Guild.InsufficientRank").
        /// </summary>
        private static void ResendGuild(Guild guild)
        {
            foreach (Player member in OnlineMembers(guild))
                SendGuild(member, guild);
        }

        /// <summary>
        /// Sends a GuildBase packet to every online member (optionally all but one).
        /// </summary>
        private static void SendToMembers(Guild guild, ZoneMessage message, Player except = null)
        {
            ZonePacket packet = ZonePacket.Of(message);
            foreach (Player member in OnlineMembers(guild))
                if (member != except)
                    member.Send(packet);
        }

        /// <summary>The whole guild and its two ranks, to one member.</summary>
        private static void SendGuild(Player session, Guild guild)
        {
            session.Send(BuildData(guild));
            List<Rank> ranks;
            lock (sync)
                ranks = guild.Ranks.ToList();
            foreach (Rank r in ranks)
                session.Send(BuildRank(guild.Model.Id, r.Id, r.Level, r.Name, r.Permissions.ToArray()));
        }

        /// <summary>
        /// GuildData (sub 0x13): the guild core, its members (online flags), no invitations or log, and the name list. The
        /// client applies it only when consumed exactly.
        /// </summary>
        private static GuildData BuildData(Guild guild)
        {
            List<(ulong Id, string Name, uint Rank)> members;
            GuildModel model;
            List<LogEntry> news;
            lock (sync)
            {
                members = guild.Members.Select(m => (m.Key, m.Value.Name, m.Value.Rank)).ToList();
                model = guild.Model;
                news = guild.Log.ToList();
            }
            var online = PlayerManager.Snapshot().Select(s => s.PlayerGuid).ToHashSet();
            return new GuildData
            {
                Guild = new GuildRecord
                {
                    Id = model.Id,
                    Name = model.Name,
                    // Core +0xa8, the alias: the player's own nameplate tag (FUN_142eedd60 → FUN_142ec2610). The client's only
                    // alias request (Guild.Rename) sends the name for it, so it is the name (Social.GuildTags, L196 OL-1).
                    Alias = model.Name,
                    Description = model.Description ?? "",     // core +0x108: the window's Description (FUN_142e5c6f0)
                    LeaderGuid = model.LeaderId,
                    AppData = model.AppData ?? "",             // core +0x168: GuildGameData XML (keywords / tag, FUN_143b92050)
                    Motd = model.Motd ?? "",
                    Members = members.Select(m => Member(m.Id, m.Rank, online.Contains(m.Id))).ToList(),
                    // No invitations (list reader FUN_142e48340); the News rows (list reader FUN_142e47de0): u32 key, then
                    // the row.
                    News = news.Select(e => new GuildLogRow { Key = e.Id, Entry = LogRecord(e) }).ToList(),
                },
                Names = members.Select(m => new GuildCharacterName { Guid = m.Id, Name = m.Name }).ToList(),
            };
        }

        /// <summary>
        /// A member record. Its first field is the guid as a decimal string, which the client parses.
        /// </summary>
        private static GuildMember Member(ulong id, uint rank, bool online) => GuildMember.Of(id, rank, MemberGameData(id), online);

        /// <summary>
        /// The member's "game data" the roster shows (client parser FUN_143b92760, an XML element): LastZone and
        /// LastWorld are NAME TEXT ids (the Location column reads "world:zone"; 0 shows "UnknownWorld:UnknownZone"),
        /// LastOnline unix seconds. Online members report their current landscape, others the one they logged out on.
        /// </summary>
        private static string MemberGameData(ulong id)
        {
            Player session = PlayerManager.Snapshot().FirstOrDefault(p => p.PlayerGuid == id);
            uint zone;
            long lastOnline;
            if (session != null)
            {
                zone = session.ZoneId;
                lastOnline = GameClock.UtcNowOffset.ToUnixTimeSeconds();
            }
            else
            {
                var model = Db.Characters.GetCharacterById(id).GetAwaiter().GetResult();
                zone = model?.ZoneId ?? 0;
                lastOnline = model?.LastOnline is DateTime t
                    ? new DateTimeOffset(DateTime.SpecifyKind(t, DateTimeKind.Utc)).ToUnixTimeSeconds() : 0;
            }
            uint zoneName = Landscapes.Get(zone)?.NameText ?? 0;
            uint worldName = zoneName != 0 ? Landscapes.WorldNameText : 0;
            return $"<MemberGameData LastOnline=\"{lastOnline}\" BattleRank=\"0\" LastZone=\"{zoneName}\" LastWorld=\"{worldName}\" LastContinent=\"0\"/>";
        }

        /// <summary>
        /// AddMember (sub 0x15): a new member for the online members' lists.
        /// </summary>
        private static GuildAddMember BuildAddMember(Guild guild, ulong id, string name, uint rank)
            => new() { GuildId = guild.Model.Id, Member = Member(id, rank, true), Name = name };

        /// <summary>
        /// MemberOnlineStatus (sub 0x18 {u64 guild, u64 member, u8 online}).
        /// </summary>
        private static GuildMemberOnlineStatus OnlineStatus(Guild guild, ulong id, bool online)
            => new() { GuildId = guild.Model.Id, MemberGuid = id, Online = online };

        /// <summary>
        /// UpdateInvitation (sub 0x17; 0.589 reader FUN_142e46b40, 0.695 handler FUN_142ef4e00): the invitation
        /// (<see cref="Invitation"/>), string inviter name, string invitee name (the texts' [*source*] / [*target*]),
        /// u32 state (<see cref="InvitationOpen"/> …). State 0 adds / updates the client's entry and, when its type is 1 and
        /// the invitee is the player, queues the GAQGuildInvite popup (FUN_1433da9d0 -> FUN_1433da9e0, once per invitation id).
        /// </summary>
        private static GuildUpdateInvitation BuildInvitation(Guild guild, (ulong Id, ulong Guild, string From, ulong FromGuid, DateTime At) invite,
            ulong toGuid, string toName, uint state)
            => new() { Invitation = Invitation(guild.Model.Id, guild.Model.Name, invite, toGuid), InviterName = invite.From, InviteeName = toName, State = state };

        /// <summary>
        /// One invitation (Guild::GuildInvitationDetails; 0.695 reader FUN_142ee4ee0) [P]: u64 invitation id (+0x0, the
        /// client's list key and the popup's id), u64 guild (+0x8), string guild name (+0x10), string inviter id (+0xb0),
        /// string invitee id (+0xf0; decimal, parsed with FUN_142c0c650 and compared with the player's own guid), u64 time
        /// (+0x130; the popup's date line, from _time64 seconds, FUN_1433dc980), string (+0x138; written as the invitee id,
        /// not read by the paths traced), u32 type (+0x150: 1 = an invitation to join, the only type the client queues a
        /// popup for), u32 (+0x154, 0).
        /// </summary>
        private static GuildInvitation Invitation(ulong guildId, string guildName,
            (ulong Id, ulong Guild, string From, ulong FromGuid, DateTime At) invite, ulong toGuid) => new()
        {
            Id = invite.Id,
            GuildId = guildId,
            GuildName = guildName ?? "",
            InviterId = invite.FromGuid.ToString(),
            InviteeId = toGuid.ToString(),
            Time = (ulong)Math.Max(0, new DateTimeOffset(DateTime.SpecifyKind(invite.At, DateTimeKind.Utc)).ToUnixTimeSeconds()),
            Unknown6 = toGuid.ToString(),
            Type = GuildInvitation.TypeInvite,
        };

        /// <summary>
        /// GuildInvitations (sub 0x14; reader FUN_142ee5040, handler FUN_142ef25f0) [P]: u32 n × invitation
        /// (<see cref="Invitation"/>), then the names list (FUN_142ee7aa0: u32 n × {u64 guid, string name}) the client
        /// fills each entry's inviter / invitee names from. The handler empties the player's invitation list first, then
        /// queues the popup for each type-1 invitation to the player. Applied only when consumed exactly.
        /// </summary>
        internal static GuildInvitations BuildInvitations(List<(ulong GuildId, string GuildName, (ulong Id, ulong Guild, string From, ulong FromGuid, DateTime At) Invite)> open,
            ulong toGuid, string toName)
        {
            var message = new GuildInvitations();
            var names = new Dictionary<ulong, string>();
            foreach (var (guildId, guildName, invite) in open)
            {
                message.Invitations.Add(Invitation(guildId, guildName, invite, toGuid));
                names[invite.FromGuid] = invite.From ?? "";
                names[toGuid] = toName ?? "";
            }
            foreach ((ulong guid, string name) in names)
                message.Names.Add(new GuildCharacterName { Guid = guid, Name = name });
            return message;
        }

        /// <summary>
        /// GuildDataFull (sub 0x12; reader FUN_142ee4820, handler FUN_142ef1be0) [P]: u32 n × guild (the same element
        /// reader FUN_142ee4750 as GuildData's), then the names list. The handler empties the client's guild list first
        /// (FUN_142ef8830, as GuildData 0x13 does) and adds the n guilds; with n = 0 it only empties it.
        /// </summary>
        public static GuildDataFull EmptyDataFull() => new();

        /// <summary>
        /// GuildUpdateRank (0x0E, FUN_142e46c20): u64 guild id, rank {u32 level, string name, u32, string, u32,
        /// u32 n × permission, u32, u32, u32 n × {…}, string, u32 rank id}, u32 action (2 removes).
        /// </summary>
        private static GuildUpdateRank BuildRank(ulong guildId, uint rankId, uint level, string name, string[] permissions, uint action = 1)
            => new() { GuildId = guildId, Level = level, Name = name, Permissions = permissions.ToList(), RankId = rankId, Action = action };

        /// <summary>
        /// GuildNotification (sub 0x19, reader FUN_142e46710, handler FUN_142e54ae0): {string guild, name block player,
        /// u8 code}; the client shows its own line for the code (table at 0x1451356d0): 0 general failure, 1 "Guild
        /// '[guild]' created successfully.", 2 "Failed to create the Guild, [guild].", 3 "... Name already taken.", 4 "You
        /// have invited '[player]' to your Guild.", 5 "Guild invite failed.  Player not found.", 7 "[player] is already
        /// in a Guild.", 8 "[player] has already been invited to the Guild.", 13 "Error joining Guild.  You are already in
        /// a Guild.", 14 "You cannot change the member to that rank.".
        /// </summary>
        private const byte NotifyGeneralFail = 0, NotifyCreated = 1, NotifyCreateFailed = 2, NotifyNameTaken = 3,
            NotifyInvited = 4, NotifyPlayerNotFound = 5, NotifyPlayerInGuild = 7, NotifyAlreadyInvited = 8,
            NotifyAlreadyInGuild = 13, NotifyChangeRankFailed = 14;

        private static void Notify(Player session, byte code, string guild = "", string player = "")
        {
            session.Send(new GuildNotification { Guild = guild ?? "", Player = new NameBlock { First = player ?? "" }, Code = code });
            log.Debug($"{session.CharacterName}: guild notification {code} ('{guild}', '{player}').");
        }

        /// <summary>
        /// GuildChangeMemberRank 0x0A (S→C; 0.695 reader FUN_142ee4550, handler FUN_142ef15e0 moves the member in every
        /// online roster and shows the promote / demote line): u64 guild, u64 member, string member name, u64 changer,
        /// string changer name, u32 rank, then string (+0x68), bool (+0x80), bool (+0x81, picks the message variant [I]),
        /// u32 (+0x84). The client drops a body that is not read to its end; until 2026-10-26 the last four fields were
        /// missing, so no member's roster moved until a relog (trace/0695/phaseE3-wire-b.md F1). Their values are the ones
        /// the client fills in its own copy (FUN_142ef91f0): "", false, false, 0.
        /// </summary>
        internal static GuildChangeMemberRank BuildChangeRank(ulong guildId, ulong member, string memberName, ulong changer, string changerName, uint rank)
            => new() { GuildId = guildId, MemberGuid = member, MemberName = memberName, ChangerGuid = changer, ChangerName = changerName, Rank = rank };
    }
}
