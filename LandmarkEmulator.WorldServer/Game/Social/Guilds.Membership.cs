// Guilds.Membership.cs: part of the partial class Guilds (main file: Guilds.cs).
//
// Joining and leaving: creating a guild, invitations (invite, reply, revoke), quitting, kicks and disbanding, with
// their database saves.

namespace LandmarkEmulator.WorldServer.Game.Social
{
    public static partial class Guilds
    {
        /// <summary>
        /// Creates a guild with the player as leader (name rules: 3-32 letters, digits, spaces or apostrophes; unique; the
        /// player must not be in a guild), saves it and sends the guild data.
        /// </summary>
        private static void Create(Player session, string name)
        {
            if (name.Length < 3 || name.Length > 32 || name.Any(c => !char.IsLetterOrDigit(c) && c != ' ' && c != '\''))
            {
                Notify(session, NotifyCreateFailed, name);
                return;
            }
            Guild guild;
            lock (sync)
            {
                if (guildOf.ContainsKey(session.PlayerGuid))
                {
                    Notify(session, NotifyAlreadyInGuild, name);
                    return;
                }
                if (guilds.Values.Any(g => string.Equals(g.Model.Name, name, StringComparison.OrdinalIgnoreCase)))
                {
                    Notify(session, NotifyNameTaken, name);
                    return;
                }
                // Worlds sharing the character database each number new guilds in their own range (world n: n × 2^20
                // up to the next), so two running worlds never pick the same id.
                ulong low = Db.World.SeparateWorld
                    ? GuildIdRange * WorldConfig.Current.ZoneServerId : 0;
                ulong id = Math.Max(low, guilds.Keys.Where(k => k >= low && k < low + (low == 0 ? ulong.MaxValue : GuildIdRange))
                    .DefaultIfEmpty(0ul).Max()) + 1;
                guild = new Guild { Model = new GuildModel { Id = id, Name = name, Motd = "", LeaderId = session.PlayerGuid, CreateTime = GameClock.UtcNow } };
                guild.Members[session.PlayerGuid] = (session.CharacterName, LeaderRank);
                guilds[id] = guild;
                guildOf[session.PlayerGuid] = id;
            }
            GuildModel model = guild.Model;
            ulong characterId = session.PlayerGuid;
            Db.Characters.Save(c =>
            {
                c.Guild.Add(new GuildModel { Id = model.Id, Name = model.Name, Motd = model.Motd, LeaderId = model.LeaderId, CreateTime = model.CreateTime });
                c.GuildMember.Add(new GuildMemberModel { CharacterId = characterId, GuildId = model.Id, RankId = LeaderRank });
            });
            SendGuild(session, guild);
            Notify(session, NotifyCreated, model.Name);
            Social.GuildTags.Changed(characterId);
            Achievements.GuildJoined(session);
            log.Info($"{session.CharacterName} created guild {model.Id} '{model.Name}'.");
        }

