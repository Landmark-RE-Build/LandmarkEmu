// GuildService.Lifecycle.cs: part of the partial class GuildService (main file: GuildService.cs).
//
// Presence: a character entering a world (invitations, guild data, online status to guildmates), going offline, and a
// deleted character leaving its guild.

namespace LandmarkEmulator.SocialServer
{
    public sealed partial class GuildService
    {
        // ---- Presence ----------------------------------------------------------------------------------------------

        /// <summary>
        /// A character entered a world (presence bootstrap): an invitation still open shows again; a member gets the
        /// guild and its ranks; <paramref name="announce"/> (it wasn't online before) tells guildmates it came online.
        /// </summary>
        public void Entered(OnlineCharacter character, bool announce)
        {
            // The open invitations (always, so a relog in the same client drops stale ones): the client queues the popup
            // again for one still valid. A player in no guild gets an empty GuildDataFull, which empties the client's
            // guild list (a guild lost while at character select would otherwise stay in the window).
            var open = new List<(Guild Guild, (ulong Id, ulong Guild, string From, ulong FromGuid, DateTime At) Invite)>();
            if (invites.TryGetValue(character.Guid, out var pending) && DateTime.UtcNow - pending.At <= InviteLifetime
                && guilds.TryGetValue(pending.Guild, out Guild invitedTo) && !guildOf.ContainsKey(character.Guid))
                open.Add((invitedTo, pending));
            Guild guild = GuildOf(character.Guid);
            if (guild == null)
                hub.SendTo(character, EmptyDataFull());
            hub.SendTo(character, BuildInvitations(open, character.Guid, character.Name));
            if (guild == null)
                return;
            guild.Members[character.Guid] = (character.Name, guild.Members[character.Guid].Rank);
            SendGuild(character, guild);
            if (announce)
                SendToMembers(guild, OnlineStatus(guild, character.Guid, true), character.Guid);
        }

        /// <summary>A character is offline (its presence grace ran out): guildmates see it.</summary>
        public void WentOffline(ulong character)
        {
            Guild guild = GuildOf(character);
            if (guild != null)
                SendToMembers(guild, OnlineStatus(guild, character, false), character);
        }

        /// <summary>
        /// A character was deleted (TASKS 6.42): it leaves its guild as with /guildquit (P4624: deleted characters
        /// leave friend and guild lists; P5311, 11 May 2016: officer and guild chat no longer outlive a deleted and
        /// recreated character — the membership, and so the zone's guild
        /// chat state, goes with it). The leader's leaving passes the lead on; the last member ends the guild. The
        /// RemoveMember the others get carries the name the member had (P5312: Guild News keeps a deleted player's
        /// name: this service keeps no guild news yet, so there is no stored entry to keep).
        /// </summary>
        public void CharacterDeleted(ulong characterId, string name)
        {
            Guild guild = GuildOf(characterId);
            if (guild == null)
                return;
            string known = guild.Members.TryGetValue(characterId, out var member) && !string.IsNullOrEmpty(member.Name) ? member.Name : name;
            Remove(characterId, known);
            log.Info($"Deleted character {known} ({characterId:X}) left guild {guild.Model.Id}.");
        }
    }
}
