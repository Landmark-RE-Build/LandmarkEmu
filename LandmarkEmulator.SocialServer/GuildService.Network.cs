// GuildService.Network.cs: part of the partial class GuildService (main file: GuildService.cs).
//
// GuildBase packets to the clients on every world (guild data and members, invitations, ranks, notifications; the models
// in Protocol/Zone/Messages/Guild/, as the world's Game/Social/Guilds.cs writes them), sending to a guild's connected
// members, and pushing changed zone state to the worlds.
using LandmarkEmulator.Protocol.Zone.Records;

namespace LandmarkEmulator.SocialServer
{
    public sealed partial class GuildService
    {
        private const byte NotifyGeneralFail = 0, NotifyCreated = 1, NotifyCreateFailed = 2, NotifyNameTaken = 3,
            NotifyInvited = 4, NotifyPlayerNotFound = 5, NotifyPlayerInGuild = 7, NotifyAlreadyInvited = 8,
            NotifyAlreadyInGuild = 13, NotifyChangeRankFailed = 14;

        /// <summary>The zone state of these characters changed (membership, rank, mutes): push it to their worlds.</summary>
        private void PushZoneState(IEnumerable<ulong> characters)
        {
            foreach (ulong character in characters)
                hub.Friends.PushStateForZone(character);
        }

        /// <summary>A GuildBase packet to every connected member (optionally all but one), one frame per world.</summary>
        private void SendToMembers(Guild guild, ZoneMessage message, ulong except = 0)
            => hub.SendTo(Online(guild.Members.Keys.Where(m => m != except)), ZoneWire.Encode(message));

        private void ResendGuild(Guild guild)
        {
            foreach (OnlineCharacter member in Online(guild.Members.Keys))
                SendGuild(member, guild);
        }

        /// <summary>The whole guild and its ranks, to one member.</summary>
        private void SendGuild(OnlineCharacter character, Guild guild)
        {
            hub.SendTo(character, BuildData(guild));
            foreach (Rank r in guild.Ranks.ToList())
                hub.SendTo(character, BuildRank(guild.Model.Id, r.Id, r.Level, r.Name, r.Permissions.ToArray()));
        }

        /// <summary>GuildData (0x13): core, members (online flags), no invitations, the News rows, names. Applied only when consumed exactly.</summary>
        private GuildData BuildData(Guild guild)
        {
            var members = guild.Members.Select(m => (Id: m.Key, m.Value.Name, m.Value.Rank)).ToList();
            var rows = hub.Store.GetCharacters(members.Select(m => m.Id).ToList()).ToDictionary(c => c.Guid);
            SocialGuildModel model = guild.Model;
            return new GuildData
            {
                Guild = new GuildRecord
                {
                    Id = model.Id,
                    Name = model.Name,
                    // Core +0xa8, the alias = the member's own nameplate tag (client FUN_142eedd60): the guild name, as the
                    // client's Guild.Rename sends it (zone Game/Social/GuildTags.cs, OPEN-LEADS L196 OL-1).
                    Alias = model.Name,
                    Description = model.Description ?? "",
                    LeaderGuid = model.LeaderGuid,
                    AppData = model.AppData ?? "",
                    Motd = model.Motd ?? "",
                    Members = members.Select(m => Member(m.Id, m.Rank, rows.GetValueOrDefault(m.Id))).ToList(),
                    // No invitations (list reader FUN_142e48340); the News rows (list reader FUN_142e47de0): u32 key, then
                    // the row.
                    News = guild.Log.Select(e => new GuildLogRow { Key = e.Id, Entry = LogRecord(e) }).ToList(),
                },
                Names = members.Select(m => new GuildCharacterName { Guid = m.Id, Name = m.Name }).ToList(),
            };
        }

        /// <summary>A member record: guid as a decimal string (the client parses it), guid, rank, u64, game data, online, u64.</summary>
        private GuildMember Member(ulong id, uint rank, SocialCharacterModel row)
        {
            OnlineCharacter presence = hub.Presence.Find(id);
            return GuildMember.Of(id, rank, MemberGameData(presence, row), presence != null);
        }

        /// <summary>
        /// The roster's "game data" (client parser FUN_143b92760, an XML element): LastZone / LastWorld are NAME TEXT ids
        /// (Location "world:zone"; 0 shows "UnknownWorld:UnknownZone"), LastOnline unix seconds. Online members report
        /// where they are now (any world), others where they left.
        /// </summary>
        private static string MemberGameData(OnlineCharacter presence, SocialCharacterModel row)
        {
            uint zoneName, worldName;
            long lastOnline;
            if (presence != null)
            {
                zoneName = presence.ZoneNameText;
                worldName = presence.WorldNameText;
                lastOnline = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            }
            else
            {
                zoneName = row?.LastZoneNameText ?? 0;
                worldName = row?.LastWorldNameText ?? 0;
                lastOnline = row?.LastOnline is DateTime t ? new DateTimeOffset(DateTime.SpecifyKind(t, DateTimeKind.Utc)).ToUnixTimeSeconds() : 0;
            }
            if (zoneName == 0)
                worldName = 0;
            return $"<MemberGameData LastOnline=\"{lastOnline}\" BattleRank=\"0\" LastZone=\"{zoneName}\" LastWorld=\"{worldName}\" LastContinent=\"0\"/>";
        }