        /// <summary>
        /// Invites an online player (needs the inviter's CreateGuildInvite permission): the target gets UpdateInvitation,
        /// and accepts with "/guild_debug accept invite" (or the InviteReply packet). The invitee is found by guid when
        /// the request carries one (the right-click menu's Guild.Invite: {guild, target guid, ""}) and by name otherwise
        /// (the Guild window: {guild, 0, typed name}; Internal/Social/GuildInvites.cs).
        /// </summary>
        private static void Invite(Player session, GuildInvites.Request request)
        {
            Player target = GuildInvites.Resolve(request, PlayerManager.FindByGuid,
                n => PlayerManager.Snapshot().FirstOrDefault(p => string.Equals(p.CharacterName, n, StringComparison.OrdinalIgnoreCase)));
            string name = GuildInvites.ShownName(request, target?.CharacterName);
            Guild guild;
            (ulong Id, ulong Guild, string From, ulong FromGuid, DateTime At) invite;
            lock (sync)
            {
                guild = GuildOf(session.PlayerGuid);
                if (guild == null || !Has(guild, session.PlayerGuid, "CreateGuildInvite"))
                {
                    log.Debug($"{session.CharacterName}: guild invite ({request.Describe()}) without a guild or CreateGuildInvite: ignored.");
                    return;
                }
                if (target == null)
                {
                    Notify(session, NotifyPlayerNotFound, guild.Model.Name, name);
                    log.Info($"{session.CharacterName}: guild invite ({request.Describe()}): no such player online.");
                    return;
                }
                if (guildOf.ContainsKey(target.PlayerGuid))
                {
                    Notify(session, NotifyPlayerInGuild, guild.Model.Name, target.CharacterName);
                    return;
                }
                if (Ignores.Refuses(target, session))
                    return;
                if (guild.Members.Count >= MaxMembers)
                {
                    Notify(session, NotifyGeneralFail, guild.Model.Name, target.CharacterName);
                    return;
                }
                if (invites.TryGetValue(target.PlayerGuid, out var pending) && pending.Guild == guild.Model.Id
                    && GameClock.UtcNow - pending.At <= InviteLifetime)
                {
                    Notify(session, NotifyAlreadyInvited, guild.Model.Name, target.CharacterName);
                    return;
                }
                invite = (nextInviteId++, guild.Model.Id, session.CharacterName, session.PlayerGuid, GameClock.UtcNow);
                invites[target.PlayerGuid] = invite;
            }
            // Both ends get the invitation: the client's list keeps sent ones too (its "[target] has declined" branch is
            // for an invitation whose invitee isn't the player), and /guild_debug revoke invite names it by its id.
            // The invitee's client queues the Accept / Decline popup itself (invitation type 1 to the player:
            // FUN_142ef4e00 -> GAQGuildInvite with the guild's and the inviter's names).
            ZonePacket invitation = ZonePacket.Of(BuildInvitation(guild, invite, target.PlayerGuid, target.CharacterName, InvitationOpen));
            target.Send(invitation);
            session.Send(invitation);
            Notify(session, NotifyInvited, guild.Model.Name, target.CharacterName);
            log.Info($"{session.CharacterName} invited {target.CharacterName} to guild {guild.Model.Id}.");
        }

        /// <summary>
        /// InviteReply (5): accept or decline. The invitation leaves both lists: state 2 (silently) on accept, state 3 on
        /// decline (the invitee sees "You have declined…", the inviter "[target] has declined…").
        /// </summary>
        private static void Reply(Player session, bool accept)
        {
            Guild guild;
            (ulong Id, ulong Guild, string From, ulong FromGuid, DateTime At) invite;
            lock (sync)
            {
                if (!invites.Remove(session.PlayerGuid, out invite) || GameClock.UtcNow - invite.At > InviteLifetime
                    || !guilds.TryGetValue(invite.Guild, out guild) || guildOf.ContainsKey(session.PlayerGuid))
                    return;
                if (accept)
                {
                    guild.Members[session.PlayerGuid] = (session.CharacterName, MemberRank);
                    guildOf[session.PlayerGuid] = guild.Model.Id;
                }
            }
            ZonePacket closed = ZonePacket.Of(BuildInvitation(guild, invite, session.PlayerGuid, session.CharacterName,
                accept ? InvitationClosed : InvitationDeclined));
            session.Send(closed);
            PlayerManager.FindByGuid(invite.FromGuid)?.Send(closed);
            if (!accept)
                return;
            ulong characterId = session.PlayerGuid, guildId = guild.Model.Id;
            Db.Characters.Save(c =>
                c.GuildMember.Add(new GuildMemberModel { CharacterId = characterId, GuildId = guildId, RankId = MemberRank }));
            SendGuild(session, guild);
            SendToMembers(guild, BuildAddMember(guild, session.PlayerGuid, session.CharacterName, MemberRank), session);
            AddLog(guild, LogJoined, session.CharacterName, "");
            Social.GuildTags.Changed(characterId);
            Achievements.GuildJoined(session);
            log.Info($"{session.CharacterName} joined guild {guildId}.");
        }

