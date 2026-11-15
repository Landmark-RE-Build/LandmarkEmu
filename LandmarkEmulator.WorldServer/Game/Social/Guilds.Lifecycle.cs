// Guilds.Lifecycle.cs: part of the partial class Guilds (main file: Guilds.cs).
//
// A player entering the world (invitations, guild data, online status to guildmates), going offline, and a deleted
// character leaving its guild.

namespace LandmarkEmulator.WorldServer.Game.Social
{
    public static partial class Guilds
    {
        /// <summary>
        /// World entry: the player's open invitations (GuildInvitations 0x14, always, so a relog in the same client drops
        /// stale ones); a member gets their guild, online guildmates see them come online; a player in no guild gets an
        /// empty GuildDataFull 0x12, which empties the client's guild list (a guild left or lost while at character
        /// select would otherwise stay in the window).
        /// </summary>
        public static void Enter(Player session)
        {
            Guild guild;
            GuildInvitations invitations;
            lock (sync)
            {
                EnsureLoaded();
                // An invitation still open from before a relog comes back in the list, and the client queues its popup
                // again (FUN_142ef25f0: type 1 and invitee = the player -> GAQGuildInvite, FUN_1433da9d0). The client
                // also hands its unanswered Game Action Queue entries to the server when its UI shuts down
                // (Notifications ListNotifications, FUN_1433302e0 from GuiOnShutdown FUN_142c3f3c0); the server keeps
                // the invitation itself instead.
                var open = new List<(ulong GuildId, string GuildName, (ulong Id, ulong Guild, string From, ulong FromGuid, DateTime At) Invite)>();
                if (invites.TryGetValue(session.PlayerGuid, out var pending) && GameClock.UtcNow - pending.At <= InviteLifetime
                    && guilds.TryGetValue(pending.Guild, out Guild invitedTo) && !guildOf.ContainsKey(session.PlayerGuid))
                    open.Add((invitedTo.Model.Id, invitedTo.Model.Name, pending));
                invitations = BuildInvitations(open, session.PlayerGuid, session.CharacterName);
                guild = GuildOf(session.PlayerGuid);
                // Picks up a rename since the roster was loaded.
                if (guild != null)
                    guild.Members[session.PlayerGuid] = (session.CharacterName, guild.Members[session.PlayerGuid].Rank);
            }
            if (guild == null)
            {
                session.Send(EmptyDataFull());
                session.Send(invitations);
                return;
            }
            session.Send(invitations);
            SendGuild(session, guild);
            SendToMembers(guild, OnlineStatus(guild, session.PlayerGuid, true), session);
        }

        /// <summary>
        /// A member went offline: their guild's online members see the status change.
        /// </summary>
        public static void Leave(Player session)
        {
            Guild guild;
            lock (sync)
            {
                if (guilds == null)
                    return;
                guild = GuildOf(session.PlayerGuid);
                if (guild == null)
                    return;
            }
            SendToMembers(guild, OnlineStatus(guild, session.PlayerGuid, false), session);
        }

        /// <summary>
        /// A character was deleted (TASKS 6.42; P4624: deleted characters leave friend and guild lists, P5311 no guild
        /// / officer chat after deleting and recreating): it leaves its guild as with
        /// /guildquit, under the name it had (P5312 asks guild news to keep deleted players' names; there is no guild
        /// news yet). Idempotent.
        /// </summary>
        public static void CharacterDeleted(ulong characterId, string name)
        {
            string known;
            lock (sync)
            {
                if (GuildOf(characterId) is not Guild guild)
                    return;
                known = guild.Members.TryGetValue(characterId, out var member) && !string.IsNullOrEmpty(member.Name) ? member.Name : name;
            }
            Remove(characterId, known ?? "");
        }
    }
}