        private GuildAddMember BuildAddMember(Guild guild, ulong id, string name, uint rank)
            => new() { GuildId = guild.Model.Id, Member = Member(id, rank, hub.Store.GetCharacter(id)), Name = name };

        private static GuildMemberOnlineStatus OnlineStatus(Guild guild, ulong id, bool online)
            => new() { GuildId = guild.Model.Id, MemberGuid = id, Online = online };

        /// <summary>
        /// UpdateInvitation (0x17; 0.695 handler FUN_142ef4e00): the invitation (<see cref="Invitation"/>), string
        /// inviter name, string invitee name, u32 state (as WorldServer Game/Social/Guilds.cs). State 0 with type 1 to the player
        /// queues the client's GAQGuildInvite popup.
        /// </summary>
        private GuildUpdateInvitation BuildInvitation(Guild guild, (ulong Id, ulong Guild, string From, ulong FromGuid, DateTime At) invite,
            ulong toGuid, string toName, uint state)
            => new() { Invitation = Invitation(guild, invite, toGuid), InviterName = invite.From, InviteeName = toName, State = state };

        /// <summary>
        /// One invitation (0.695 reader FUN_142ee4ee0) [P]: u64 id, u64 guild, string guild name, string inviter id, string
        /// invitee id (decimal), u64 time (unix seconds, the popup's date), string (the invitee id), u32 type (1 = invite:
        /// the client queues the popup), u32 0 (as WorldServer Game/Social/Guilds.cs).
        /// </summary>
        private static GuildInvitation Invitation(Guild guild, (ulong Id, ulong Guild, string From, ulong FromGuid, DateTime At) invite,
            ulong toGuid) => new()
        {
            Id = invite.Id,
            GuildId = guild.Model.Id,
            GuildName = guild.Model.Name,
            InviterId = invite.FromGuid.ToString(),
            InviteeId = toGuid.ToString(),
            Time = (ulong)Math.Max(0, new DateTimeOffset(DateTime.SpecifyKind(invite.At, DateTimeKind.Utc)).ToUnixTimeSeconds()),
            Unknown6 = toGuid.ToString(),
            Type = GuildInvitation.TypeInvite,
        };

        /// <summary>
        /// GuildInvitations (0x14; reader FUN_142ee5040, handler FUN_142ef25f0) [P]: u32 n × invitation, then the names
        /// list u32 n × {u64 guid, string name}. Replaces the player's invitation list.
        /// </summary>
        private static GuildInvitations BuildInvitations(List<(Guild Guild, (ulong Id, ulong Guild, string From, ulong FromGuid, DateTime At) Invite)> open,
            ulong toGuid, string toName)
        {
            var message = new GuildInvitations();
            var names = new Dictionary<ulong, string>();
            foreach (var (guild, invite) in open)
            {
                message.Invitations.Add(Invitation(guild, invite, toGuid));
                names[invite.FromGuid] = invite.From ?? "";
                names[toGuid] = toName ?? "";
            }
            foreach ((ulong guid, string name) in names)
                message.Names.Add(new GuildCharacterName { Guid = guid, Name = name });
            return message;
        }

        /// <summary>GuildDataFull (0x12; reader FUN_142ee4820) [P] with no guild: u32 0 guilds, u32 0 names. Empties the client's guild list.</summary>
        private static GuildDataFull EmptyDataFull() => new();

        /// <summary>GuildUpdateRank (0x0E): u64 guild, rank {u32 level, string name, u32, string, u32, permissions, u32, u32, u32 0, string, u32 id}, u32 action.</summary>
        private static GuildUpdateRank BuildRank(ulong guildId, uint rankId, uint level, string name, string[] permissions, uint action = 1)
            => new() { GuildId = guildId, Level = level, Name = name, Permissions = permissions.ToList(), RankId = rankId, Action = action };

        /// <summary>GuildNotification (0x19): {string guild, name block player, u8 code}; the client writes its own line for the code.</summary>
        private void Notify(OnlineCharacter player, byte code, string guild = "", string playerName = "")
        {
            hub.SendTo(player, new GuildNotification { Guild = guild ?? "", Player = new NameBlock { First = playerName ?? "" }, Code = code });
            log.Debug($"{player}: guild notification {code} ('{guild}', '{playerName}').");
        }

        /// <summary>GuildChangeMemberRank (0x0A; 0.695 reader FUN_142ee4550, consumed exactly), as the world writes it.</summary>
        private static GuildChangeMemberRank ChangeRankMessage(ulong guildId, ulong member, string memberName, ulong changer, string changerName, uint rank)
            => new() { GuildId = guildId, MemberGuid = member, MemberName = memberName, ChangerGuid = changer, ChangerName = changerName, Rank = rank };
    }
}