        /// <summary>
        /// GuildInviteRevoke (6) {u64 invitation id} — "/guild_debug revoke invite &lt;id&gt;" (client FUN_1432fbb50; the
        /// id is typed as a decimal number, like accept's) or Lua Guild.InviteRevoke (FUN_143507b00; no 0.589 / 0.695 UI
        /// calls it). Needs RevokeGuildInvite in the invitation's guild. The invitation goes away for the invitee, the
        /// inviter and the revoker with state 1 ("The invitation to join [guild] has been revoked.").
        /// </summary>
        private static void Revoke(Player session, ulong invitationId)
        {
            Guild guild;
            ulong invitee;
            (ulong Id, ulong Guild, string From, ulong FromGuid, DateTime At) invite;
            lock (sync)
            {
                guild = GuildOf(session.PlayerGuid);
                if (guild == null || !Has(guild, session.PlayerGuid, "RevokeGuildInvite"))
                    return;
                invitee = 0;
                invite = default;
                foreach (var (who, open) in invites)
                    if (open.Id == invitationId && open.Guild == guild.Model.Id)
                        (invitee, invite) = (who, open);
                if (invitee == 0)
                    return;
                invites.Remove(invitee);
            }
            Player target = PlayerManager.FindByGuid(invitee);
            ZonePacket revoked = ZonePacket.Of(BuildInvitation(guild, invite, invitee, target?.CharacterName ?? "", InvitationRevoked));
            foreach (ulong guid in new[] { invitee, invite.FromGuid, session.PlayerGuid }.Distinct())
                PlayerManager.FindByGuid(guid)?.Send(revoked);
            log.Info($"{session.CharacterName} revoked guild {guild.Model.Id}'s invitation {invitationId}.");
        }

        /// <summary>A member leaves (quit). The leader's leaving passes the lead on; the last member ends the guild.</summary>
        private static void Remove(ulong characterId, string name, string kickedBy = null)
        {
            Guild guild;
            bool ended;
            ulong newLeader = 0;
            lock (sync)
            {
                guild = GuildOf(characterId);
                if (guild == null)
                    return;
                guild.Members.Remove(characterId);
                guildOf.Remove(characterId);
                ended = guild.Members.Count == 0;
                if (ended)
                    guilds.Remove(guild.Model.Id);
                else if (guild.Model.LeaderId == characterId)
                {
                    newLeader = guild.Members.Keys.First();
                    guild.Model.LeaderId = newLeader;
                    guild.Members[newLeader] = (guild.Members[newLeader].Name, LeaderRank);
                }
            }
            ulong guildId = guild.Model.Id;
            Db.Characters.Save(c =>
            {
                c.GuildMember.Remove(new GuildMemberModel { CharacterId = characterId });
                if (ended)
                    c.Guild.Remove(new GuildModel { Id = guildId });
                else if (newLeader != 0)
                {
                    var model = new GuildModel { Id = guildId };
                    c.Guild.Attach(model);
                    model.LeaderId = newLeader;
                    c.MarkModified(model, nameof(model.LeaderId));
                    var member = new GuildMemberModel { CharacterId = newLeader };
                    c.GuildMember.Attach(member);
                    member.RankId = LeaderRank;
                    c.MarkModified(member, nameof(member.RankId));
                }
            });
            // RemoveMember about themselves takes the guild off the leaver's client ("You have been removed from the
            // Guild.", guild chat channels closed; FUN_142e55c.. self branch). Disband would have said "[guild] has been
            // disbanded." to someone who only left.
            // {u64 guild, u64 member, string name} (reader FUN_142ee5650, must be consumed exactly) [P]; a stray string of
            // the member id made the client drop it until the 2026-10-17 wire audit (audit-wire-c.md #1).
            var removed = new GuildRemoveMember { GuildId = guildId, MemberGuid = characterId, Name = name };
            if (PlayerManager.FindByGuid(characterId) is Player leaver)
                leaver.Send(removed);
            Social.GuildTags.Changed(characterId);
            if (!ended)
            {
                SendToMembers(guild, removed);
                if (kickedBy != null)
                    AddLog(guild, LogKicked, kickedBy, name);
                else
                    AddLog(guild, LogQuit, name, "");
                if (newLeader != 0)
                {
                    string leaderName;
                    lock (sync)
                        leaderName = guild.Members.TryGetValue(newLeader, out var leader) ? leader.Name : "";
                    AddLog(guild, LogNewLeader, "", leaderName);
                    foreach (Player member in OnlineMembers(guild))
                        SendGuild(member, guild);
                }
            }
            log.Info($"{name} left guild {guildId}{(ended ? " (guild ended)" : "")}.");
        }

