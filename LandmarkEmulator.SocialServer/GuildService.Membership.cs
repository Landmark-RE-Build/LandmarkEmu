// GuildService.Membership.cs: part of the partial class GuildService (main file: GuildService.cs).
//
// Joining and leaving: creating a guild, invitations (invite, reply, revoke), quitting, kicks and disbanding, and the
// zone's side of joining.

namespace LandmarkEmulator.SocialServer
{
    public sealed partial class GuildService
    {
        /// <summary>Creates a guild with the player as leader (3-32 letters, digits, spaces or apostrophes; unique).</summary>
        private void Create(OnlineCharacter player, string name)
        {
            if (name.Length < 3 || name.Length > 32 || name.Any(c => !char.IsLetterOrDigit(c) && c != ' ' && c != '\''))
            {
                Notify(player, NotifyCreateFailed, name);
                return;
            }
            if (guildOf.ContainsKey(player.Guid))
            {
                Notify(player, NotifyAlreadyInGuild, name);
                return;
            }
            if (guilds.Values.Any(g => string.Equals(g.Model.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                Notify(player, NotifyNameTaken, name);
                return;
            }
            // One service numbers every guild: no per-world ranges any more.
            ulong id = guilds.Keys.DefaultIfEmpty(0ul).Max() + 1;
            var guild = new Guild
            {
                Model = new SocialGuildModel { Id = id, Name = name, LeaderGuid = player.Guid, CreatedAt = DateTime.UtcNow }
            };
            guild.Members[player.Guid] = (player.Name, LeaderRank);
            guilds[id] = guild;
            guildOf[player.Guid] = id;
            SaveGuild(guild);
            hub.Store.SetGuildMember(player.Guid, id, LeaderRank);
            SendGuild(player, guild);
            Notify(player, NotifyCreated, name);
            Joined(player, id);
            log.Info($"{player} created guild {id} '{name}'.");
        }

        /// <summary>The zone's side of joining (the guild goal) and the new zone state.</summary>
        private void Joined(OnlineCharacter player, ulong guildId)
        {
            hub.SendService(player.World, new GuildJoined { CharacterGuid = player.Guid, GuildId = guildId });
            PushZoneState(new[] { player.Guid });
        }

        /// <summary>
        /// Invites a player online on any world (needs CreateGuildInvite). The invitee is found by guid when the request
        /// carries one (the right-click menu's Guild.Invite: {guild, target guid, ""}) and by name otherwise (the Guild
        /// window: {guild, 0, typed name}; Internal/Social/GuildInvites.cs).
        /// </summary>
        private void Invite(OnlineCharacter player, GuildInvites.Request request)
        {
            Guild guild = GuildOf(player.Guid);
            if (guild == null || !Has(guild, player.Guid, "CreateGuildInvite"))
            {
                log.Debug($"{player}: guild invite ({request.Describe()}) without a guild or CreateGuildInvite: ignored.");
                return;
            }
            SocialCharacterModel row = GuildInvites.Resolve(request, hub.Store.GetCharacter, hub.Store.FindCharacterByName);
            OnlineCharacter target = row != null ? hub.Presence.Find(row.Guid) : null;
            if (target is not { Connected: true })
            {
                Notify(player, NotifyPlayerNotFound, guild.Model.Name, GuildInvites.ShownName(request, row?.Name));
                log.Info($"{player}: guild invite ({request.Describe()}): {(row == null ? "no such character" : $"{row.Name} is not online")}.");
                return;
            }
            if (guildOf.ContainsKey(target.Guid))
            {
                Notify(player, NotifyPlayerInGuild, guild.Model.Name, target.Name);
                return;
            }
            if (hub.Store.GetIgnores(target.Guid).ContainsKey(player.Guid))
            {
                hub.SendTo(player, ClientPackets.SystemLine($"{target.Name} is not accepting invitations from you."));
                log.Info($"{target} ignores {player}: guild invitation refused.");
                return;
            }
            if (guild.Members.Count >= MaxMembers)
            {
                Notify(player, NotifyGeneralFail, guild.Model.Name, target.Name);
                return;
            }
            if (invites.TryGetValue(target.Guid, out var pending) && pending.Guild == guild.Model.Id
                && DateTime.UtcNow - pending.At <= InviteLifetime)
            {
                Notify(player, NotifyAlreadyInvited, guild.Model.Name, target.Name);
                return;
            }
            var invite = (nextInviteId++, guild.Model.Id, player.Name, player.Guid, DateTime.UtcNow);
            invites[target.Guid] = invite;
            // Both ends get the invitation (the client's list keeps sent ones too; revoke names it by its id).
            byte[] invitation = ZoneWire.Encode(BuildInvitation(guild, invite, target.Guid, target.Name, InvitationOpen));
            // The invitee's client queues the Accept / Decline popup itself (type 1 to the player, FUN_142ef4e00).
            hub.SendTo(target, invitation);
            hub.SendTo(player, invitation);
            Notify(player, NotifyInvited, guild.Model.Name, target.Name);
            log.Info($"{player} invited {target} to guild {guild.Model.Id}.");
        }

        /// <summary>
        /// InviteReply (5): {u64 invitation, u8 accept}. The invitation leaves both lists: state 2 on accept, state 3 on
        /// decline (the client's own declined texts).
        /// </summary>
        private void Reply(OnlineCharacter player, bool accept)
        {
            if (!invites.Remove(player.Guid, out var invite) || DateTime.UtcNow - invite.At > InviteLifetime
                || !guilds.TryGetValue(invite.Guild, out Guild guild) || guildOf.ContainsKey(player.Guid))
                return;
            byte[] closed = ZoneWire.Encode(BuildInvitation(guild, invite, player.Guid, player.Name, accept ? InvitationClosed : InvitationDeclined));
            hub.SendTo(player, closed);
            if (hub.Presence.Find(invite.FromGuid) is { Connected: true } inviter)
                hub.SendTo(inviter, closed);
            if (!accept)
                return;
            guild.Members[player.Guid] = (player.Name, MemberRank);
            guildOf[player.Guid] = guild.Model.Id;
            hub.Store.SetGuildMember(player.Guid, guild.Model.Id, MemberRank);
            SendGuild(player, guild);
            SendToMembers(guild, BuildAddMember(guild, player.Guid, player.Name, MemberRank), player.Guid);
            AddLog(guild, LogJoined, player.Name, "");
            Joined(player, guild.Model.Id);
            log.Info($"{player} joined guild {guild.Model.Id}.");
        }

        /// <summary>
        /// GuildInviteRevoke (6) {u64 invitation id} ("/guild_debug revoke invite &lt;id&gt;", Lua Guild.InviteRevoke): needs
        /// RevokeGuildInvite in the invitation's guild; the invitee, inviter and revoker get state 1.
        /// </summary>
        private void Revoke(OnlineCharacter player, ulong invitationId)
        {
            Guild guild = GuildOf(player.Guid);
            if (guild == null || !Has(guild, player.Guid, "RevokeGuildInvite"))
                return;
            ulong invitee = 0;
            (ulong Id, ulong Guild, string From, ulong FromGuid, DateTime At) invite = default;
            foreach (var (who, open) in invites)
                if (open.Id == invitationId && open.Guild == guild.Model.Id)
                    (invitee, invite) = (who, open);
            if (invitee == 0)
                return;
            invites.Remove(invitee);
            OnlineCharacter target = hub.Presence.Find(invitee);
            byte[] revoked = ZoneWire.Encode(BuildInvitation(guild, invite, invitee, target?.Name ?? "", InvitationRevoked));
            foreach (ulong guid in new[] { invitee, invite.FromGuid, player.Guid }.Distinct())
                if (hub.Presence.Find(guid) is { Connected: true } online)
                    hub.SendTo(online, revoked);
            log.Info($"{player} revoked guild {guild.Model.Id}'s invitation {invitationId}.");
        }

        /// <summary>A member leaves (quit or kick). The leader's leaving passes the lead on; the last member ends the guild.</summary>
        private void Remove(ulong characterId, string name, string kickedBy = null)
        {
            Guild guild = GuildOf(characterId);
            if (guild == null)
                return;
            guild.Members.Remove(characterId);
            guildOf.Remove(characterId);
            bool ended = guild.Members.Count == 0;
            ulong newLeader = 0;
            ulong guildId = guild.Model.Id;
            if (ended)
            {
                guilds.Remove(guildId);
                hub.Store.DeleteGuild(guildId);
            }
            else
            {
                hub.Store.RemoveGuildMember(characterId);
                if (guild.Model.LeaderGuid == characterId)
                {
                    newLeader = guild.Members.Keys.First();
                    guild.Model.LeaderGuid = newLeader;
                    guild.Members[newLeader] = (guild.Members[newLeader].Name, LeaderRank);
                    SaveGuild(guild);
                    hub.Store.SetGuildMember(newLeader, guildId, LeaderRank);
                }
            }
            // RemoveMember about themselves takes the guild off the leaver's client ("You have been removed from the
            // Guild.", guild chat channels closed).
            // {u64 guild, u64 member, string name} (reader FUN_142ee5650, must be consumed exactly) [P]; a stray string of
            // the member id made the client drop it until the 2026-10-17 wire audit (audit-wire-c.md #1).
            var removed = new GuildRemoveMember { GuildId = guildId, MemberGuid = characterId, Name = name };
            if (hub.Presence.Find(characterId) is { Connected: true } leaver)
                hub.SendTo(leaver, removed);
            if (!ended)
            {
                SendToMembers(guild, removed);
                if (kickedBy != null)
                    AddLog(guild, LogKicked, kickedBy, name);
                else
                    AddLog(guild, LogQuit, name, "");
                if (newLeader != 0)
                {
                    AddLog(guild, LogNewLeader, "", guild.Members.TryGetValue(newLeader, out var leader) ? leader.Name : "");
                    ResendGuild(guild);
                }
            }
            PushZoneState(new[] { characterId, newLeader }.Where(id => id != 0));
            log.Info($"{name} left guild {guildId}{(ended ? " (guild ended)" : "")}.");
        }

        /// <summary>Disbands the guild (needs DisbandGuild): every online member gets Disband (sub 2).</summary>
        private void Disband(OnlineCharacter player)
        {
            Guild guild = GuildOf(player.Guid);
            if (guild == null || !Has(guild, player.Guid, "DisbandGuild"))
                return;
            List<ulong> members = guild.Members.Keys.ToList();
            foreach (ulong member in members)
                guildOf.Remove(member);
            guilds.Remove(guild.Model.Id);
            hub.Store.DeleteGuild(guild.Model.Id);
            ulong guildId = guild.Model.Id;
            hub.SendTo(Online(members), ZoneWire.Encode(new GuildDisband { GuildId = guildId }));
            PushZoneState(members);
            log.Info($"{player} disbanded guild {guildId}.");
        }

        /// <summary>
        /// GuildKick (0x0C): needs KickFromGuild and a target of a lower rank; the target leaves as with /guildquit. The
        /// roster menu names the member by guid, /guildkick Name by name (<see cref="GuildKicks"/>).
        /// </summary>
        private void Kick(OnlineCharacter player, GuildKicks.Request request)
        {
            Guild guild = GuildOf(player.Guid);
            ulong target = guild == null ? 0 : GuildKicks.Resolve(request, guild.Members.Select(m => KeyValuePair.Create(m.Key, m.Value.Name)));
            log.Debug($"{player}: guild kick of {request.Describe()} → 0x{target:X}.");
            if (guild == null || target == 0 || target == player.Guid || !Has(guild, player.Guid, "KickFromGuild")
                || !guild.Members.TryGetValue(target, out var member)
                || Level(guild, member.Rank) <= Level(guild, guild.Members[player.Guid].Rank))
            {
                Notify(player, NotifyGeneralFail, guild?.Model.Name ?? "");
                return;
            }
            Remove(target, member.Name, kickedBy: player.Name);
            log.Info($"{player} removed {member.Name} from guild {guild.Model.Id}.");
        }
    }
}