        /// <summary>
        /// Disbands the guild (leader only): removes it from the database and tells every online member (Disband, sub 2).
        /// </summary>
        private static void Disband(Player session)
        {
            Guild guild;
            List<ulong> members;
            lock (sync)
            {
                guild = GuildOf(session.PlayerGuid);
                if (guild == null || !Has(guild, session.PlayerGuid, "DisbandGuild"))
                    return;
                members = guild.Members.Keys.ToList();
                foreach (ulong member in members)
                    guildOf.Remove(member);
                guilds.Remove(guild.Model.Id);
            }
            List<Player> online = members.Select(PlayerManager.FindByGuid).Where(s => s != null).ToList();
            ulong guildId = guild.Model.Id;
            Db.Characters.Save(c =>
            {
                foreach (ulong member in members)
                    c.GuildMember.Remove(new GuildMemberModel { CharacterId = member });
                c.Guild.Remove(new GuildModel { Id = guildId });
            });
            online.SendToAll(new GuildDisband { GuildId = guildId });
            foreach (Player member in online)
                Social.GuildTags.Changed(member.PlayerGuid);
            log.Info($"{session.CharacterName} disbanded guild {guildId}.");
        }

        /// <summary>
        /// GuildKick (0x0C): u64 guild, u64 member, string name — by guid from the roster's right-click menu (Lua Guild.Kick,
        /// 0.695 FUN_1435b7ce0), by name from /guildkick and /guildremove (FUN_1433abf90); <see cref="GuildKicks"/>. Needs
        /// KickFromGuild and a target of a lower rank; the target leaves as with /guildquit (RemoveMember to the guild,
        /// Disband to the target).
        /// </summary>
        private static void Kick(Player session, GuildKicks.Request request)
        {
            Guild guild;
            string name;
            ulong target;
            lock (sync)
            {
                guild = GuildOf(session.PlayerGuid);
                target = guild == null ? 0 : GuildKicks.Resolve(request, guild.Members.Select(m => KeyValuePair.Create(m.Key, m.Value.Name)));
                log.Debug($"{session.CharacterName}: guild kick of {request.Describe()} → 0x{target:X}.");
                if (guild == null || target == 0 || target == session.PlayerGuid || !Has(guild, session.PlayerGuid, "KickFromGuild")
                    || !guild.Members.TryGetValue(target, out var member)
                    || Level(guild, member.Rank) <= Level(guild, guild.Members[session.PlayerGuid].Rank))
                {
                    Notify(session, NotifyGeneralFail, guild?.Model.Name ?? "");
                    return;
                }
                name = member.Name;
            }
            // The removed player's client says "You have been removed from the Guild." itself (RemoveMember about them).
            Remove(target, name, kickedBy: session.CharacterName);
            log.Info($"{session.CharacterName} removed {name} from guild {guild.Model.Id}.");
        }
    }
}
